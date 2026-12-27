using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace DScursor
{
    // All sampling runs on the companion's UI thread. Never request window text,
    // inspect key codes, or install an input hook here.
    internal sealed class ContextProbe : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct CursorInfo {
            public int Size,Flags;
            public IntPtr Handle;
            public Point Location;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct LastInput { public int Size; public uint Time; }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct IconInfo {
            public int Size,IsIcon,X,Y;
            public IntPtr Mask,Color;
            public ushort Resource;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string Module;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string Name;
        }

        [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput input);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern int GetDlgCtrlID(IntPtr window);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetIconInfoEx(IntPtr icon,ref IconInfo info);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadCursor(IntPtr module,IntPtr id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadIcon(IntPtr module,IntPtr id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowLong(IntPtr window,int index);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RealGetWindowClass(IntPtr window,StringBuilder name,int limit);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string name,string text);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr window,uint message,IntPtr w,IntPtr l,uint flags,uint milliseconds,out IntPtr result);

        public int Kind { get; private set; } // normal, clickable, text, busy
        public float Typing { get; private set; }
        public bool InputPulse { get; private set; } // One update, even for a single input.
        public bool Fault { get; private set; }

        readonly StringBuilder name=new StringBuilder(256);
        CursorInfo cursor=new CursorInfo { Size=Marshal.SizeOf(typeof(CursorInfo)) };
        LastInput input=new LastInput { Size=Marshal.SizeOf(typeof(LastInput)) };
        IntPtr arrow,hand,beam,wait,starting;
        Point previous;
        bool red,haveInput;
        uint previousInput;
        double nextSample,nextDialog,nextRoles,quietUntil,lastSample,activity;

        public void Update(Point p,double now,bool redPointer) {
            InputPulse=false;
            if(p!=previous) { previous=p; MouseActivity(now); }
            if(now<nextSample && redPointer==red) return;
            nextSample=now+.04;
            if(redPointer!=red || now>=nextRoles) {
                // SetSystemCursor replaces each role's artwork. Use the shared role
                // handles, refreshed on mode changes, without comparing bitmap pixels.
                red=redPointer; nextRoles=now+1;
                arrow=LoadCursor(IntPtr.Zero,(IntPtr)32512);
                beam=LoadCursor(IntPtr.Zero,(IntPtr)32513);
                wait=LoadCursor(IntPtr.Zero,(IntPtr)32514);
                hand=LoadCursor(IntPtr.Zero,(IntPtr)32649);
                starting=LoadCursor(IntPtr.Zero,(IntPtr)32650);
            }
            Kind=Hover(p);
            if(now>=nextDialog) {
                nextDialog=now+.2;
                Fault=IsErrorDialog(GetForegroundWindow());
            }
            bool valid=GetLastInputInfo(ref input);
            SampleActivity(now,valid,input.Time);
        }

        // The existing mouse queue also calls this on buttons and wheel events,
        // including fast clicks that start and finish between polls.
        public void MouseActivity(double now) {
            quietUntil=now+.16;
            InputPulse=false;
            activity=Typing=0;
        }

        void SampleActivity(double now,bool valid,uint stamp) {
            double elapsed=now-lastSample;
            activity*=Math.Exp(-elapsed/.48);
            InputPulse=valid && haveInput && previousInput!=stamp && now>=quietUntil && elapsed<.3;
            if(InputPulse) activity=Math.Min(7,activity+1);
            // A single input or an isolated key press/release is not a typing burst.
            Typing=(float)Math.Min(1,Math.Max(0,(activity-2.1)/3.2));
            previousInput=stamp; lastSample=now; haveInput=valid;
        }

        string WindowClass(IntPtr window) {
            return RealGetWindowClass(window,name,name.Capacity)==0?"":name.ToString();
        }
        int CursorKind(IntPtr h) {
            if(h==IntPtr.Zero || h==arrow) return 0;
            if(h==wait || h==starting) return 3;
            if(h==hand) return 1;
            return h==beam?2:0;
        }
        int Hover(Point p) {
            if(GetCursorInfo(ref cursor) && (cursor.Flags&1)!=0) {
                int kind=CursorKind(cursor.Handle);
                if(kind!=0) return kind;
            }
            // Standard buttons often keep an arrow. RealGetWindowClass also
            // recognizes subclasses such as WinForms Button and TextBox.
            IntPtr window=WindowFromPoint(p);
            if(window==IntPtr.Zero || !IsWindowEnabled(window)) return 0;
            string cls=WindowClass(window);
            if(cls=="Button" || cls.StartsWith("WindowsForms10.BUTTON.",StringComparison.OrdinalIgnoreCase))
                return (GetWindowLong(window,-16)&15)==7?0:1; // BS_GROUPBOX
            if(cls=="SysLink") return 1;
            if(cls=="Edit" || cls.StartsWith("WindowsForms10.EDIT.",StringComparison.OrdinalIgnoreCase) ||
               cls.StartsWith("RichEdit",StringComparison.OrdinalIgnoreCase) ||
               cls.StartsWith("WindowsForms10.RichEdit",StringComparison.OrdinalIgnoreCase)) return 2;
            return 0;
        }

        bool IsErrorDialog(IntPtr dialog) {
            if(dialog==IntPtr.Zero || !IsWindowVisible(dialog) || WindowClass(dialog)!="#32770") return false;
            const int GwlStyle=-16,TypeMask=31,Icon=3;
            const uint GetIcon=0x171,BlockAbortIfHungAndErrorOnExit=0x23;
            IntPtr child=IntPtr.Zero;
            for(int i=0;i<12;i++) {
                child=FindWindowEx(dialog,child,"Static",null);
                if(child==IntPtr.Zero) break;
                if((GetWindowLong(child,GwlStyle)&TypeMask)!=Icon || !IsWindowVisible(child)) continue;
                // Bound cross-thread latency to one short STM_GETICON query per poll.
                IntPtr result;
                if(SendMessageTimeout(child,GetIcon,IntPtr.Zero,IntPtr.Zero,BlockAbortIfHungAndErrorOnExit,4,out result)==IntPtr.Zero ||
                   result==IntPtr.Zero) return false;
                if(result==LoadIcon(IntPtr.Zero,(IntPtr)32513)) return true; // IDI_ERROR
                // Themed Windows message boxes use a separate shell icon (SIID_ERROR,
                // imageres #98). Limit that fallback to the standard message-box icon control.
                if(GetDlgCtrlID(child)!=20) return false;
                var info=new IconInfo { Size=Marshal.SizeOf(typeof(IconInfo)) };
                if(!GetIconInfoEx(result,ref info)) return false;
                try { return info.IsIcon!=0 && info.Resource==98; }
                finally {
                    if(info.Mask!=IntPtr.Zero) DeleteObject(info.Mask);
                    if(info.Color!=IntPtr.Zero) DeleteObject(info.Color);
                }
            }
            return false;
        }

        public void Reset() {
            Kind=0; Fault=InputPulse=haveInput=false; previous=Point.Empty;
            nextSample=nextDialog=nextRoles=lastSample=quietUntil=activity=Typing=0;
            input.Time=previousInput=0;
        }
        // LoadCursor/LoadIcon return shared system objects. The application must not free them.
        public void Dispose() { Reset(); }
    }
}
