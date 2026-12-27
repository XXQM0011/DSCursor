using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace DScursor
{
    // Temporary, session-only replacements. Never write the user's cursor scheme.
    internal sealed class Pointer : IDisposable
    {
        private const string Prefix = @"Local\DScursor.Pointer.";
        private const uint SPI_SETCURSORS = 0x0057;
        private static readonly uint[] Roles = {
            32512, 32513, 32514, 32515, 32516, // normal, text, busy, crosshair, up
            32642, 32643, 32644, 32645, 32646, // resizing, move
            32648, 32649, 32650                // unavailable, link, background
        };

        [DllImport("user32.dll")]
        private static extern bool SystemParametersInfo(uint action, uint param, IntPtr data, uint flags);
        [DllImport("user32.dll")]
        private static extern bool SetSystemCursor(IntPtr cursor, uint id);
        [DllImport("user32.dll")]
        private static extern bool DestroyCursor(IntPtr cursor);
        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")]
        private static extern IntPtr CreateIconFromResourceEx(byte[] bits, int size, bool icon,
            int version, int width, int height, uint flags);
        [DllImport("kernel32.dll")]
        private static extern SafeWaitHandle OpenProcess(uint access, bool inherit, int pid);

        private readonly object gate = new object();
        private Process watcher;
        private EventWaitHandle armed, stop;
        private bool enabled, hidden, disposed, recoveryNeeded;
        private float scale;
        private bool seenRed,missingOnce;
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        private static extern IntPtr LoadCursor(IntPtr module,IntPtr role);
        [DllImport("user32.dll",EntryPoint="DrawIconEx")]
        private static extern bool RenderPointer(IntPtr dc,int x,int y,IntPtr h,int width,int height,int step,IntPtr brush,uint flags);

        // Render only the shared arrow resource into a private bitmap. A theme change
        // can replace its artwork without invalidating the shared handle.
        private static bool? RedCenter(IntPtr arrow) {
            if(arrow==IntPtr.Zero) return null;
            using(var sample=new Bitmap(32,32)) {
                using(var draw=Graphics.FromImage(sample)) {
                    draw.Clear(Color.Black);
                    IntPtr dc=draw.GetHdc();
                    try { if(!RenderPointer(dc,0,0,arrow,32,32,0,IntPtr.Zero,3)) return null; }
                    finally { draw.ReleaseHdc(dc); }
                }
                Color c=sample.GetPixel(16,16);
                return c.R>185 && c.G<120 && c.B<120;
            }
        }
        private bool Observe(bool? redCenter) {
            if(redCenter==true) seenRed=true;
            bool lost=seenRed && redCenter==false;
            bool confirmed=lost && missingOnce;
            missingOnce=lost;
            return !confirmed;
        }
        public bool Healthy() {
            lock(gate) {
                if(!enabled || watcher==null || watcher.HasExited) return false;
                if(hidden) { missingOnce=false; return true; }
                try { return Observe(RedCenter(LoadCursor(IntPtr.Zero,(IntPtr)32512))); }
                catch(ExternalException) { return true; }
                catch(ArgumentException) { return true; }
            }
        }
        private byte[] red, blank;

        public bool Enabled { get { lock (gate) return enabled; } }
        public bool RecoveryNeeded { get { lock (gate) return recoveryNeeded; } }

        public static bool Restore()
        {
            return SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
        }

        public bool Enable(float dpiScale)
        {
            lock (gate)
            {
                if (disposed) return false;
                try
                {
                    if (float.IsNaN(dpiScale)) dpiScale = 1;
                    dpiScale = Math.Max(0.75f, Math.Min(6, dpiScale));
                    if (enabled && scale == dpiScale) return true;
                    if (recoveryNeeded) { Disable(); if (recoveryNeeded) return false; }
                    if (!EnsureWatcher()) return false;
                    int w = Math.Max(16, Math.Min(512, GetSystemMetrics(13)));
                    int h = Math.Max(16, Math.Min(512, GetSystemMetrics(14)));
                    seenRed=missingOnce=false;
                    red = MakeCursor(w, h, dpiScale, false);
                    blank = MakeCursor(w, h, dpiScale, true);
                    scale = dpiScale;
                    armed.Set(); // must precede even the first system change
                    return Apply(hidden);
                }
                catch (Exception)
                {
                    Disable();
                    return false;
                }
            }
        }

        public void Drag(bool hide)
        {
            lock (gate)
            {
                if (enabled && hidden != hide) Apply(hide);
            }
        }

        private bool Apply(bool hide)
        {
            byte[] bits = hide ? blank : red;
            // SetSystemCursor consumes its handle. Each role needs a new cursor.
            foreach (uint id in Roles)
            {
                IntPtr cursor = CreateIconFromResourceEx(bits, bits.Length, false, 0x30000, 0, 0, 0);
                if (cursor != IntPtr.Zero && SetSystemCursor(cursor, id)) continue;
                if (cursor != IntPtr.Zero) DestroyCursor(cursor);
                Disable();
                return false;
            }
            hidden = hide; missingOnce=false;
            return enabled = true;
        }

        public void Disable()
        {
            lock (gate)
            {
                enabled = hidden = false;
                if (recoveryNeeded || (armed != null && armed.WaitOne(0)))
                {
                    recoveryNeeded = !Restore();
                    if (!recoveryNeeded && armed != null) armed.Reset();
                }
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                disposed = true;
                Disable();
                CloseWatcher();
            }
        }

        // RT_CURSOR resource: hotspot, 32-bit DIB, bottom-up pixels, DWORD-aligned AND mask.
        // The mask is essential for a completely transparent, all-zero-alpha cursor.
        private static byte[] MakeCursor(int w, int h, float dpi, bool hide)
        {
            int cx = w / 2, cy = h / 2, stride = (w + 31) / 32 * 4;
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            using (var bitmap = new Bitmap(w, h))
            {
                writer.Write((ushort)cx); writer.Write((ushort)cy);
                writer.Write(40); writer.Write(w); writer.Write(h * 2);
                writer.Write((ushort)1); writer.Write((ushort)32);
                writer.Write(new byte[24]);
                if (!hide)
                {
                    using (Graphics g = Graphics.FromImage(bitmap))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TranslateTransform(cx, cy);
                        float s = Math.Min(dpi, (Math.Min(w, h) - 2) / 12f);
                        g.ScaleTransform(s, s);
                        using (var outline = new SolidBrush(Color.FromArgb(205, 70, 23, 26)))
                        using (var dot = new SolidBrush(Color.FromArgb(245, 53, 55)))
                        {
                            g.FillEllipse(outline, -5.75f, -5.75f, 11.5f, 11.5f);
                            g.FillEllipse(Brushes.White, -4.85f, -4.85f, 9.7f, 9.7f);
                            g.FillEllipse(dot, -3.65f, -3.65f, 7.3f, 7.3f);
                            g.FillEllipse(Brushes.White, -2.25f, -2.4f, 1.85f, 1.85f);
                        }
                    }
                }
                var mask = new byte[stride * h];
                for (int row = 0; row < h; row++)
                for (int x = 0; x < w; x++)
                {
                    Color c = bitmap.GetPixel(x, h - 1 - row);
                    writer.Write(c.ToArgb());
                    if (c.A == 0) mask[row * stride + x / 8] |= (byte)(128 >> (x & 7));
                }
                writer.Write(mask);
                return stream.ToArray();
            }
        }

        private sealed class ProcessSignal : WaitHandle
        {
            public ProcessSignal(int pid)
            {
                SafeWaitHandle = OpenProcess(0x00100000, false, pid); // SYNCHRONIZE
                if (SafeWaitHandle.IsInvalid) throw new InvalidOperationException();
            }
        }

        // Keep a single helper through pause/resume. If it disappears, immediately
        // roll back and leave the ordinary pointer in place until re-enabled.
        private bool EnsureWatcher()
        {
            if (watcher != null && !watcher.HasExited) return true;
            Disable();
            CloseWatcher();
            string token = Guid.NewGuid().ToString("N");
            string name = Prefix + token;
            bool ready = false;
            try
            {
                using (var signal = new EventWaitHandle(false, EventResetMode.ManualReset, name))
                using (var owner = Process.GetCurrentProcess())
                {
                    armed = new EventWaitHandle(false, EventResetMode.ManualReset, name + ".armed");
                    stop = new EventWaitHandle(false, EventResetMode.ManualReset, name + ".stop");
                    watcher = Process.Start(new ProcessStartInfo(owner.MainModule.FileName,
                        "--watch-pointer " + owner.Id + " " + token) {
                        UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden
                    });
                    using (var dead = new ProcessSignal(watcher.Id))
                    {
                        if (WaitHandle.WaitAny(new WaitHandle[] { dead, signal }, 3500) != 1) return false;
                    }
                    watcher.Exited += WatcherExited;
                    watcher.EnableRaisingEvents = true;
                    ready = watcher != null && !watcher.HasExited;
                    return ready;
                }
            }
            finally { if (!ready) CloseWatcher(); }
        }

        private void WatcherExited(object sender, EventArgs args)
        {
            lock (gate)
            {
                if (sender != watcher) return;
                Disable();
                CloseWatcher();
            }
        }

        private void CloseWatcher()
        {
            if (watcher != null)
            {
                watcher.Exited -= WatcherExited;
                watcher.Dispose();
                watcher = null;
            }
            if (stop != null) { stop.Set(); stop.Dispose(); stop = null; }
            if (armed != null) { armed.Dispose(); armed = null; }
        }

        public static int Watch(string[] args)
        {
            int pid;
            Guid token;
            if (args.Length != 3 || args[0] != "--watch-pointer" || !int.TryParse(args[1], out pid) ||
                pid <= 0 || !Guid.TryParseExact(args[2], "N", out token)) return 2;
            string name = Prefix + token.ToString("N");
            try
            {
                using (var parent = new ProcessSignal(pid))
                using (var signal = EventWaitHandle.OpenExisting(name))
                using (var dirty = EventWaitHandle.OpenExisting(name + ".armed"))
                using (var quit = EventWaitHandle.OpenExisting(name + ".stop"))
                using (var lease = new Mutex(false, Prefix + "lease"))
                {
                    // A previous instance may still be recovering after a crash.
                    try { if (!lease.WaitOne(1500)) return 3; }
                    catch (AbandonedMutexException) { }
                    try
                    {
                        signal.Set();
                        WaitHandle.WaitAny(new WaitHandle[] { parent, quit });
                        if (!dirty.WaitOne(0)) return 0;
                        for (int i = 0; i < 5; i++)
                        {
                            if (Restore()) return 0;
                            Thread.Sleep(100);
                        }
                        return 4;
                    }
                    finally { lease.ReleaseMutex(); }
                }
            }
            catch (Exception) { return 1; }
        }
    }
}
