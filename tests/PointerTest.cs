using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Runtime.InteropServices;

namespace DScursor
{
    internal sealed partial class Pointer
    {
        static int changes, restores, failAt, restoreFailAt;
        static bool SetSystemCursor(IntPtr cursor, uint role)
        {
            return ++changes != failAt && DestroyCursor(cursor);
        }
        static bool SystemParametersInfo(uint action, uint param, IntPtr data, uint flags)
        {
            restores++;
            if (restores == restoreFailAt) return false;
            return action == 0x57 && param == 0 && data == IntPtr.Zero && flags == 0;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct IconInfo { public int Icon, X, Y; public IntPtr Mask, Color; }
        [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr h, out IconInfo info);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
        [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr h,
            int width, int height, int step, IntPtr brush, uint flags);

        internal static void Require(bool ok, string label) { if (!ok) throw new Exception(label); }
        static void CheckCursor(int size, bool hidden)
        {
            byte[] bytes = MakeCursor(size, size, size / 32f, hidden);
            var cursor = CreateIconFromResourceEx(bytes, bytes.Length, false, 0x30000, 0, 0, 0);
            Require(cursor != IntPtr.Zero, "create cursor");
            try
            {
                Require(RedCenter(cursor)==!hidden,"detect red point vs transparent cursor");
                IconInfo info;
                Require(GetIconInfo(cursor, out info), "read cursor");
                DeleteObject(info.Color);
                DeleteObject(info.Mask);
                int center = size / 2;
                Require(info.Icon == 0 && info.X == center && info.Y == center, "centered hotspot");
                using (var image = new Bitmap(size, size))
                {
                    using (var g = Graphics.FromImage(image))
                    {
                        g.Clear(Color.Blue);
                        var dc = g.GetHdc();
                        try { Require(DrawIconEx(dc, 0, 0, cursor, size, size, 0, IntPtr.Zero, 3), "draw cursor"); }
                        finally { g.ReleaseHdc(dc); }
                    }
                    for (int x = 0; x < size; ++x)
                    for (int y = 0; y < size; ++y)
                    {
                        Color c = image.GetPixel(x, y);
                        if (hidden || x == 0 || y == 0) Require(c.B == 255 && c.R + c.G == 0, "clear cursor");
                        else if (x == center && y == center) Require(c.R > 200 && c.B < 100, "red dot");
                    }
                }
            }
            finally { DestroyCursor(cursor); }
        }

        static void CheckPreservedPointer()
        {
            // No watcher, cursor writes or scheme reloads when another app owns the cursor.
            using (var p = new Pointer())
            {
                Require(p.Observe(false) && p.Observe(true),"wait for the first verified red pointer");
                Require(p.Observe(false) && p.Observe(null) && p.Observe(false) && p.Observe(true),"ignore a transient miss");
                Require(p.Observe(false) && !p.Observe(false),"detect a persistent pointer override");
                p.Drag(true);
                p.Drag(false);
                p.Disable();
                Require(p.watcher == null && !p.Enabled && !p.RecoveryNeeded, "passive mode");
            }
            Require(changes == 0 && restores == 0, "leave existing cursor untouched");
        }

        static void CheckRecovery()
        {
            var p = new Pointer();
            using (p)
            {
                Require(p.EnsureWatcher() && !p.armed.WaitOne(0), "watcher handshake");
                using (var child = Process.GetProcessById(p.watcher.Id))
                {
                    Require(child.Handle != IntPtr.Zero, "retain watcher handle for ExitCode");
                    Require(p.Enable(1) && p.Enable(1) && p.Enabled && p.armed.WaitOne(0), "enable");
                    p.Drag(true); p.Drag(true); p.Drag(false);
                    Require(changes == Roles.Length * 3, "idempotent apply");
                    p.Disable(); p.Disable();
                    Require(!p.Enabled && restores == 1 && !p.armed.WaitOne(0), "pause");
                    failAt = changes + 3;
                    Require(!p.Enable(1) && !p.Enabled && restores == 2 && !p.armed.WaitOne(0), "partial rollback");
                    Require(p.Enable(1.25f), "retry");
                    restoreFailAt = restores+1;
                    p.Disable();
                    Require(p.RecoveryNeeded && p.armed.WaitOne(0), "pending recovery");
                    p.Disable();
                    Require(!p.RecoveryNeeded && !p.armed.WaitOne(0), "recovery retry");
                    Require(p.Enable(1.25f), "enable after recovery");
                    p.Dispose();
                    Require(restores == 5 && !p.Enable(1), "dispose");
                    Require(child.WaitForExit(5000) && child.ExitCode == 0, "disarmed watcher exit");
                }
            }
        }

        // Simulate loss of the owner while the (mock) system pointer is hidden.
        static void CheckOwnerLoss()
        {
            string name=Prefix+Guid.NewGuid().ToString("N");
            using (var done=new EventWaitHandle(false,EventResetMode.AutoReset,name))
            using (var here=Process.GetCurrentProcess())
            {
                var start=new ProcessStartInfo(here.MainModule.FileName, "--test-owner") {
                    UseShellExecute=false, CreateNoWindow=true
                };
                start.EnvironmentVariables["DSCURSOR_TEST_RECOVERED"]=name;
                using (var owner=Process.Start(start))
                {
                    Require(owner.WaitForExit(6500) && owner.ExitCode==0,"test owner did not exit");
                    Require(done.WaitOne(5000),"orphaned cursor was not restored");
                }
            }
        }
        static int Main(string[] args)
        {
            if (args.Length>0 && args[0]=="--test-owner")
            {
                var pointer=new Pointer();
                if(!pointer.Enable(1)) return 1;
                pointer.Drag(true);
                bool active=pointer.hidden && pointer.armed.WaitOne(0);
                GC.KeepAlive(pointer);
                return active?0:1; // Deliberately omit Dispose, like a crash.
            }
            if (args.Length>0)
            {
                int rc=Watch(args);
                string done=Environment.GetEnvironmentVariable("DSCURSOR_TEST_RECOVERED");
                if(string.IsNullOrEmpty(done)) return rc==0 && restores==0?0:1;
                if(rc!=0 || restores!=1) return 1;
                using(var signal=EventWaitHandle.OpenExisting(done)) signal.Set();
                return 0;
            }
            try
            {
                foreach (var size in new[] { 32, 40, 64 }) { CheckCursor(size, false); CheckCursor(size, true); }
                CheckPreservedPointer();
                CheckRecovery();
                CheckOwnerLoss();
                MouseFeed.CheckFeed();
                Console.WriteLine("PASS: passive pointer, cursor handles, watcher handshake, owner exit, mock rollback and mouse events.");
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }

    internal sealed partial class MouseFeed
    {
        static int forwarded, unhooked;
        static IntPtr SetWindowsHookEx(int kind, HookProc cb, IntPtr module, uint id) { return new IntPtr(1); }
        static bool UnhookWindowsHookEx(IntPtr hook) { unhooked++; return true; }
        static IntPtr CallNextHookEx(IntPtr h, int code, IntPtr m, IntPtr data) { forwarded++; return IntPtr.Zero; }
        static short GetAsyncKeyState(int key) { return -1; }
        internal static void CheckFeed()
        {
            int count = 0, delta = 0;
            Point point = Point.Empty;
            var data = Marshal.AllocHGlobal(12);
            try
            {
                using (var feed = new MouseFeed((m, p, d) => {
                    count++; delta = d; point = p;
                    if (m == 0x201) throw new Exception("simulated queue error");
                }))
                {
                    Marshal.WriteInt32(data, 0, -2305); Marshal.WriteInt32(data, 4, 440);
                    Marshal.WriteInt32(data, 8, -120 << 16);
                    feed.OnMouse(0, new IntPtr(0x200), data);
                    feed.OnMouse(-1, new IntPtr(0x201), data);
                    feed.OnMouse(0, new IntPtr(0x20a), data);
                    Pointer.Require(count == 1 && point == new Point(-2305, 440) && delta == -120, "wheel");
                    Marshal.WriteInt32(data, 8, 120 << 16);
                    feed.OnMouse(0, new IntPtr(0x20e), data);
                    Pointer.Require(delta == 120 && LeftDown && ScaleAt(point) > 0, "horizontal wheel and scale");
                    feed.OnMouse(0, new IntPtr(0x201), data);
                    feed.Dispose();
                    feed.OnMouse(0, new IntPtr(0x201), data);
                }
                Pointer.Require(count == 3 && forwarded == 6 && unhooked == 1, "input forwarding");
            }
            finally { Marshal.FreeHGlobal(data); }
        }
    }
}
