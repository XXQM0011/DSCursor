using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;

namespace DScursor
{
    // Create and dispose on the UI thread. The callback only queues events for a later frame.
    internal sealed class MouseFeed : IDisposable
    {
        const int WH_MOUSE_LL = 14, HC_ACTION = 0, VK_LBUTTON = 1;
        const int WM_LBUTTONDOWN = 0x201, WM_MOUSEHWHEEL = 0x20e;
        const uint MONITOR_DEFAULTTONEAREST = 2, MDT_EFFECTIVE_DPI = 0;
        delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr SetWindowsHookEx(int type, HookProc callback, IntPtr module, uint thread);
        [DllImport("user32.dll")]
        static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll")]
        static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromPoint(Point p, uint flags);
        [DllImport("shcore.dll")]
        static extern int GetDpiForMonitor(IntPtr monitor, uint type, out uint x, out uint y);

        readonly HookProc callback;
        readonly Action<int, Point, int> receive;
        IntPtr hook;

        public MouseFeed(Action<int, Point, int> receive)
        {
            if (receive == null) throw new ArgumentNullException("receive");
            this.receive = receive;
            callback = OnMouse;
            IntPtr module = GetModuleHandle(null);
            if (module == IntPtr.Zero) throw new Win32Exception();
            hook = SetWindowsHookEx(WH_MOUSE_LL, callback, module, 0);
            if (hook == IntPtr.Zero) throw new Win32Exception();
        }

        IntPtr OnMouse(int code, IntPtr message, IntPtr data)
        {
            if (code == HC_ACTION && hook != IntPtr.Zero && data != IntPtr.Zero)
            {
                int id = unchecked((int)message.ToInt64());
                // The contiguous button/wheel range excludes WM_MOUSEMOVE (0x200).
                if (id >= WM_LBUTTONDOWN && id <= WM_MOUSEHWHEEL)
                {
                    try
                    {
                        // MSLLHOOKSTRUCT begins with POINT followed by mouseData on both x86 and x64.
                        var p = new Point(Marshal.ReadInt32(data), Marshal.ReadInt32(data, 4));
                        int delta = Marshal.ReadInt32(data, 8) >> 16;
                        receive(id, p, delta);
                    }
                    catch (Exception) { /* Never propagate a queue failure into Windows input. */ }
                }
            }
            return CallNextHookEx(IntPtr.Zero, code, message, data);
        }

        // Sample Shift only at the right-button event. No keyboard hook or typed content.
        public static bool ShiftDown { get { return GetAsyncKeyState(0x10) < 0; } }
        public static bool LeftDown { get { return GetAsyncKeyState(VK_LBUTTON) < 0; } }

        public static float ScaleAt(Point p)
        {
            try
            {
                IntPtr monitor = MonitorFromPoint(p, MONITOR_DEFAULTTONEAREST);
                uint x, y;
                if (monitor != IntPtr.Zero && GetDpiForMonitor(monitor, MDT_EFFECTIVE_DPI, out x, out y) == 0 && x > 0)
                    return x / 96f;
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            return 1f;
        }

        public void Dispose()
        {
            IntPtr old = hook;
            hook = IntPtr.Zero;
            if (old != IntPtr.Zero) UnhookWindowsHookEx(old);
            GC.KeepAlive(callback);
        }
    }
}
