using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Timer=System.Windows.Forms.Timer;

namespace DScursor
{
    internal static class Smoke
    {
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int options,int access,IntPtr attributes);
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desktop);
        [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
        const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
        static T Field<T>(object app,string name) { return (T)app.GetType().GetField(name,Fields).GetValue(app); }
        static void Check(bool ok,string error) { if(!ok) throw new Exception(error); }
        static void Click(SettingsForm panel,int id) {
            Rectangle r=PanelArt.Area(id);
            float s=panel.ClientSize.Width/(float)PanelArt.Width;
            var e=new MouseEventArgs(MouseButtons.Left,1,(int)((r.Left+r.Width*.5)*s),(int)((r.Top+r.Height*.5)*s),0);
            foreach(string method in new[]{"OnMouseDown","OnMouseUp"})
                typeof(SettingsForm).GetMethod(method,Fields).Invoke(panel,new object[]{e});
        }
        static void Pick(Placement place,MouseButtons button,Point target) {
            var p=place.PointToClient(target);
            var e=new MouseEventArgs(button,1,p.X,p.Y,0);
            foreach(string method in new[]{"OnMouseDown","OnMouseUp"})
                typeof(Placement).GetMethod(method,Fields).Invoke(place,new object[]{e});
        }
        static void Exercise() {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            string data=Path.GetFullPath(@"build\checks\"+Guid.NewGuid().ToString("N")+".txt");
            using(var request=new EventWaitHandle(false,EventResetMode.AutoReset))
            using(var reset=new EventWaitHandle(false,EventResetMode.AutoReset))
            using(var cursor=new Pointer())
            using(var app=new Companion(request,cursor,data,reset))
            using(var timer=new Timer { Interval=120 }) {
                app.Start(true,false);
                SettingsForm form=Field<SettingsForm>(app,"panel");
                int step=0;
                Point chosen=Point.Empty;
                float start=0;
                var sample=new Stopwatch();
                int firstFrame=0;
                timer.Tick+=delegate {
                    Check(!cursor.Enabled,"unexpected pointer replacement");
                    if(step==0) {
                        Check(form.Visible && File.Exists(data),"first launch");
                        Check(Field<NotifyIcon>(app,"tray").Visible && Field<MouseFeed>(app,"feed")!=null,"tray and input");
                        using(var b=new Bitmap(form.Width,form.Height)) {
                            form.DrawToBitmap(b,form.ClientRectangle);
                            b.Save(@"build\checks\form.png",System.Drawing.Imaging.ImageFormat.Png);
                        }
                        for(int i=0;i<Preferences.Sizes.Length;i++) {
                            Click(form,PanelArt.Size+i);
                            Check(Preferences.Read(data).Size==i,"size selection");
                        }
                        Click(form,PanelArt.Toy+4); Click(form,PanelArt.Economy);
                        var prefs=Preferences.Read(data);
                        Check(prefs.Size==2 && prefs.Toy==4 && prefs.Economy && !prefs.Laser,"selection");
                        for(int i=1;i<=Pose.Titles.Length;i++) {
                            Click(form,PanelArt.Scene);
                            Check(Field<int>(form,"preview")==i%Pose.Titles.Length,"preview cycle");
                        }
                        var popup=Field<ContextMenuStrip>(form,"actions");
                        int count=0;
                        foreach(ToolStripItem action in popup.Items) {
                            if(action is ToolStripSeparator) continue;
                            action.PerformClick();
                            Check(Field<int>(form,"preview")==count && action.Text==Pose.Titles[count],"direct preview");
                            count++;
                        }
                        Check(count==Pose.Titles.Length,"menu completeness");
                        Click(form,PanelArt.Actions);
                        Check(form.Choosing,"header opens action menu");
                        popup.Close();
                        Point center=form.PointToScreen(new Point(form.Width/2,form.Height/2));
                        Check(form.OverControl(center),"hide over visible controls");
                        using(var cover=new Form {StartPosition=FormStartPosition.Manual, Bounds=form.Bounds}) {
                            cover.Show(); cover.BringToFront();
                            Check(!form.OverControl(center),"a covered panel must not hide the companion");
                            cover.Close();
                        }
                        var scene=PanelArt.Area(PanelArt.Scene);
                        float zoom=form.ClientSize.Width/(float)PanelArt.Width;
                        var right=new MouseEventArgs(MouseButtons.Right,1,(int)((scene.X+24)*zoom),(int)((scene.Y+18)*zoom),0);
                        typeof(SettingsForm).GetMethod("OnMouseUp",Fields).Invoke(form,new object[]{right});
                        Check(form.Choosing,"right click opens action menu");
                        popup.Close();
                        typeof(Companion).GetMethod("ShowFailure",Fields).Invoke(app,null);
                        Check(Field<int>(form,"preview")==9,"show a fault in the settings preview");
                        Click(form,PanelArt.Pause);
                        Check(Field<bool>(app,"paused") && Field<MouseFeed>(app,"feed")==null,"pause");
                        Click(form,PanelArt.Laser);
                        Check(Preferences.Read(data).Laser,"configure laser while paused");
                        Click(form,PanelArt.Close); Check(!form.Visible,"hide"); reset.Set(); request.Set();
                    } else if(step==4) {
                        Check(form.Visible,"relaunch request");
                        Check(!Preferences.Read(data).Laser,"restore signal");
                        Click(form,PanelArt.Pause);
                        Check(!Field<bool>(app,"paused") && Field<MouseFeed>(app,"feed")!=null,"resume");
                        Click(form,PanelArt.Close);
                        typeof(Companion).GetMethod("QueueInput",Fields).Invoke(app,new object[]{0x204,Cursor.Position,0});
                    } else if(step==5) {
                        Check(Field<float>(app,"ring")>0,"tap marker");
                        firstFrame=Field<int>(app,"frames");
                        sample.Restart(); timer.Interval=1050;
                    } else if(step==6) {
                        double fps=(Field<int>(app,"frames")-firstFrame)/sample.Elapsed.TotalSeconds;
                        Console.WriteLine("Economy, actual overlay (isolated desktop): {0:F1} FPS",fps);
                        Check(fps>5 && fps<63,"economy frame limit");
                        var items=Field<ToolStripMenuItem[]>(app,"choices");
                        items[PanelArt.Economy].PerformClick();
                        Check(!Preferences.Read(data).Economy,"back to uncapped mode");
                        firstFrame=Field<int>(app,"frames"); sample.Restart();
                    } else if(step==7) {
                        double fps=(Field<int>(app,"frames")-firstFrame)/sample.Elapsed.TotalSeconds;
                        Console.WriteLine("Uncapped, actual overlay (isolated desktop): {0:F1} FPS",fps);
                        Check(fps>5,"live uncapped frames");
                        var items=Field<ToolStripMenuItem[]>(app,"choices");
                        items[PanelArt.Toy+5].PerformClick();
                        Check(Preferences.Read(data).Toy==5,"tray quick switch");
                        items[PanelArt.Pause].PerformClick();
                        Check(Field<bool>(app,"paused"),"pause via tray");
                        timer.Interval=130;
                        items[PanelArt.Mode+1].PerformClick();
                    } else if(step==8) {
                        var pick=Field<Placement>(app,"placement");
                        Check(pick!=null && pick.Visible && Field<MouseFeed>(app,"feed")==null,"placing releases hooks");
                        Rectangle a=Screen.PrimaryScreen.WorkingArea;
                        chosen=new Point(a.Left+a.Width/2,a.Top+a.Height*2/3);
                        Pick(pick,MouseButtons.Left,chosen);
                        var prefs=Preferences.Read(data);
                        Check(prefs.Mode==Preferences.Fixed && prefs.Anchor==chosen,"commit position from paused mode");
                        Check(!Field<bool>(app,"paused") && Field<MouseFeed>(app,"feed")==null,"fixed visible, no feed");
                        typeof(Companion).GetMethod("QueueInput",Fields).Invoke(app,new object[]{0x201,Cursor.Position,0});
                    } else if(step==9) {
                        var m=Field<Motion>(app,"motion");
                        Check(m.X==chosen.X && m.Y==chosen.Y && m.Pet.Meal==0 && Field<float>(app,"ring")==0,"stationary and ignores clicks");
                        form.OpenAt(chosen);
                        Click(form,PanelArt.Laser);
                        Check(!Preferences.Read(data).Laser,"disabled laser setting");
                        Click(form,PanelArt.Mode+1);
                    } else if(step==10) {
                        Pick(Field<Placement>(app,"placement"),MouseButtons.Right,chosen);
                        Check(form.Visible && Preferences.Read(data).Anchor==chosen,"cancel returns to previous panel and pin");
                        Click(form,PanelArt.Mode+1);
                    } else if(step==11) {
                        chosen.Offset(45,5);
                        Pick(Field<Placement>(app,"placement"),MouseButtons.Left,chosen);
                        Check(Preferences.Read(data).Anchor==chosen,"move existing pin");
                        form.OpenAt(chosen);
                        Click(form,PanelArt.Mode+2);
                        Check(Preferences.Read(data).Mode==Preferences.Free && Field<MouseFeed>(app,"feed")==null,"roaming without hooks");
                        start=Field<Motion>(app,"motion").X; timer.Interval=980;
                    } else if(step==12) {
                        Check(Math.Abs(Field<Motion>(app,"motion").X-start)>8,"autonomous walking on isolated desktop");
                        var items=Field<ToolStripMenuItem[]>(app,"choices");
                        typeof(Companion).GetMethod("UpdateMenu",Fields).Invoke(app,null);
                        Check(!items[PanelArt.Laser].Enabled && items[PanelArt.Mode+2].Checked,"free mode menu");
                        items[PanelArt.Mode].PerformClick();
                        Check(Preferences.Read(data).Following && Field<MouseFeed>(app,"feed")!=null,"return to following");
                        items[PanelArt.Pause].PerformClick();
                        timer.Stop(); items[PanelArt.Exit].PerformClick();
                    }
                    step++;
                };
                timer.Start(); Application.Run(app);
                Check(step==13 && Field<bool>(app,"closed") && form.IsDisposed,"exit cleanup");
            }
            File.Delete(data);
        }
        public static int Main() {
            // The test thread owns a private, never activated desktop. No input is injected.
            IntPtr desktop=CreateDesktop("DScursorTest"+Guid.NewGuid().ToString("N"),IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);
            if(desktop==IntPtr.Zero) { Console.Error.WriteLine(new Win32Exception()); return 1; }
            Exception failure=null;
            var test=new Thread(new ThreadStart(delegate {
                try {
                    if(!SetThreadDesktop(desktop)) throw new Win32Exception();
                    Exercise();
                } catch(Exception ex) { failure=ex; }
            }));
            test.IsBackground=true; test.Start();
            if(!test.Join(20000)) { Console.Error.WriteLine("Timed out"); return 1; }
            CloseDesktop(desktop);
            if(failure!=null) { Console.Error.WriteLine(failure); return 1; }
            Console.WriteLine("PASS: isolated launch, panel, frame modes, tray, input hook, pause, resume, relaunch request, pick/reposition/cancel, free roaming, back to follow, exit.");
            return 0;
        }
    }
}
