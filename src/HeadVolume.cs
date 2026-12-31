using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor
{
    internal sealed partial class WhalePet
    {
        // Angles are measured in quarter turns. Coordinates below use the same
        // frame as the turnaround, with (255,278) as the frontal pivot. Each
        // row gives seven landmarks, 22.5 degrees apart. Cubic tangents are
        // shared by adjacent intervals and stop at local extrema.
        struct Portrait
        {
            public readonly float Q,S,C,Center,Far,Near,Left,Right,FarWidth,NearWidth,Lip;
            public Portrait(float view) {
                this=default(Portrait);
                Q=Math.Min(2,Math.Abs(view));S=Sin(Q*Math.PI*.5);C=Cos(Q*Math.PI*.5);
                Center=S*33;
                Left=At(-112,-139,-149,-139,-119,-125,-139);
                Right=At(112,69,28,1,-21,-110,-139);
                Far=At(-58,-96,-123,-165,-186,-186,-186);
                Near=At(59,13,-28,-53,-67,-140,-174);
                FarWidth=At(1,.86f,.57f,.45f,.4f,0,0);
                NearWidth=At(1,.99f,.91f,.78f,.59f,.45f,.36f);
                Lip=At(0,-44,-80,-94,-99,-124,-138);
            }
            static float Slope(float a,float b) { return a*b<=0?0:2*a*b/(a+b); }
            static float Curve(float a,float b,float c,float d,float t) {
                return Mix(b,c,Smooth(t))+t*(1-t)*((1-t)*Slope(b-a,c-b)-t*Slope(c-b,d-c));
            }
            public float At(float a,float b,float c,float d,float e,float f,float h) {
                float t=Q*4;
                if(t<1) return Curve(2*a-b,a,b,c,t);
                if(t<2) return Curve(a,b,c,d,t-1);
                if(t<3) return Curve(b,c,d,e,t-2);
                if(t<4) return Curve(c,d,e,f,t-3);
                if(t<5) return Curve(d,e,f,h,t-4);
                if(t<6) return Curve(e,f,h,h,t-5);
                return h;
            }
        }
        static readonly Color rim=C(0x17172D),midnight=C(0x303867),cobalt=C(0x46599F),
            cornflower=C(0x596DB2),skyBlue=C(0x70A6F5),glint=A(154,0x9EAEED);

        // Each piece is drawn from the original atlas in its own local plane.
        void Stamp(Part part,float x,float y,float a,float sx,float sy) {
            PartAt(part,x,y,a,sx/Unit,sy/Unit);
        }
        // The crown and the long hair form a continuous surface. A side view
        // exposes the trailing locks. At the back they occlude the shoulders.
        void Mane(Portrait v,float sway,float wind) {
            float c=v.Center,top=-189-7*v.S;
            float fall=100*v.S+wind*34,volume=1-.31f*v.S;
            using(var hairShape=M(c-186,1).C(c-189,-120,c-118,top,c,top)
                .C(c+118,top,c+189,-120,c+186,1)
                .C(c+179,87,fall+volume*192,111,fall+volume*193,170)
                .C(fall+volume*201,246,fall+volume*144,269,fall,271)
                .C(fall-volume*144,269,fall-volume*201,246,fall-volume*193,170)
                .C(fall-volume*192+v.S*95,111,c-179,87,c-186,1).Z()) {
                using(var brush=new LinearGradientBrush(new Point(0,-197),new Point(0,269),cobalt,skyBlue)) {
                    brush.InterpolationColors=new ColorBlend {Positions=new[]{0f,.38f,.55f,.76f,1f},
                        Colors=new[]{Visible(cobalt),Visible(C(0x4D62A7)),Visible(C(0x415291)),Visible(C(0x536BB6)),Visible(skyBlue)}};
                    g.FillPath(brush,hairShape.Path);
                }
                using(var pen=RoundPen(Visible(rim),3.5f)) g.DrawPath(pen,hairShape.Path);
            }
            var root=g.Save();
            g.TranslateTransform(c,0);
            for(int i=-1;i<=1;i+=2) {
                var st=g.Save();g.ScaleTransform(i,1);g.TranslateTransform(113,-104);g.RotateTransform(-33);
                Oval(0,0,10,22,glint);Oval(-14,7,7,13,glint);Oval(-26,12,4,7,glint);
                g.Restore(st);
            }
            // Shear from the nape, never from the top of the head. The narrow
            // root widens below the shoulder into the artist's original waves.
            using(var flow=new Matrix(volume,0,(fall-c)/253,1,0,0))g.MultiplyTransform(flow);
            for(int i=-1;i<=1;i+=2) {
                Stamp(Model.hair,-i*3.55f,0,sway+i*(.5f+1.3f*Sin(Math.Abs(sway)*.32f)),i,1);
            }
            g.Restore(root);
        }
        void RearHair(Portrait v,float sway,float wind,bool foreground) {
            var root=g.Save();
            if(foreground) {
                float edge=272-595*Smooth((v.Q-.65f)/1.08f);
                // Curl away from the neckline, then cover the shoulder as that
                // shoulder rotates out of sight. The far sleeve is behind it.
                using(var mask=M(-300,-260).L(320,-260).L(320,355).L(edge,355)
                    .C(edge-26,288,edge+48,231,edge+8,178)
                    .C(edge-27,130,edge+4,109,edge-4,96)
                    .C(edge-80,86,-188,87,-300,95).Z())
                    g.SetClip(mask.Path,CombineMode.Intersect);
            }
            // The far wing appears only beyond the crown. The near clip is
            // painted with the forelock at its real projected position.
            // Do not stamp an extra outline behind the visible front or
            // back ornaments. It would double the antialiasing on one side.
            float reveal=Smooth((v.Q-.05f)/.25f)*(1-Smooth((v.Q-1.67f)/.22f));
            if(reveal>0) {
                float alpha=opacity;opacity*=reveal;
                Wing(v,-1,0);Band(v,true);opacity=alpha;
            }
            Mane(v,sway,wind);
            g.Restore(root);
        }
        void Cheeks(Portrait v) {
            float l=v.Left,r=v.Right,w=r-l;
            if(w<1 || v.Q>1.30f) return;
            float point=Smooth((v.Q-.48f)/.48f),bottom=105+5*v.S;
            using(var skinPath=M(l,5).C(l,-70,r,-93,r,6)
                .C(r,69,r-.02f*w,bottom,r-.47f*w,bottom)
                .C(l+.08f*w,bottom,l,85,l,64)
                .C(l,58,l+point*9,58,l+point*9,46)
                .C(l+point*9,34,l,24,l,5).Z()) {
                using(var brush=new LinearGradientBrush(new Point(0,-20),new Point(0,110),C(0xFFE1D6),C(0xFFF2EA)))
                    g.FillPath(brush,skinPath.Path);
                using(var pen=RoundPen(rim,3.2f)) g.DrawPath(pen,skinPath.Path);
                var save=g.Save();g.SetClip(skinPath.Path,CombineMode.Intersect);
                for(int i=-1;i<=1;i+=2) {
                    float x=i==1?v.Near:v.Far,s=i==1?v.NearWidth:v.FarWidth;
                    if(s<.02f || (i<0 && v.Q>.68f))continue;
                    Oval(x,30,39*s,52,C(0xFFF1EB));
                    for(int k=0;k<5;k++) Oval(x+14*i*s,74,27*s-2*k*s,15-1.6f*k,A(23,0xF4908A));
                    Line(M(x-26*s,-31).C(x-10*s,-36,x+11*s,-38,x+22*s,-32),midnight,3.7f);
                }
                g.Restore(save);
            }
        }
        // The long temple curls pivot at the cheeks and trail the shorter
        // pieces above them. Their roots are always behind the brow line.
        void Temple(float root,float width,float bend,int side) {
            if(width<.01f)return;
            var s=g.Save();g.TranslateTransform(root,0);g.ScaleTransform(width*side,Math.Min(1,width*1.65f));
            using(var sweep=new Matrix(1,0,bend*.11f,1,0,0))g.MultiplyTransform(sweep);
            Grad(M(5,39).C(22,96,-30,122,-8,151).C(0,163,24,173,39,154)
                .C(5,164,30,129,54,94).C(72,66,53,44,46,26).Z(),midnight,skyBlue,rim,3.1f);
            Line(M(35,87).C(31,118,0,129,5,153),A(145,0x2B3876),2);
            g.Restore(s);
        }
        void Fringe(Portrait v,float spring) {
            float z=1-Smooth((v.Q-1.08f)/.32f);
            if(z<=.002f) return;
            float h=v.At(0,-30,-48,-54,-60,-79,-83),b=v.At(0,-42,-80,-105,-116,-144,-161);
            float l=v.Left,r=v.Right;
            float leftWidth=v.At(1,.86f,.48f,0,0,0,0);
            var shade=g.Save();
            // The visible bangs wind around the side of the head. The last
            // sliver slides behind the far contour as the cheek disappears.
            float away=Smooth((v.Q-1.09f)/.27f);
            if(away>0) {
                float edge=205-392*away;
                using(var visible=M(-234,-225).L(edge,-225).C(edge-48,-86,edge+36,36,edge,201)
                    .L(-234,201).Z())g.SetClip(visible.Path,CombineMode.Intersect);
            }
            float nearWidth=v.At(1,1.06f,1.12f,1.13f,1.10f,.85f,0);
            Temple(l+19*leftWidth,leftWidth,-spring,-1);
            Temple(r-19*nearWidth,nearWidth,spring,1);
            // The far lock slips behind the face before the far eye disappears.
            if(leftWidth>.003f) {
                float edge=l-49*leftWidth;
                float upper=v.Far+21*leftWidth;
                Grad(M(h+4,-173).C(h-84*leftWidth,-184,edge-10*leftWidth,-83,edge,16)
                    .C(edge,67,l-19*leftWidth,98,l+29*leftWidth,106)
                    .C(l+17*leftWidth,99,l+10*leftWidth,90,l+8*leftWidth,78)
                    .C(l+13*leftWidth,83,l+30*leftWidth,84,l+39*leftWidth,79)
                    .C(l+12*leftWidth,74,l+7*leftWidth,51,l+10*leftWidth,24)
                    .C(v.Far-11*leftWidth,9,v.Far+16*leftWidth,-36,upper,-65)
                    .C(upper-1,-117,h+24,-144,h+4,-173).Z(),cobalt,cornflower,rim,3.2f);
                Line(M(h-18*z,-156).C(h-79*leftWidth,-140,edge+12*leftWidth,-93,edge+9*leftWidth,14),A(122,0x1F285C),2.4f*leftWidth);
            }
            float outer=v.At(161,129,100,74,47,-23,-111),point=r-39*nearWidth;
            Grad(M(h-4,-173).C(h+84*nearWidth,-184,outer+10*nearWidth,-83,outer,16)
                .C(outer,67,r+19*nearWidth,98,r-29*nearWidth,106)
                .C(r-17*nearWidth,99,r-10*nearWidth,90,r-8*nearWidth,78)
                .C(r-13*nearWidth,83,point+9,84,point,79)
                .C(r-12*nearWidth,74,r-7*nearWidth,51,r-10*nearWidth,24)
                .C(v.Near+11*nearWidth,9,v.Near-16*nearWidth,-36,v.Near-21*nearWidth,-65)
                .C(v.Near-20*nearWidth,-117,h-24,-144,h-4,-173).Z(),cobalt,cornflower,rim,3.2f);
            Line(M(h+18*z,-156).C(h+79*z,-140,outer-12*z,-93,outer-9*z,14),A(122,0x1F285C),2.4f*z);
            float a=v.At(-59,-84,-108,-127,-137,-139,-140),right=Math.Max(-128,v.Near-20*nearWidth);
            float split=Mix(h+15*z,right+6*z,Smooth((v.Q-.54f)/.49f));
            float end=b+23*z,lower=39+4*v.S;
            // One continuous forelock. The two folds separate in profile,
            // leaving the near iris in its own opening throughout the motion.
            Grad(M(h-11*z,-169).C(h-80*z,-175,a-18*z,-106,a,-45)
                .C(a+1,-8,b-31*z,25,b-15*z,lower-4)
                .C(b-24*z,22,b-27*z,10,b-29*z,0)
                .C(b-15*z,31,b+4*z,lower+3,end,lower)
                .C(end-5*z,lower-4,end-9*z,30,end-12*z,23)
                .C(right,1,right+7*z,-42,right,-68)
                .C(right+7*z,-102,split+42*z,-145,h+15*z,-167)
                .L(h,-163).Z(),C(0x405299),C(0x6B7BC0),rim,2.8f*z);
            // Cover the joining line at the crown, leaving just the parting.
            Grad(M(h-53*z,-137).C(h-15*z,-176,h+13*z,-179,h+56*z,-135)
                .C(h+6*z,-152,h-11*z,-145,h-53*z,-137).Z(),cobalt,C(0x435699));
            float arc=1-.58f*Smooth(v.Q/.78f);
            Line(M(h-4*z,-155).C(h-31*z*arc,-181,h-68*z*arc,-151,h-78*z*arc,-127),A(196,0x1E2553),3*z);
            Line(M(h+6*z,-155).C(h+33*z,-180,h+61*z,-150,h+75*z,-125),A(196,0x1E2553),3*z);
            for(int i=0;i<4;i++) {
                float k=-26+i*15,rx=9-i*1.6f;
                Oval(h+k*z,-85+2*Sin(i),rx*z,rx*2,glint);
            }
            if(nearWidth>.15f) {
                Oval(h+54*nearWidth,-94,6*nearWidth,11,glint);
                Oval(h+65*nearWidth,-91,3.5f*nearWidth,6,glint);
            }
            g.Restore(shade);
        }
    }
}
