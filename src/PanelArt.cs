using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace DScursor
{
    internal sealed class PanelArt : Ink
    {
        public const int Width=480,Height=694;
        public const int Scene=0,Close=1,Pause=2,Coat=3,Size=6,Toy=9,Laser=15,Economy=16,Exit=17,Actions=18,Mode=19,Count=22;
        static readonly string[] Modes={"跟随光标","定点停留","自由活动"};
        readonly Color dark=C(0x18375B),muted=C(0x526C81),accent=C(0x056792),line=C(0xD6E4EA),
            active=C(0x109CC6),ice=C(0xE1F7FC),paper=C(0xFFFCF6),teal=C(0x08776E);
        readonly Preferences prefs;
        readonly bool paused;
        readonly int hover,focus;
        public PanelArt(Graphics graphics,Preferences settings,bool stopped,int hot,int activeKey) : base(graphics)
        { prefs=settings; paused=stopped; hover=hot; focus=activeKey; }
        public static Rectangle Area(int id) {
            if(id==Actions) return new Rectangle(269,15,144,34);
            if(id==Scene) return new Rectangle(24,65,432,176);
            if(id==Close) return new Rectangle(423,15,34,34);
            if(id>=Mode && id<Count) return new Rectangle(24+147*(id-Mode),285,138,43);
            if(id>=Coat && id<Size) return new Rectangle(24+80*(id-Coat),373,74,43);
            if(id>=Size && id<Toy) return new Rectangle(288+56*(id-Size),373,54,43);
            if(id>=Toy && id<Laser) return new Rectangle(24+73*(id-Toy),462,67,66);
            if(id==Laser) return new Rectangle(24,550,204,50);
            if(id==Economy) return new Rectangle(252,550,204,50);
            if(id==Pause) return new Rectangle(24,625,322,47);
            if(id==Exit) return new Rectangle(355,625,101,47);
            return Rectangle.Empty;
        }
        void Text(string text,float x,float y,float height,Color color,bool bold=false,int align=0) {
            using(var f=new Font("Microsoft YaHei UI",height,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(color)) using(var format=new StringFormat(StringFormat.GenericTypographic)) {
                format.LineAlignment=StringAlignment.Center;
                format.Alignment=align==0?StringAlignment.Near:align==1?StringAlignment.Center:StringAlignment.Far;
                format.FormatFlags|=StringFormatFlags.NoWrap;
                g.DrawString(text,f,b,new PointF(x,y),format);
            }
        }
        void Whale(float x,float y) {
            var state=g.Save(); g.TranslateTransform(x,y);
            Grad(M(-14,1).C(-13,-9,-1,-10,4,-3).C(9,1,10,-1,11,-3)
                .C(8,-3,7,-6,7,-8).C(9,-8,12,-8,13,-6).C(14,-8,17,-9,19,-9)
                .C(19,-5,17,-3,14,-2).C(13,10,-12,15,-14,1).Z(),C(0x58D2F5),C(0x167EBB),C(0x15537F),1.3f);
            Fill(M(-13,3).C(-6,3,-4,8,6,6).C(-2,11,-10,10,-13,3).Z(),C(0xEAFCFF));
            Oval(-8,-1,1.6f,1.85f,C(0x123257)); Oval(-8.4f,-1.5f,.55f,.55f,Color.White);
            Oval(-6,1.8f,2.4f,1.1f,C(0xFFADA0));
            Line(M(-5,-10).C(-5,-13,-8,-14,-9,-14),C(0x21AAC9),2.3f);
            Line(M(-3,-10).C(-3,-13,-1,-15,1,-15),C(0x21AAC9),2.3f);
            Oval(5,-13,1.3f,1.3f,C(0x46C2E1));
            g.Restore(state);
        }
        void Tile(int id,bool selected) {
            Rectangle r=Area(id);
            bool hot=id==hover;
            Fill(Box(r.X,r.Y+1.5f,r.Width,r.Height,12),A(18,0x2F5D79));
            Grad(Box(r.X,r.Y,r.Width,r.Height,12),selected?C(0xF1FEFE):Color.White,
                selected?C(0xD6F3FD):hot?C(0xEBF9FD):C(0xFCFEFF),
                selected?active:hot?C(0x73C7E1):line,selected?1.7f:1.1f);
            if(selected && id>=Toy && id<Laser) {
                int x=r.Right-10,y=r.Y+10;
                Oval(x,y,6,6,active);
                Line(M(x-2.7f,y).L(x-.6f,y+2).L(x+3,y-2.1f),Color.White,1.55f);
            }
        }
        void Header(string title,float x,float y) {
            Text(title,x,y,15,dark,true);
            float dx=x+title.Length*15+8;
            Line(M(dx,y+2).C(dx+3,y+2,dx+3,y-1.5f,dx+6,y-1.5f)
                .C(dx+9,y-1.5f,dx+9,y+2,dx+12,y+2).C(dx+15,y+2,dx+15,y-1.5f,dx+18,y-1.5f),C(0x54C2D8),1.85f);
        }
        public static string ModeHint(int mode,bool selected) {
            if(mode==1) return selected?"再点「定点停留」重选位置，左键确认，Esc 取消":"左键选择停留位置，Esc 取消";
            return mode==2?"让大肥鱼自己在桌面上散步":"右键比心，Shift + 右键鼓脸";
        }
        void ModeRow() {
            Header("活动模式",24,263);
            int target=focus>=Mode?focus-Mode:hover>=Mode?hover-Mode:prefs.Mode;
            Text(ModeHint(target,target==prefs.Mode),456,264,12,muted,false,2);
            for(int k=0;k<Modes.Length;k++) {
                int id=Mode+k;
                bool chosen=prefs.Mode==k;
                Tile(id,chosen);
                Rectangle r=Area(id);
                float x=r.X+35,y=r.Y+21.5f;
                Color ink=chosen?accent:muted;
                if(k==0) {
                    Fill(M(x-6,y-9).L(x+9,y).L(x+2,y+1).L(x-2,y+8).Z(),chosen?C(0x99E4F6):ice,ink,1.7f);
                } else if(k==1) {
                    Line(M(x,y+9).C(x-2,y+7,x-7,y+2,x-7,y-2).C(x-7,y-11,x+7,y-11,x+7,y-2)
                        .C(x+7,y+2,x+2,y+7,x,y+9).Z(),ink,1.75f);
                    Oval(x,y-2,2.4f,2.4f,ink);
                } else {
                    Fill(M(x,y-1).C(x-4,y-1,x-9,y+8,x-4,y+8).C(x-1,y+8,x-1,y+6,x+3,y+8)
                        .C(x+10,y+9,x+4,y-1,x,y-1).Z(),ink);
                    for(int i=-1;i<=1;i+=2) {
                        Oval(x+i*7,y-1.6f,1.95f,2.6f,ink);
                        Oval(x+i*2.6f,y-5.6f,2.05f,2.9f,ink);
                    }
                }
                Text(Modes[k],x+17,y,14,chosen?accent:dark,chosen);
            }
        }
        void Switch(int id,string title,string detail,bool on,bool enabled=true) {
            Rectangle r=Area(id); float x=r.X+2,y=r.Y+24;
            Text(title,x,y-9,14.2f,!enabled?muted:hover==id?accent:dark,true);
            Text(detail,x,y+12,11.75f,muted);
            Color off=enabled?C(0xACBECE):C(0xD9E2E8);
            Grad(Box(r.Right-41,y-11,41,23,11.5f),on?C(0x26BFD2):off,on?C(0x1596C8):off);
            Oval(r.Right-(on?11.6f:29.4f),y+.5f,8.2f,8.2f,Color.White);
        }
        public static void SceneArt(Graphics g,Preferences prefs,Pose fish,float bounce,float angle,Bitmap landscape=null) {
            var s=g.Save(); g.TranslateTransform(24,65);
            using(var frame=Box(0,0,432,176,19)) g.SetClip(frame.Path,CombineMode.Intersect);
            new Seaside(g).Draw(fish.Time,landscape);
            float size=.75f+.32f*prefs.Scale;
            new WhalePet(g,prefs.Coat).Draw(fish,196+fish.PreviewOffset,149,size);
            float x=311+6*Sin(angle*Math.PI/180);
            using(var b=new SolidBrush(A(48,0x994F2C))) g.FillEllipse(b,x-18,145,36,6);
            ToyArt.Draw(g,prefs.Toy,x,130-bounce,42,angle);
            g.Restore(s);
        }
        public void Draw(Pose pose,float bounce,float angle,string action=null,Bitmap landscape=null) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            using(var b=new SolidBrush(paper)) g.FillRectangle(b,0,0,Width,Height);
            Whale(38,35); Text("DScursor",65,31,21,dark,true);
            Color status=paused?muted:teal;
            Oval(198,32,6.5f,6.5f,paused?C(0xE8EEF4):C(0xD6F1E8)); Oval(198,32,3.4f,3.4f,paused?muted:C(0x1EA28A));
            Text(paused?"已暂停":"陪伴中",210,31.5f,12,status,true);
            if(!paused) {
                bool hot=hover==Actions || hover==Scene;
                Fill(Box(269,15,144,34,11),hot?C(0xC9F1F8):ice,hot?C(0x6DBCD6):C(0xB2E5F0),1);
                Fill(M(282,26).L(291,32).L(282,38).Z(),accent);
                Text(action??("动作预览 · "+Pose.Titles.Length),343,32,12.6f,accent,true,1);
                Line(M(394,30).L(398,34).L(402,30),accent,1.65f);
            }
            if(hover==Close) Fill(Box(423,15,34,34,10),ice);
            Line(M(434,26).L(446,38),muted,1.9f); Line(M(434,38).L(446,26),muted,1.9f);
            SceneArt(g,prefs,pose,bounce,angle,landscape);
            ModeRow();
            Header("配色",24,351); Header("大小",288,351);
            for(int k=0;k<3;k++) {
                bool chosen=prefs.Coat==k;
                Tile(Coat+k,chosen);
                int x=Area(Coat+k).X;
                new WhalePet(g,k).IconFace(x+20,397,.34f);
                Text(WhalePet.Coats[k],x+39,394,13,chosen?accent:dark,chosen);
                chosen=prefs.Size==k;
                Tile(Size+k,chosen); Text(Preferences.Sizes[k],Area(Size+k).X+27,394,14,chosen?accent:dark,chosen,1);
            }
            Header("拖动道具",24,440);
            Text("按住左键拖动，松手抛出",456,441,12,muted,false,2);
            for(int k=0;k<ToyArt.Count;k++) {
                bool chosen=prefs.Toy==k;
                Tile(Toy+k,chosen); float x=Area(Toy+k).X+33.5f;
                ToyArt.Draw(g,k,x,485,k==1 || k==3?40:32,hover==Toy+k?12:0);
                Text(ToyArt.Name(k),x,514,11.8f,chosen?accent:dark,chosen,1);
            }
            Line(M(24,543).L(456,543),line,1);
            bool follow=prefs.Mode==0;
            Switch(Laser,"红点光标",!follow?"当前使用系统指针":prefs.Laser?"红点中心就是点击位置":"保留系统指针",follow && prefs.Laser,follow);
            Line(M(240,559).L(240,590),line,1);
            Switch(Economy,"省电模式",prefs.Economy?"目标 60 帧 / 秒":"帧率无上限",prefs.Economy);
            Line(M(24,608).L(456,608),line,1);
            Rectangle button=Area(Pause);
            var state=g.Save(); g.TranslateTransform(button.X,button.Y);
            Grad(Box(0,0,button.Width,button.Height,14),hover==Pause?C(0x237AAA):C(0x235B89),hover==Pause?C(0x0B588A):dark);
            Fill(M(0,20).C(25,3,51,57,99,47).L(14,47).C(6,47,0,41,0,33).Z(),A(48,0x70DCEC));
            Fill(M(243,47).C(285,43,295,2,322,14).L(322,33).C(322,41,316,47,308,47).Z(),A(52,0x75DCF4));
            Line(M(283,41).C(294,34,304,18,316,23),A(100,0xA8EEFF),1.6f);
            Oval(27,13,2.8f,2.8f,Color.Transparent,A(168,0xA8EEFF),1.3f);
            Oval(36,16,1.45f,1.45f,A(138,0xFFFFFF));
            if(paused) Fill(M(113,16).L(125,23).L(113,31).Z(),paper);
            else { Fill(Box(112,16,4,15,2),paper); Fill(Box(120,16,4,15,2),paper); }
            Text(paused?"继续陪伴":"暂停陪伴",177,23,15,paper,true,1);
            g.Restore(state);
            Tile(Exit,false); Text("退出程序",405.5f,button.Y+23,14,muted,true,1);
            if(focus>=0) {
                Rectangle r=Area(focus); r.Inflate(3,3);
                Line(Box(r.X,r.Y,r.Width,r.Height,14),teal,1.6f);
            }
        }
    }
}
