using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DScursor
{
    // Only this lightly tinted window takes input. Both small sprites pass clicks to it.
    internal sealed class Placement : Form
    {
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);

        readonly Preferences prefs;
        readonly Layer fish=new Layer(),hint=new Layer();
        readonly Timer frame=new Timer();
        readonly Stopwatch clock=new Stopwatch();
        readonly Pose pose=new Pose { Sit=.82f };
        MouseButtons pressed;
        Size hintSize;
        bool closing;
        public Point? Selected { get; private set; }

        public Placement(Preferences prefs) {
            this.prefs=prefs;
            pose.Item=prefs.Toy;
            Text="DScursor · 选择停留位置"; AccessibleName=HintArt.Caption;
            AutoScaleMode=AutoScaleMode.None; StartPosition=FormStartPosition.Manual;
            FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
            BackColor=Ink.C(0x102B48); Opacity=.14;
            Bounds=SystemInformation.VirtualScreen;
            frame.Interval=prefs.Economy?30:15;
            frame.Tick+=delegate { Preview(); };
        }

        static int Fit(int value,int low,int high) { return Math.Max(low,Math.Min(value,high)); }

        public static Point ClampPoint(Point raw,Rectangle area,float scale) {
            int side=(int)Math.Ceiling(85*scale), top=(int)Math.Ceiling(130*scale), bottom=(int)Math.Ceiling(16*scale);
            int x=area.Width<side*2?area.Width/2:Fit(raw.X-area.Left,side,area.Width-side);
            int y=area.Height<top+bottom?area.Height/2:Fit(raw.Y-area.Top,top,area.Height-bottom);
            return new Point(area.Left+x,area.Top+y);
        }

        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            if(closing || IsDisposed) return;
            // WinForms can limit Bounds to the track size of a single monitor.
            Rectangle r=SystemInformation.VirtualScreen;
            if(!SetWindowPos(Handle,new IntPtr(-1),r.Left,r.Top,r.Width,r.Height,0)) { Close(); return; }
            Activate();
            clock.Start(); Preview(); frame.Start();
        }

        protected override void WndProc(ref Message m) {
            // Keep the shield in physical desktop coordinates. The sprites scale independently.
            if(m.Msg==0x02E0) return; // WM_DPICHANGED
            if(m.Msg==0x007E && clock.IsRunning) { Close(); return; } // WM_DISPLAYCHANGE
            base.WndProc(ref m);
        }

        void Preview() {
            Point raw=Cursor.Position;
            Rectangle area=Screen.FromPoint(raw).WorkingArea;
            float dpi=MouseFeed.ScaleAt(raw), s=prefs.Scale*dpi;
            Point foot=ClampPoint(raw,area,s);
            int radius=(int)Math.Ceiling(90*s)+2, ground=(int)Math.Ceiling(134*s)+2;
            Graphics g=fish.Begin(2*radius,ground+(int)Math.Ceiling(17*s)+2);
            pose.Time=(float)clock.Elapsed.TotalSeconds;
            float pulse=(float)Math.Sin(pose.Time*3);
            float w=(37+pulse*2)*s,h=(9+pulse)*s;
            using(var fill=new SolidBrush(Ink.A(125,0x71E3F6)))
            using(var edge=new Pen(Color.White,1.8f*s)) {
                g.FillEllipse(fill,radius-w,ground-h,2*w,2*h);
                g.DrawEllipse(edge,radius-w,ground-h,2*w,2*h);
            }
            new WhalePet(g,prefs.Coat).Draw(pose,radius,ground,s);
            fish.Present(foot.X-radius,foot.Y-ground,255);

            float zoom=Math.Min(dpi,Math.Max(1,area.Width)/(float)HintArt.Width);
            var size=new Size((int)Math.Ceiling(HintArt.Width*zoom),(int)Math.Ceiling(HintArt.Height*zoom));
            if(hintSize!=size) {
                new HintArt(hint.Begin(size.Width,size.Height)).Draw(zoom);
                hintSize=size;
            }
            int left=Fit(foot.X-size.Width/2,area.Left,area.Right-size.Width);
            int y=foot.Y+(int)Math.Ceiling(18*s+12*dpi);
            if(y+size.Height>area.Bottom) y=foot.Y-(int)Math.Ceiling(116*s+6*dpi)-size.Height;
            hint.Present(left,Fit(y,area.Top,area.Bottom-size.Height),255);
        }

        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(clock.IsRunning) pressed=e.Button;
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);
            // Ignore the release that opened placement. Keep the shield up through the new click.
            if(pressed!=e.Button || closing) return;
            pressed=MouseButtons.None;
            if(e.Button==MouseButtons.Left) {
                Point raw=PointToScreen(e.Location);
                Selected=ClampPoint(raw,Screen.FromPoint(raw).WorkingArea,prefs.Scale*MouseFeed.ScaleAt(raw));
            } else if(e.Button!=MouseButtons.Right) return;
            Close();
        }
        protected override bool ProcessCmdKey(ref Message m,Keys keys) {
            if((keys&Keys.KeyCode)==Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref m,keys);
        }
        protected override void OnDeactivate(EventArgs e) {
            base.OnDeactivate(e);
            if(!closing && clock.IsRunning) Close();
        }
        protected override void OnFormClosing(FormClosingEventArgs e) {
            closing=true; frame.Stop(); clock.Stop();
            fish.Hide(); hint.Hide();
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing) {
            if(disposing) { closing=true; frame.Dispose(); fish.Dispose(); hint.Dispose(); }
            base.Dispose(disposing);
        }

        sealed class HintArt : Ink
        {
            public const int Width=258,Height=44;
            public const string Caption="左键放在这里 · 右键或 Esc 取消";
            public HintArt(Graphics graphics) : base(graphics) { }
            public void Draw(float zoom) {
                g.ScaleTransform(zoom,zoom);
                Fill(Box(3,5,252,37,18),A(64,0x0B2542));
                Grad(Box(3,2,252,37,18),C(0x21496A),C(0x113451),C(0x92E4F4),1.1f);
                Fill(M(23,29).C(21,26,16,22,16,18).C(16,9,30,9,30,18)
                    .C(30,22,25,26,23,29).Z(),C(0x79E9E6));
                Oval(23,18,2.7f,2.7f,C(0x194260));
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                using(var font=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel))
                using(var format=new StringFormat(StringFormat.GenericTypographic)) {
                    format.Alignment=format.LineAlignment=StringAlignment.Center;
                    format.FormatFlags|=StringFormatFlags.NoWrap;
                    g.DrawString(Caption,font,Brushes.White,new PointF(140,20.5f),format);
                }
            }
        }
    }
}
