using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Timer=System.Windows.Forms.Timer;

namespace DScursor
{
    // The fixture and its dialog helper share a private desktop. It is never
    // activated. No cursor changes, input hooks or simulated keystrokes are used.
    internal static class ContextTest
    {
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int options,int access,IntPtr attributes);
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr OpenDesktop(string name,int flags,bool inherited,int access);
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desktop);
        [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadCursor(IntPtr module,IntPtr id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string name,string title);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool PostMessage(IntPtr window,uint message,IntPtr w,IntPtr l);

        static void Check(bool ok,string message) { if(!ok) throw new Exception(message); }
        static object Call(ContextProbe probe,string method,params object[] args) {
            return typeof(ContextProbe).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(probe,args);
        }
        static void Typing(ContextProbe probe) {
            const string sample="SampleActivity";
            probe.Reset();
            Call(probe,sample,0.0,true,0u);
            Check(!probe.InputPulse,"Baseline must not wake the pet");
            Call(probe,sample,.05,true,1u);
            Check(probe.InputPulse && probe.Typing==0,"An isolated input wakes without a typing burst");
            Call(probe,sample,.10,true,1u);
            Check(!probe.InputPulse,"Stale input must not repeat");
            for(uint i=3;i<30;i++) Call(probe,sample,i*.05,true,i);
            Check(probe.Typing==1,"Typing burst");
            for(uint i=30;i<60;i++) Call(probe,sample,i*.05,true,29u);
            Check(probe.Typing==0,"Activity decay");
            for(uint i=60;i<100;i++) {
                if(i%3==0) probe.MouseActivity(i*.05);
                Call(probe,sample,i*.05,true,i);
                Check(!probe.InputPulse && probe.Typing==0,"Mouse clicks and wheel events are excluded");
            }
            probe.Reset();
        }
        static void Controls(ContextProbe probe) {
            using(var form=new Form { Width=380,Height=380,StartPosition=FormStartPosition.Manual,Location=new Point(32,32) }) {
                var controls=new Control[] {new Button(),new TextBox(),new RichTextBox(),new CheckBox(),new GroupBox()};
                var expected=new[]{1,2,2,1,0};
                for(int i=0;i<controls.Length;i++) {
                    controls[i].SetBounds(8,8+i*52,147,36); form.Controls.Add(controls[i]);
                }
                form.Show(); Application.DoEvents();
                double now=0;
                foreach(bool red in new[]{false,true}) {
                    for(int i=0;i<controls.Length;i++) {
                        now+=.1; probe.Update(controls[i].PointToScreen(new Point(8,8)),now,red);
                        Check(probe.Kind==expected[i],"Control "+controls[i].GetType().Name);
                    }
                    int[] roles={32512,32513,32514,32649,32650};
                    int[] kinds={0,2,3,1,3};
                    for(int i=0;i<roles.Length;i++) {
                        IntPtr h=LoadCursor(IntPtr.Zero,(IntPtr)roles[i]);
                        Check((int)Call(probe,"CursorKind",h)==kinds[i],"Shared cursor role "+roles[i]);
                    }
                }
            }
        }

        static readonly MessageBoxIcon[] Icons={MessageBoxIcon.Error,MessageBoxIcon.Warning,MessageBoxIcon.Information};
        static void ShowDialogs(string id) {
            foreach(var icon in Icons) using(var timer=new Timer { Interval=1800 }) {
                timer.Tick+=delegate { timer.Stop(); PostMessage(GetActiveWindow(),0x10,IntPtr.Zero,IntPtr.Zero); };
                timer.Start(); MessageBox.Show("Test",id+icon,MessageBoxButtons.OK,icon);
            }
        }
        static void VerifyDialogs(ContextProbe probe,string id,string style) {
            var config=new ProcessStartInfo(Application.ExecutablePath,style+" "+id) { UseShellExecute=false,CreateNoWindow=true };
            using(var helper=Process.Start(config)) {
                foreach(var icon in Icons) {
                    IntPtr h=IntPtr.Zero;
                    for(int i=0;i<300;i++) {
                        h=FindWindowEx(IntPtr.Zero,IntPtr.Zero,"#32770",id+icon);
                        if(h!=IntPtr.Zero) break;
                        Thread.Sleep(15);
                    }
                    Check(h!=IntPtr.Zero,"Missing dialog "+icon);
                    // Allow the separate process to finish initializing the dialog.
                    Thread.Sleep(100);
                    bool detected=(bool)Call(probe,"IsErrorDialog",h);
                    PostMessage(h,0x10,IntPtr.Zero,IntPtr.Zero);
                    Check(detected==(icon==MessageBoxIcon.Error),"Dialog "+icon);
                }
                Check(helper.WaitForExit(4000) && helper.ExitCode==0,"Dialog helper did not finish");
            }
        }
        public static int Main(string[] args) {
            Guid key=Guid.NewGuid();
            bool helper=args.Length==2;
            if(helper && !Guid.TryParseExact(args[1],"N",out key)) return 1;
            string id=key.ToString("N"),name="DScursorContextTest"+id;
            IntPtr desktop=helper?OpenDesktop(name,0,false,0x1ff):CreateDesktop(name,IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);
            if(desktop==IntPtr.Zero) { Console.Error.WriteLine(new Win32Exception()); return 1; }
            Exception failure=null;
            var test=new Thread(new ThreadStart(delegate {
                try {
                    if(!SetThreadDesktop(desktop)) throw new Win32Exception();
                    if(args[0]=="themed") Application.EnableVisualStyles();
                    if(helper) { ShowDialogs(id); return; }
                    using(var probe=new ContextProbe()) {
                        Typing(probe); Controls(probe); VerifyDialogs(probe,id,args[0]);
                    }
                } catch(Exception e) { failure=e; }
            }));
            test.IsBackground=true; test.Start();
            if(!test.Join(20000)) { Console.Error.WriteLine("Context test timed out"); return 1; }
            CloseDesktop(desktop);
            if(failure!=null) { Console.Error.WriteLine(failure); return 1; }
            if(!helper) Console.WriteLine("PASS {0} controls, cursor roles, cross-process dialogs, typing and mouse exclusion.",args[0]);
            return 0;
        }
    }
}
