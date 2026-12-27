using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;

namespace DScursor
{
    // Fallback for apps that keep an arrow over links and draw their own controls.
    // One worker, one pending location, no UI Automation calls on the frame thread.
    internal sealed class AccessibleHover : IDisposable
    {
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint thread);
        [DllImport("user32.dll")] static extern bool SetThreadDesktop(IntPtr desktop);

        readonly object gate=new object();
        readonly IntPtr desktop=GetThreadDesktop(GetCurrentThreadId());
        readonly Func<Point,int> lookup;
        bool tracking,pending,disposed;
        int version,kind;
        double due,stationary;
        Point location;

        public AccessibleHover() : this(Identify) { }
        internal AccessibleHover(Func<Point,int> query) {
            lookup=query;
            var worker=new Thread(Run) { IsBackground=true,Name="DScursorHover" };
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();
        }

        public int Sample(Point p,double now) {
            lock(gate) {
                if(disposed) return 0;
                if(!tracking || p!=location) {
                    tracking=true; location=p; version++; pending=false; kind=0;
                    stationary=now; due=now+.15;
                } else if(now>=due) {
                    due=now+(now-stationary<5?.9:5);
                    pending=true;
                    Monitor.Pulse(gate);
                }
                return kind;
            }
        }

        public void Reset() {
            lock(gate) {
                if(!tracking) return;
                tracking=pending=false; location=Point.Empty; kind=0; version++;
            }
        }

        void Run() {
            // Stay on the caller's desktop, including during private desktop tests.
            if(desktop==IntPtr.Zero || !SetThreadDesktop(desktop)) return;
            for(;;) {
                Point point;
                int request;
                lock(gate) {
                    while(!pending && !disposed) Monitor.Wait(gate);
                    if(disposed) return;
                    point=location; request=version; pending=false;
                }
                int result;
                try { result=lookup(point); }
                catch(Exception) { result=0; } // Provider closed, unavailable or denied.
                lock(gate) {
                    if(disposed) return;
                    if(request==version) kind=result;
                }
            }
        }

        static int Identify(Point point) {
            var cache=new CacheRequest { TreeScope=TreeScope.Element,
                AutomationElementMode=AutomationElementMode.None };
            cache.Add(AutomationElement.ControlTypeProperty);
            cache.Add(AutomationElement.IsEnabledProperty);
            using(cache.Activate()) {
                var target=AutomationElement.FromPoint(new System.Windows.Point(point.X,point.Y));
                if(target==null || !target.Cached.IsEnabled) return 0;
                ControlType type=target.Cached.ControlType;
                if(type==ControlType.Edit) return 2;
                if(type==ControlType.Button || type==ControlType.Hyperlink || type==ControlType.SplitButton ||
                    type==ControlType.CheckBox || type==ControlType.RadioButton || type==ControlType.MenuItem ||
                    type==ControlType.TabItem) return 1;
                return 0;
            }
        }

        public void Dispose() {
            // A slow provider must never hold up closing the app or restoring the pointer.
            lock(gate) {
                disposed=true; pending=tracking=false; location=Point.Empty; kind=0;
                Monitor.Pulse(gate);
            }
        }
    }
}
