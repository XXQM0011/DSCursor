using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace DScursor
{
    // Built only by PointerTest.ps1 with simulated Windows cursor operations.
    internal sealed partial class Pointer
    {
        public static int RestoreCount { get { return restores; } }
        public static int ChangeCount { get { return changes; } }
        public static void MissNextRestore() { restoreFailAt = restores + 1; }
    }
    internal sealed partial class Companion
    {
        public void CheckDetachedModes() {
            SetPaused(false);
            Pointer.Require(pointer.Enabled && prefs.Laser && feed!=null,"enabled before switching");
            pointer.Drag(true);
            int count=Pointer.RestoreCount;
            SelectItem(PanelArt.Mode+Preferences.Free);
            Pointer.Require(!pointer.Enabled && !pointer.RecoveryNeeded && feed==null && prefs.Laser &&
                Pointer.RestoreCount==count+1,"hidden drag pointer restored on entering free mode");
            int changes=Pointer.ChangeCount;
            SelectItem(PanelArt.Laser);
            Tick(); SetPaused(true); SetPaused(false); Tick();
            Pointer.Require(!pointer.Enabled && Pointer.ChangeCount==changes,"free mode never reapplies red");
            SelectItem(PanelArt.Mode);
            Pointer.Require(pointer.Enabled && feed!=null,"return to red dot");
            Pointer.MissNextRestore();
            SelectItem(PanelArt.Mode+Preferences.Fixed);
            Pointer.Require(placement!=null && !pointer.Enabled && pointer.RecoveryNeeded && feed==null,"placement suspends red dot");
            Tick(); Application.DoEvents();
            Pointer.Require(!pointer.RecoveryNeeded && Pointer.RestoreCount==count+3,"recover during placement");
            Rectangle area=Screen.PrimaryScreen.WorkingArea;
            var at=new Point(area.X+area.Width/2,area.Y+area.Height/2);
            Point local=placement.PointToClient(at);
            var e=new MouseEventArgs(MouseButtons.Left,1,local.X,local.Y,0);
            foreach(string name in new[]{"OnMouseDown","OnMouseUp"})
                typeof(Placement).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(placement,new object[]{e});
            Tick();
            Pointer.Require(placement==null && prefs.Mode==Preferences.Fixed && prefs.Anchor==at && feed==null &&
                !pointer.Enabled && prefs.Laser && !paused,"confirmed fixed mode");
            changes=Pointer.ChangeCount;
            SelectItem(PanelArt.Mode+Preferences.Fixed); placement.Close();
            Pointer.Require(!pointer.Enabled && Pointer.ChangeCount==changes && prefs.Anchor==at,"cancel repin");
        }
        public void CheckReload() {
            int changes=Pointer.ChangeCount;
            SetPaused(false); Tick();
            Pointer.Require(prefs.Mode==Preferences.Fixed && prefs.Anchor==Feet() && prefs.Laser && !pointer.Enabled &&
                feed==null && changes==Pointer.ChangeCount,"reopen pinned app with red preference");
            SelectItem(PanelArt.Mode);
            Pointer.Require(pointer.Enabled && prefs.Laser && feed!=null,"restore red preference on follow");
            SelectItem(PanelArt.Laser);
            SelectItem(PanelArt.Mode+Preferences.Free);
            SelectItem(PanelArt.Mode);
            Pointer.Require(!pointer.Enabled && !prefs.Laser && feed!=null,"preserve system pointer preference");
        }
    }
    internal static class ModePointer
    {
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int options,int access,IntPtr attr);
        [DllImport("user32.dll")] static extern bool SetThreadDesktop(IntPtr desktop);
        [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
        public static string OtherCursorTool() { return null; }
        public static int Main(string[] args) {
            if(args.Length>0) return Pointer.Watch(args);
            var desk=CreateDesktop("DScursorModes"+Guid.NewGuid().ToString("N"),IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);
            if(desk==IntPtr.Zero) return 1;
            Exception failure=null;
            var run=new Thread(new ThreadStart(delegate {
                string file=Path.GetFullPath(Path.Combine("build",Guid.NewGuid().ToString("N")+".txt"));
                try {
                    Pointer.Require(SetThreadDesktop(desk),"private desktop");
                    Application.EnableVisualStyles();
                    using(var evt=new EventWaitHandle(false,EventResetMode.AutoReset)) {
                        using(var p=new Pointer()) using(var app=new Companion(evt,p,file)) app.CheckDetachedModes();
                        using(var p=new Pointer()) using(var app=new Companion(evt,p,file)) app.CheckReload();
                    }
                } catch(Exception e) { failure=e; }
                finally { if(File.Exists(file)) File.Delete(file); }
            }));
            run.IsBackground=true; run.Start();
            if(!run.Join(18000)) return 1;
            CloseDesktop(desk);
            if(failure!=null) { Console.Error.WriteLine(failure); return 1; }
            Console.WriteLine("PASS: mocked red and hidden pointer restoration, retry, placement, free mode, reload, preference on/off.");
            return 0;
        }
    }
}
