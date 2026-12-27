using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DScursor
{
    // Render on the WinForms thread. Never hold a queued input or tray message
    // until the next frame, even during the low-rate pause checks.
    internal sealed class FramePump : IDisposable
    {
        internal enum Mode { Uncapped, Economy, Hidden, Paused }
        [StructLayout(LayoutKind.Sequential)]
        struct MSG {
            public IntPtr Window;
            public uint Id;
            public UIntPtr WParam;
            public IntPtr LParam;
            public uint Time;
            public Point Position;
            public uint Private;
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern bool PeekMessage(out MSG msg,IntPtr hwnd,uint first,uint last,uint remove);
        [DllImport("user32.dll")]
        static extern uint MsgWaitForMultipleObjectsEx(uint count,IntPtr handles,uint ms,uint mask,uint flags);
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
        const uint AllInput=0x04ff,InputAvailable=4;
        readonly Action tick;
        readonly Func<Mode> current;
        Mode mode;
        bool running,precise;
        double due,period;

        public FramePump(Action tick,Func<Mode> current) { this.tick=tick; this.current=current; }
        public void Start() {
            if(running) return;
            running=true;
            Application.Idle+=OnIdle;
        }
        void ChangeMode(Mode next) {
            if(precise) { timeEndPeriod(1); precise=false; }
            mode=next;
            if(mode==Mode.Economy) precise=timeBeginPeriod(1)==0;
            // Hidden means every desktop layer is suppressed over the app's own controls.
            period=mode==Mode.Economy?Stopwatch.Frequency/60.0:
                   mode==Mode.Hidden?Stopwatch.Frequency/30.0:
                   mode==Mode.Paused?Stopwatch.Frequency*.24:0;
            due=0;
        }
        void OnIdle(object sender,EventArgs e) {
            MSG message;
            while(running && !PeekMessage(out message,IntPtr.Zero,0,0,0)) {
                Mode next=current();
                if(mode!=next) ChangeMode(next);
                if(period>0) {
                    double now=Stopwatch.GetTimestamp();
                    if(due>now) {
                        uint ms=(uint)Math.Ceiling((due-now)*1000/Stopwatch.Frequency);
                        MsgWaitForMultipleObjectsEx(0,IntPtr.Zero,ms,AllInput,InputAvailable);
                        continue;
                    }
                    // Advance from the deadline to avoid accumulating rounding and draw time.
                    // Reset after a stall instead of rendering a backlog of missed frames.
                    if(now-due>=period) due=now;
                    due+=period;
                }
                tick();
            }
        }
        public void Dispose() {
            if(!running) return;
            running=false;
            Application.Idle-=OnIdle;
            ChangeMode(Mode.Uncapped);
        }
    }
}
