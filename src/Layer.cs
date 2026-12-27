using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DScursor
{
    // A small, nonactivating sprite window. All calls belong to the UI thread.
    internal sealed class Layer : NativeWindow, IDisposable
    {
        const int WS_POPUP = unchecked((int)0x80000000);
        const int WS_EX_LAYERED = 0x80000, WS_EX_TRANSPARENT = 0x20;
        const int WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80;
        const int WM_NCHITTEST = 0x84, WM_MOUSEACTIVATE = 0x21, WM_DPICHANGED = 0x2e0;
        const int HTTRANSPARENT = -1, MA_NOACTIVATE = 3;
        const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOZORDER = 4, SWP_NOACTIVATE = 16;
        const uint SWP_SHOWWINDOW = 64, SWP_HIDEWINDOW = 128, ULW_ALPHA = 2;
        const uint KeepBounds = SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE;
        static readonly IntPtr Topmost = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        struct DibHeader
        {
            public int Bytes, Width, Height;
            public ushort Planes, Bits;
            public int Compression, ImageBytes, XPels, YPels, Used, Important;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Blend
        {
            public byte Operation, Flags, Opacity, AlphaFormat;
        }

        [DllImport("gdi32.dll", SetLastError = true)]
        static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll", SetLastError = true)]
        static extern IntPtr CreateDIBSection(IntPtr dc, ref DibHeader info, uint usage,
            out IntPtr pixels, IntPtr section, uint offset);
        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")]
        static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UpdateLayeredWindow(IntPtr window, IntPtr dest, ref Point position,
            ref Size size, IntPtr source, ref Point origin, uint key, ref Blend blend, uint flags);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y,
            int width, int height, uint flags);

        IntPtr dc, dib, original;
        Size dimensions;
        Bitmap image;
        Graphics canvas;
        bool visible, disposed;

        public IntPtr WindowHandle { get { return Handle; } }

        public Layer()
        {
            CreateHandle(new CreateParams {
                Style = WS_POPUP,
                ExStyle = WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW,
                Width = 1, Height = 1
            });
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_NCHITTEST: m.Result = new IntPtr(HTTRANSPARENT); return;
                case WM_MOUSEACTIVATE: m.Result = new IntPtr(MA_NOACTIVATE); return;
                // The next frame supplies physical coordinates and the new surface size.
                case WM_DPICHANGED: m.Result = IntPtr.Zero; return;
            }
            base.WndProc(ref m);
        }

        void Allocate(int width, int height)
        {
            ReleaseSurface();
            try
            {
                dc = CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero) throw new Win32Exception();
                // A top-down DIB lets GDI+ draw directly into the pixels Win32 composites.
                var header = new DibHeader {
                    Bytes = Marshal.SizeOf(typeof(DibHeader)), Width = width,
                    Height = -height, Planes = 1, Bits = 32
                };
                IntPtr pixels;
                dib = CreateDIBSection(dc, ref header, 0, out pixels, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero || pixels == IntPtr.Zero) throw new Win32Exception();
                original = SelectObject(dc, dib);
                if (original == IntPtr.Zero) throw new InvalidOperationException("SelectObject failed");
                image = new Bitmap(width, height, checked(width * 4), PixelFormat.Format32bppPArgb, pixels);
                canvas = Graphics.FromImage(image);
                dimensions = new Size(width, height);
            }
            catch
            {
                ReleaseSurface();
                throw;
            }
        }

        // The graphics is borrowed; the layer retains and disposes it.
        public Graphics Begin(int width, int height)
        {
            if (disposed) throw new ObjectDisposedException("Layer");
            if (width <= 0) throw new ArgumentOutOfRangeException("width");
            if (height <= 0) throw new ArgumentOutOfRangeException("height");
            if (dimensions.Width != width || dimensions.Height != height)
                Allocate(width, height);
            canvas.ResetTransform();
            canvas.ResetClip();
            canvas.CompositingMode = CompositingMode.SourceOver;
            canvas.SmoothingMode = SmoothingMode.AntiAlias;
            canvas.PixelOffsetMode = PixelOffsetMode.HighQuality;
            canvas.Clear(Color.Transparent);
            return canvas;
        }

        public void Present(int x, int y, byte alpha)
        {
            if (disposed) throw new ObjectDisposedException("Layer");
            if (canvas == null) throw new InvalidOperationException("Call Begin before Present.");
            canvas.Flush(FlushIntention.Sync);
            var position = new Point(x, y);
            var origin = Point.Empty;
            var blend = new Blend { Opacity = alpha, AlphaFormat = 1 }; // AC_SRC_ALPHA
            if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref position, ref dimensions,
                    dc, ref origin, 0, ref blend, ULW_ALPHA))
                throw new Win32Exception();
            if (!visible)
            {
                if (!SetWindowPos(Handle, Topmost, 0, 0, 0, 0, KeepBounds | SWP_SHOWWINDOW))
                    throw new Win32Exception();
                visible = true;
            }
        }

        public void Hide()
        {
            if (!visible) return;
            if (!SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, KeepBounds | SWP_NOZORDER | SWP_HIDEWINDOW))
                throw new Win32Exception();
            visible = false;
        }

        void ReleaseSurface()
        {
            if (canvas != null) canvas.Dispose();
            if (image != null) image.Dispose();
            if (original != IntPtr.Zero) SelectObject(dc, original);
            if (dib != IntPtr.Zero) DeleteObject(dib);
            if (dc != IntPtr.Zero) DeleteDC(dc);
            canvas = null;
            image = null;
            original = dib = dc = IntPtr.Zero;
            dimensions = Size.Empty;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            visible = false;
            try { if (Handle != IntPtr.Zero) DestroyHandle(); }
            finally { ReleaseSurface(); }
        }
    }
}
