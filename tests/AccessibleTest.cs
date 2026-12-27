using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace DScursor
{
    internal static class AccessibleTest
    {
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int options,int access,IntPtr attributes);
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desktop);
        [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
        static void Check(bool ok,string message) { if(!ok) throw new Exception(message); }

        static void Scheduling() {
            Point a=new Point(11,22),b=new Point(-33,44);
            int total=0;
            using(var started=new AutoResetEvent(false))
            using(var unlock=new AutoResetEvent(false))
            using(var done=new AutoResetEvent(false))
            using(var hover=new AccessibleHover(delegate(Point point) {
                Interlocked.Increment(ref total);
                if(Thread.CurrentThread.GetApartmentState()!=ApartmentState.MTA) return 0;
                started.Set(); unlock.WaitOne(2500); done.Set();
                return point==a?1:2;
            })) {
                for(int i=0;i<30;i++) hover.Sample(i%2==1?a:b,i*.08);
                hover.Sample(a,2.45); Check(!started.WaitOne(60),"sampling too early");
                hover.Sample(a,2.5); Check(started.WaitOne(1500),"missing MTA query");
                Check(hover.Sample(b,2.7)==0,"stale hover while moving");
                unlock.Set();Check(done.WaitOne(300),"worker release");
                Thread.Sleep(15);
                Check(hover.Sample(b,2.89)==0,"stale hover after move");
                Check(started.WaitOne(300),"new target");
                unlock.Set(); Check(done.WaitOne(300),"worker release");
                Check(SpinWait.SpinUntil(delegate {return hover.Sample(b,3.0)==2;},1000),"new result");
                for(int i=0;i<50;i++) hover.Sample(b,3.1+.01*i);
                Check(total==2,"duplicate requests");
                hover.Sample(b,4.0);Check(started.WaitOne(300),"refresh stationary target");
                hover.Reset(); unlock.Set(); Check(done.WaitOne(300),"worker release");
                Thread.Sleep(15); Check(hover.Sample(b,4.1)==0,"stale result after reset");
                hover.Sample(b,4.3);Check(started.WaitOne(300),"restart after reset");
                var clock=Stopwatch.StartNew(); hover.Dispose();
                Check(clock.ElapsedMilliseconds<300,"blocked on dispose");
                unlock.Set();Check(done.WaitOne(300),"worker release on dispose");
            }
        }
        static void Controls() {
            Application.EnableVisualStyles();
            using(var form=new Form { StartPosition=FormStartPosition.Manual, Location=new Point(24,24), Size=new Size(340,320) })
            using(var hover=new AccessibleHover()) {
                Control[] controls={new Button(),new TextBox(),new CheckBox(),new Button { Enabled=false },new LinkLabel { Text="Demo" }};
                int[] expected={1,2,1,0,1};
                for(int i=0;i<controls.Length;i++) {
                    controls[i].SetBounds(20,14+50*i,200,35); form.Controls.Add(controls[i]);
                }
                form.Show(); Application.DoEvents();
                for(int i=0;i<controls.Length;i++) {
                    Point point=controls[i].PointToScreen(new Point(5,5));
                    double t=i*10;
                    Check(hover.Sample(point,t)==0,"target must settle");
                    var clock=Stopwatch.StartNew();
                    int value=0;
                    do {
                        Application.DoEvents(); Thread.Sleep(10);
                        value=hover.Sample(point,t+.2+clock.Elapsed.TotalSeconds);
                        if(value!=0) break;
                    } while(clock.ElapsedMilliseconds<(expected[i]==0?240:3000));
                    Check(value==expected[i],"control "+controls[i].GetType().Name+" expected "+expected[i]+" got "+value);
                }
            }
        }

        public static int Main() {
            IntPtr desktop=CreateDesktop("DScursorAccessibleTest"+Guid.NewGuid().ToString("N"),IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);
            if(desktop==IntPtr.Zero) { Console.Error.WriteLine(new Win32Exception()); return 1; }
            Exception failure=null;
            var test=new Thread(new ThreadStart(delegate {
                try {
                    if(!SetThreadDesktop(desktop)) throw new Win32Exception();
                    Scheduling(); Controls();
                } catch(Exception ex) { failure=ex; }
            }));
            test.IsBackground=true; test.Start();
            if(!test.Join(15000)) { Console.Error.WriteLine("UI Automation timeout"); return 1; }
            CloseDesktop(desktop);
            if(failure!=null) { Console.Error.WriteLine(failure); return 1; }
            Console.WriteLine("PASS: UI Automation roles, disabled controls, settle delay, invalidation and asynchronous disposal.");
            return 0;
        }
    }
}
