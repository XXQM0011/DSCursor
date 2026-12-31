using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DScursor
{
    internal sealed class SettingsForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int size);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint kind);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        readonly Preferences prefs;
        readonly Action<int> command;
        readonly Func<bool> paused;
        readonly Stopwatch time=Stopwatch.StartNew();
        readonly ToolTip hints=new ToolTip { InitialDelay=550, ShowAlways=true, ReshowDelay=150 };
        float zoom=1,playTime=-10;
        Pose previewPose;
        readonly ContextMenuStrip actions=new ContextMenuStrip { ShowImageMargin=false };
        Bitmap landscape;
        int preview;
        bool showing;
        public bool Choosing { get { return actions.Visible; } }
        int hover=-1,key=-1,pressed=-1;
        static readonly int[] TabItems={
            PanelArt.Actions,PanelArt.Close,PanelArt.Scene,
            PanelArt.Mode,PanelArt.Mode+1,PanelArt.Mode+2,
            PanelArt.Size,PanelArt.Size+1,PanelArt.Size+2,
            PanelArt.Toy,PanelArt.Toy+1,PanelArt.Toy+2,PanelArt.Toy+3,PanelArt.Toy+4,PanelArt.Toy+5,
            PanelArt.Laser,PanelArt.Economy,PanelArt.Pause,PanelArt.Exit
        };
        public bool OverControl(Point p) {
            if(!Visible) return false;
            if(Choosing) return true;
            if(!Bounds.Contains(p) || IsIconic(Handle)) return false;
            IntPtr top=WindowFromPoint(p);
            return top==Handle || (top!=IntPtr.Zero && GetAncestor(top,2)==Handle);
        }
        public SettingsForm(Preferences p,Func<bool> getPaused,Action<int> click,Icon icon) {
            prefs=p; command=click; paused=getPaused;
            Text="DScursor"; Icon=icon; AutoScaleMode=AutoScaleMode.None;
            AccessibleName="DScursor 设置";
            FormBorderStyle=FormBorderStyle.None; MaximizeBox=MinimizeBox=false;
            BackColor=Ink.C(0xFFFCF6); StartPosition=FormStartPosition.Manual; DoubleBuffered=true;
            SetStyle(ControlStyles.ResizeRedraw|ControlStyles.AllPaintingInWmPaint,true);
            for(int i=0;i<Pose.Titles.Length;i++) {
                int index=i;
                if(i==4 || i==10 || i==14 || i==21 || i==24 || i==26) actions.Items.Add(new ToolStripSeparator());
                var choice=(ToolStripMenuItem)actions.Items.Add(Pose.Titles[i],null,delegate { Play(index); });
                if(i==16) choice.ShortcutKeyDisplayString="Shift + 右键";
                if(i==25) choice.ShortcutKeyDisplayString="右键";
            }
            FormClosing+=delegate(object sender,FormClosingEventArgs e) {
                if(e.CloseReason==CloseReason.UserClosing) { e.Cancel=true; Hide(); }
            };
        }
        Rectangle SceneBounds() {
            return Rectangle.Ceiling(new RectangleF(23*zoom,64*zoom,434*zoom,178*zoom));
        }
        public bool Playing { get { return Visible && ContainsFocus && !paused(); } }
        public void PreviewFrame() {
            if(!Playing) return;
            if(showing && time.Elapsed.TotalSeconds-playTime>=Pose.Duration) { showing=false; Invalidate(); }
            else Invalidate(SceneBounds());
        }
        public void PreviewFailure() { Play(9); }
        void Play(int index) {
            if(paused()) return;
            preview=index; showing=true; playTime=(float)time.Elapsed.TotalSeconds;
            hints.Hide(this); Invalidate();
        }
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            int corner=2; DwmSetWindowAttribute(Handle,33,ref corner,4);
        }
        protected override CreateParams CreateParams {
            get { var cp=base.CreateParams; cp.ClassStyle|=0x20000; return cp; }
        }
        protected override void Dispose(bool disposing) {
            if(disposing) { hints.Dispose(); actions.Dispose(); if(landscape!=null) landscape.Dispose(); }
            base.Dispose(disposing);
        }
        public void OpenAt(Point where) {
            if(!Visible) {
                Rectangle area=Screen.FromPoint(where).WorkingArea;
                SetZoom(MouseFeed.ScaleAt(where),area);
                Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);
                Show();
            }
            Activate(); BringToFront(); Invalidate();
        }
        void SetZoom(float dpi,Rectangle area) {
            zoom=Math.Min(dpi,Math.Min((area.Height-18f)/PanelArt.Height,(area.Width-16f)/PanelArt.Width));
            if(landscape!=null) landscape.Dispose();
            landscape=Seaside.Landscape(zoom);
            ClientSize=new Size((int)Math.Round(PanelArt.Width*zoom),(int)Math.Round(PanelArt.Height*zoom));
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x02e0) {
                var r=(NativeRect)Marshal.PtrToStructure(m.LParam,typeof(NativeRect));
                Rectangle area=Screen.FromRectangle(Rectangle.FromLTRB(r.L,r.T,r.R,r.B)).WorkingArea;
                SetZoom((m.WParam.ToInt32()&65535)/96f,area);
                Location=new Point(Math.Max(area.X,Math.Min(area.Right-Width,r.L)),Math.Max(area.Y,Math.Min(area.Bottom-Height,r.T)));
                Invalidate(); return;
            }
            base.WndProc(ref m);
        }
        [StructLayout(LayoutKind.Sequential)] struct NativeRect { public int L,T,R,B; }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.ScaleTransform(zoom,zoom);
            float t=paused()?0:(float)time.Elapsed.TotalSeconds;
            float elapsed=t-playTime;
            float progress=Math.Max(0,Math.Min(1,elapsed/.65f));
            float lift=(float)Math.Sin(Math.PI*progress);
            var pose=Pose.Preview(previewPose,preview,elapsed,t,prefs.Toy);
            previewPose=pose;
            if(paused()) { pose=new Pose{ Lie=1,Sleep=1,Sit=1 }; lift=0; }
            if(SceneBounds().Contains(e.ClipRectangle)) {
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                e.Graphics.PixelOffsetMode=PixelOffsetMode.HighQuality;
                PanelArt.SceneArt(e.Graphics,prefs,pose,lift*32,progress*360,landscape);
            } else new PanelArt(e.Graphics,prefs,paused(),hover,key).Draw(pose,lift*32,progress*360,showing?Pose.Titles[preview]:null,landscape);
            base.OnPaint(e);
        }
        bool ItemEnabled(int id) {
            if(id==PanelArt.Laser) return prefs.Mode==0;
            if(id==PanelArt.Scene || id==PanelArt.Actions) return !paused();
            return id>=0 && id<PanelArt.Count;
        }
        int Hit(Point p) {
            for(int i=0;i<PanelArt.Count;i++) if((i==PanelArt.Laser || ItemEnabled(i)) && PanelArt.Area(i).Contains((int)(p.X/zoom),(int)(p.Y/zoom))) return i;
            return -1;
        }
        void Hot(int value) {
            if(hover==value) return;
            hover=value; Cursor=ItemEnabled(hover)?Cursors.Hand:Cursors.Default;
            string tip="";
            if(hover==PanelArt.Close) tip="收起到系统托盘  Esc";
            else if(hover==PanelArt.Actions) tip="挑一个动作立即试播";
            else if(hover==PanelArt.Scene) tip="左键看下一个动作，右键打开动作菜单";
            else if(hover>=PanelArt.Mode) tip=PanelArt.ModeHint(hover-PanelArt.Mode,hover==PanelArt.Mode+prefs.Mode);
            else if(hover==PanelArt.Laser) tip=prefs.Mode==0?"在红点光标与系统指针之间切换":"当前使用系统指针，切回跟随光标后可设置红点";
            else if(hover>=PanelArt.Toy && hover<PanelArt.Laser) tip=ToyArt.Name(hover-PanelArt.Toy);
            hints.SetToolTip(this,tip); Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Hot(Hit(e.Location)); }
        protected override void OnMouseLeave(EventArgs e) { Hot(-1); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e); if(e.Button!=MouseButtons.Left) return;
            key=-1; pressed=Hit(e.Location);
            if(pressed<0 && e.Y<65*zoom) {
                ReleaseCapture(); SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero);
            }
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e); int hit=Hit(e.Location);
            if(e.Button==MouseButtons.Right && hit==PanelArt.Scene && !paused()) {
                hints.Hide(this); actions.Show(this,e.Location);
            }
            if(e.Button==MouseButtons.Left && hit>=0 && hit==pressed) SelectItem(hit);
            pressed=-1;
        }
        protected override bool ProcessCmdKey(ref Message m,Keys keys) {
            if(key==PanelArt.Scene && (keys==Keys.Apps || keys==(Keys.Shift|Keys.F10)) && !paused()) {
                actions.Show(this,new Point((int)(230*zoom),(int)(130*zoom))); return true;
            }
            if(keys==Keys.Escape) { Hide(); return true; }
            if((keys&Keys.KeyCode)==Keys.Tab) {
                int dir=(keys&Keys.Shift)!=0?-1:1;
                int index=key<0?(dir>0?-1:0):Array.IndexOf(TabItems,key);
                do {
                    index=(index+dir+TabItems.Length)%TabItems.Length;
                    key=TabItems[index];
                } while(!ItemEnabled(key));
                hints.Hide(this);
                Invalidate(); return true;
            }
            if(key>=0 && (keys==Keys.Enter || keys==Keys.Space)) { SelectItem(key); return true; }
            return base.ProcessCmdKey(ref m,keys);
        }
        void SelectItem(int id) {
            if(!ItemEnabled(id)) return;
            if(id==PanelArt.Close) { Hide(); return; }
            if(id==PanelArt.Actions) {
                if(!paused()) actions.Show(this,new Point((int)(271*zoom),(int)(53*zoom)));
                return;
            }
            if(id==PanelArt.Scene || id>=PanelArt.Toy && id<PanelArt.Laser) {
                Play(id==PanelArt.Scene?(preview+1)%Pose.Titles.Length:0);
            }
            if(id>=PanelArt.Mode) { hints.Hide(this); Hot(-1); }
            if(id!=PanelArt.Scene) command(id);
            if(!IsDisposed) Invalidate();
        }
    }
}
