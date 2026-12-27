using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Timer=System.Windows.Forms.Timer;

[assembly: AssemblyTitle("DScursor")]
[assembly: AssemblyProduct("DScursor")]
[assembly: AssemblyDescription("一只抱着饭盆追鼠标的大肥鱼")]
[assembly: AssemblyVersion("2.0.2.0")]
[assembly: AssemblyFileVersion("2.0.2.0")]

namespace DScursor
{
    internal static class Program
    {
        const string ShowEvent=@"Local\DScursor.Companion.ShowPanel";
        const string ResetEvent=@"Local\DScursor.Companion.Restore";
        // Another pointer tool can own the same session's Windows cursor roles.
        // Do not let two tools repeatedly overwrite one another's cursors.
        internal static string OtherCursorTool() {
            using(var me=Process.GetCurrentProcess()) {
                foreach(string name in new[]{"ShibaCursor","CatCursor","RiceFishCursor","RiceFishTide","DScursor"}) {
                    bool found=false;
                    foreach(var other in Process.GetProcessesByName(name)) using(other) {
                        try {
                            if(other.Id==me.Id || me.SessionId!=other.SessionId) continue;
                            if(!string.Equals(other.MainModule.FileName,me.MainModule.FileName,StringComparison.OrdinalIgnoreCase))
                                found=true;
                        } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) { found=true; }
                    }
                    if(found) return name;
                }
            }
            return null;
        }
        [STAThread]
        public static int Main(string[] args) {
            string mode=args.Length==0?"":args[0];
            if(mode=="--watch-pointer") return Pointer.Watch(args);
            if(mode=="--restore") {
                try {
                    using(var reset=EventWaitHandle.OpenExisting(ResetEvent)) reset.Set();
                } catch(WaitHandleCannotBeOpenedException) {}
                return Pointer.Restore()?0:1;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if(mode=="--self-test") return Diagnostics.Run(args.Length>1?Path.GetFullPath(args[1]):
                Path.Combine(Preferences.Folder,"Diagnostics"));
            bool first;
            using(var request=new EventWaitHandle(false,EventResetMode.AutoReset,ShowEvent,out first)) {
                if(!first) { request.Set(); return 0; }
                using(var pointer=new Pointer()) {
                    try {
                        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                        using(var reset=new EventWaitHandle(false,EventResetMode.AutoReset,ResetEvent))
                        using(var app=new Companion(request,pointer,null,reset)) {
                            app.Start(mode=="--system-pointer",mode=="--settings");
                            Application.Run(app);
                        }
                        return 0;
                    } catch(Exception ex) {
                        pointer.Disable();
                        MessageBox.Show("DScursor 运行中断。\r\n"+ex.Message+"\r\n\r\n如需恢复系统指针，请运行 DScursor.exe --restore。",
                            "DScursor",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                        return 1;
                    }
                }
            }
        }
    }

    internal sealed partial class Companion : ApplicationContext
    {
        readonly EventWaitHandle request,reset;
        readonly Pointer pointer;
        readonly Layer pet=new Layer(),toy=new Layer(),ripple=new Layer();
        Point tapped;
        float ring;
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Preferences prefs;
        readonly string settingsFile;
        readonly ContextProbe probe=new ContextProbe();
        readonly AccessibleHover hover=new AccessibleHover();
        readonly FramePump frame;
        readonly Timer click=new Timer();
        readonly NotifyIcon tray=new NotifyIcon();
        readonly ContextMenuStrip menu=new ContextMenuStrip();
        readonly Icon icon;
        readonly SettingsForm panel;
        readonly Queue<MouseEvent> pending=new Queue<MouseEvent>();
        readonly ToolStripMenuItem[] choices=new ToolStripMenuItem[PanelArt.Count];
        MouseFeed feed;
        Motion motion;
        Rectangle display;
        double last,report,longest,retryAt,nextHealth;
        int frames,retries;
        float dpi=1;
        bool paused=true,closed,inMenu,busy,laserFailed,rendering;
        struct MouseEvent { public int Id,Delta; public Point Location; public bool Shift; }
        public Companion(EventWaitHandle bringToFront,Pointer cursor,string settingsPath=null,EventWaitHandle resetRequest=null) {
            reset=resetRequest;
            settingsFile=settingsPath??Preferences.FileName;
            prefs=settingsPath==null?Preferences.LoadCurrent():Preferences.Read(settingsFile);
            request=bringToFront; pointer=cursor;
            icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            panel=new SettingsForm(prefs,delegate { return paused; },SelectItem,icon);
            panel.VisibleChanged+=delegate { if(!closed && !panel.Visible) click.Stop(); };
            tray.Icon=icon; tray.Text="DScursor"; tray.ContextMenuStrip=menu;
            BuildMenu();
            click.Interval=SystemInformation.DoubleClickTime+10;
            click.Tick+=delegate { click.Stop(); OpenPanel(); };
            tray.MouseClick+=delegate(object sender,MouseEventArgs e) {
                if(e.Button==MouseButtons.Left) { click.Stop(); click.Start(); }
            };
            tray.MouseDoubleClick+=delegate(object sender,MouseEventArgs e) {
                if(e.Button==MouseButtons.Left) { click.Stop(); SelectItem(PanelArt.Pause); }
            };
            frame=new FramePump(Tick,delegate {
                if(paused) return FramePump.Mode.Paused;
                if(busy && !panel.Playing) return FramePump.Mode.Hidden;
                return prefs.Economy?FramePump.Mode.Economy:FramePump.Mode.Uncapped;
            });
        }
        public void Start(bool keepCursor,bool show) {
            bool firstRun=!File.Exists(settingsFile);
            if(keepCursor) prefs.Laser=false;
            tray.Visible=true;
            SetPaused(false);
            frame.Start();
            if(firstRun || show) OpenPanel();
            if(firstRun) Save();
        }
        void OpenPanel() { if(!closed && placement==null) panel.OpenAt(Cursor.Position); }
        ToolStripMenuItem Item(string text,int id) {
            var item=new ToolStripMenuItem(text); choices[id]=item;
            item.Click+=delegate { SelectItem(id); }; return item;
        }
        void BuildMenu() {
            menu.ShowImageMargin=true;
            menu.Items.Add("打开 DScursor 设置",null,delegate { OpenPanel(); });
            menu.Items.Add(new ToolStripSeparator());
            var activity=new ToolStripMenuItem("活动模式");
            activity.DropDownItems.Add(Item("跟随光标",PanelArt.Mode));
            activity.DropDownItems.Add(Item("定点停留，选择位置…",PanelArt.Mode+1));
            activity.DropDownItems.Add(Item("自由活动",PanelArt.Mode+2));
            menu.Items.Add(activity);
            var coats=new ToolStripMenuItem("配色"); var sizes=new ToolStripMenuItem("大小");
            var toys=new ToolStripMenuItem("道具");
            for(int i=0;i<WhalePet.Coats.Length;i++) coats.DropDownItems.Add(Item(WhalePet.Coats[i],PanelArt.Coat+i));
            for(int i=0;i<Preferences.Sizes.Length;i++) sizes.DropDownItems.Add(Item(Preferences.Sizes[i],PanelArt.Size+i));
            for(int i=0;i<ToyArt.Count;i++) toys.DropDownItems.Add(Item(ToyArt.Name(i),PanelArt.Toy+i));
            menu.Items.Add(coats); menu.Items.Add(sizes); menu.Items.Add(toys);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item("红点光标",PanelArt.Laser));
            menu.Items.Add(Item("省电模式",PanelArt.Economy));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item("暂停陪伴",PanelArt.Pause));
            menu.Items.Add(Item("退出程序",PanelArt.Exit));
            menu.Opening+=delegate { inMenu=true; click.Stop(); UpdateMenu(); };
            menu.Closed+=delegate { inMenu=false; };
        }
        void UpdateMenu() {
            for(int i=PanelArt.Coat;i<PanelArt.Laser;i++) choices[i].Checked=
                i==prefs.Coat+PanelArt.Coat || i==prefs.Size+PanelArt.Size || i==prefs.Toy+PanelArt.Toy;
            for(int k=0;k<3;k++) choices[PanelArt.Mode+k].Checked=prefs.Mode==k;
            choices[PanelArt.Laser].Enabled=prefs.Following;
            choices[PanelArt.Laser].Checked=prefs.Following && prefs.Laser; choices[PanelArt.Economy].Checked=prefs.Economy;
            choices[PanelArt.Pause].Text=paused?"继续陪伴":"暂停并恢复系统指针";
        }
        void ShowFailure() {
            motion.Failure();
            if(panel.Visible) panel.PreviewFailure();
        }
        void Save() {
            if(!prefs.Save(settingsFile)) {
                ShowFailure();
                tray.ShowBalloonTip(3500,"DScursor","本次设置已生效，但无法写入本地设置文件。",ToolTipIcon.Warning);
            }
        }
        void SelectItem(int id) {
            if(closed) return;
            if(id==PanelArt.Exit) { ExitThread(); return; }
            if(placement!=null) return;
            if(id>=PanelArt.Mode) { ChangeMode(id-PanelArt.Mode); return; }
            if(id==PanelArt.Laser && !prefs.Following) return;
            if(id==PanelArt.Pause) SetPaused(!paused);
            else {
                if(id==PanelArt.Laser) { prefs.Laser=!prefs.Laser; laserFailed=false; ApplyPointer(); }
                else if(id==PanelArt.Economy) prefs.Economy=!prefs.Economy;
                else if(id>=PanelArt.Toy) prefs.Toy=id-PanelArt.Toy;
                else if(id>=PanelArt.Size) {
                    prefs.Size=id-PanelArt.Size;
                    if(!prefs.Following && !paused) SetDetachedArea();
                }
                else if(id>=PanelArt.Coat) prefs.Coat=id-PanelArt.Coat;
                Save();
            }
            panel.Invalidate();
        }
        void Fallback() {
            if(laserFailed || !prefs.Laser) return;
            ShowFailure();
            laserFailed=true; prefs.Laser=false; pointer.Disable(); panel.Invalidate();
            tray.ShowBalloonTip(3500,"DScursor","红点暂时不可用，已保留系统指针。大肥鱼会继续跟随。",ToolTipIcon.Info);
        }
        void ApplyPointer() {
            if(paused || !prefs.Following || !prefs.Laser) pointer.Disable();
            else {
                // Never leave a low-level hook waiting on a watcher startup handshake.
                bool unhook=feed!=null && !pointer.Enabled;
                if(unhook) { feed.Dispose(); feed=null; }
                try {
                    // Check on initial launch, resume and explicit re-enable. Leave any
                    // existing pointer untouched, including when this process exits.
                    string other=pointer.Enabled?null:Program.OtherCursorTool();
                    if(other!=null) {
                        ShowFailure(); prefs.Laser=false; panel.Invalidate();
                        string tip=other=="RiceFishCursor" || other=="RiceFishTide"
                            ? "旧版大肥鱼仍在运行。先从旧版托盘菜单退出，再在 DScursor 设置里开启红点。"
                            : other=="ShibaCursor"
                            ? "想只看大肥鱼，请双击托盘里的柴犬图标暂停柴柴。退出柴柴后可在这里开启红点。"
                            : "检测到其他光标程序。退出它后，可在 DScursor 设置中开启红点。";
                        tray.ShowBalloonTip(5000,"已保留当前指针",tip,ToolTipIcon.Info);
                    } else if(!pointer.Enable(dpi)) Fallback();
                }
                finally { if(unhook) feed=new MouseFeed(QueueInput); }
            }
        }
        void CheckRecovery() {
            if(reset!=null && reset.WaitOne(0)) {
                prefs.Laser=false; pointer.Disable(); Save(); panel.Invalidate();
            }
            if(!pointer.RecoveryNeeded) { retries=0; return; }
            double now=clock.Elapsed.TotalSeconds;
            if(now<retryAt) return;
            retryAt=now+(retries<4?.28:2);
            pointer.Disable();
            if(pointer.RecoveryNeeded && ++retries==4) {
                ShowFailure();
                tray.ShowBalloonTip(5000,"系统指针恢复中","Windows 暂未恢复指针。可以在鼠标属性中重新应用指针方案。",ToolTipIcon.Warning);
            }
        }
        void SetPaused(bool value) {
            if(value && !paused && prefs.Mode==Preferences.Free && motion!=null) freeOrigin=Feet();
            paused=value; pending.Clear(); probe.Reset(); hover.Reset();
            if(feed!=null) { feed.Dispose(); feed=null; }
            if(paused) {
                pointer.Disable(); pet.Hide(); toy.Hide(); ripple.Hide(); ring=0;
                tray.Text="DScursor · 已暂停 · 双击继续";
            } else {
                if(!prefs.Following) {
                    StartDetached();
                    return;
                }
                motion=new Motion(); Point p=Cursor.Position;
                display=Screen.FromPoint(p).Bounds; dpi=MouseFeed.ScaleAt(p);
                motion.Step(1/60f,p,display,prefs.Scale*dpi,false);
                busy=OverSettings(p); PaintLayers(); ApplyPointer();
                feed=new MouseFeed(QueueInput);
                last=report=clock.Elapsed.TotalSeconds; frames=0; longest=0;
                tray.Text="DScursor · "+ModeTitle+" · 单击设置 · 双击暂停";
            }
        }
        void QueueInput(int id,Point p,int delta) {
            if(closed || paused || !prefs.Following || (id!=0x202 && (inMenu || panel.Choosing))) return;
            if(pending.Count<128) pending.Enqueue(new MouseEvent { Id=id,Location=p,Delta=delta,Shift=id==0x204 && MouseFeed.ShiftDown });
        }
        bool OverSettings(Point p) {
            return inMenu || panel.OverControl(p);
        }
        void Tick() {
            if(closed || rendering) return;
            rendering=true;
            try {
                if(request.WaitOne(0)) OpenPanel();
                CheckRecovery();
                if(paused) return;
                panel.PreviewFrame();
                double now=clock.Elapsed.TotalSeconds;
                float dt=(float)(now-last); last=now;
                if(!prefs.Following) {
                    StepDetached(dt,now);
                    RecordFrame(now,dt);
                    return;
                }
                Point p=Cursor.Position;
                if(!display.Contains(p) || now-report>3) {
                    display=Screen.FromPoint(p).Bounds;
                    float next=MouseFeed.ScaleAt(p);
                    if(next!=dpi) { dpi=next; ApplyPointer(); }
                }
                ring=Math.Max(0,ring-dt/.29f);
                busy=OverSettings(p);
                if(busy) {
                    probe.Reset(); hover.Reset(); motion.Context(0,0,false);
                } else {
                    if(pending.Count!=0) probe.MouseActivity(now);
                    probe.Update(p,now,pointer.Enabled);
                    if(probe.InputPulse) motion.Wake();
                    int kind=probe.Kind;
                    if(kind==0 && !motion.Held && !probe.Fault && probe.Typing<.1f) kind=hover.Sample(p,now);
                    else hover.Reset();
                    motion.Context(kind,probe.Typing,probe.Fault);
                }
                while(pending.Count>0) {
                    var e=pending.Dequeue();
                    if(e.Id!=0x202 && (e.Location==p?busy:OverSettings(e.Location))) continue;
                    motion.Input(e.Id,e.Location,e.Delta,e.Shift);
                    if(e.Id==0x201 || e.Id==0x204 || e.Id==0x207) { tapped=e.Location; ring=1; }
                }
                motion.Step(dt,p,display,dpi*prefs.Scale,MouseFeed.LeftDown);
                PaintLayers();
                if(prefs.Laser) {
                    pointer.Drag(motion.Held && !busy);
                    if(!pointer.Enabled) Fallback();
                    else if(now>=nextHealth) {
                        nextHealth=now+1;
                        if(!pointer.Healthy()) Fallback();
                    }
                }
                RecordFrame(now,dt);
            } finally { rendering=false; }
        }
        void RecordFrame(double now,float dt) {
            if(busy) { frames=0; longest=0; report=now; return; }
            frames++; longest=Math.Max(longest,dt);
            if(now-report>=3) {
                tray.Text=string.Format("DScursor · {0} · {1:F1} FPS · 最长 {2:F0} ms",ModeTitle,frames/(now-report),longest*1000);
                frames=0; longest=0; report=now;
            }
        }
        void PaintLayers() {
            // Hide desktop sprites over our own controls so the settings stay readable.
            if(busy) { pet.Hide(); toy.Hide(); ripple.Hide(); ring=0; return; }
            float s=dpi*prefs.Scale;
            int radius=(int)Math.Ceiling(93*s)+2, ground=(int)Math.Ceiling(137*s)+2;
            Graphics g=pet.Begin(radius*2,ground+(int)Math.Ceiling(48*s)+2);
            motion.Pet.Item=prefs.Toy;
            // The layer moves in pixels. Keep subpixel motion inside the vector drawing.
            int px=(int)Math.Round(motion.X), py=(int)Math.Round(motion.Y);
            new WhalePet(g,prefs.Coat).Draw(motion.Pet,radius+(motion.X-px),ground+(motion.Y-py),s);
            pet.Present(px-radius,py-ground,255);
            if(motion.Opacity>0) {
                float size=37*motion.ToyScale;
                int half=(int)Math.Ceiling(size*.73f)+1;
                int tx=(int)Math.Round(motion.ToyX),ty=(int)Math.Round(motion.ToyY);
                ToyArt.Draw(toy.Begin(2*half,2*half),prefs.Toy,half+(motion.ToyX-tx),half+(motion.ToyY-ty),size,motion.Angle);
                toy.Present(tx-half,ty-half,(byte)(255*motion.Opacity));
            } else toy.Hide();
            if(motion.Held) ring=0;
            if(ring>0) {
                int half=(int)Math.Ceiling(23*dpi);
                float r=(20-ring*13)*dpi;
                var light=ripple.Begin(2*half,2*half);
                using(var white=new Pen(Color.White,3.5f*dpi))
                using(var coral=new Pen(Ink.C(0xF53537),1.9f*dpi)) {
                    light.DrawEllipse(white,half-r,half-r,r*2,r*2);
                    light.DrawEllipse(coral,half-r,half-r,r*2,r*2);
                }
                ripple.Present(tapped.X-half,tapped.Y-half,(byte)(ring*205));
            } else ripple.Hide();
        }
        protected override void ExitThreadCore() { CleanUp(); base.ExitThreadCore(); }
        protected override void Dispose(bool disposing) {
            if(disposing) CleanUp();
            base.Dispose(disposing);
        }
        void CleanUp() {
            if(closed) return;
            closed=true; frame.Dispose(); probe.Dispose(); hover.Dispose(); click.Stop();
            if(placement!=null) placement.Dispose();
            if(feed!=null) feed.Dispose();
            pointer.Disable(); tray.Visible=false; panel.Dispose();
            tray.Dispose(); menu.Dispose(); icon.Dispose(); click.Dispose();
            pet.Dispose(); toy.Dispose(); ripple.Dispose();
        }
    }
}
