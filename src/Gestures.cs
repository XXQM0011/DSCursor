using System;
using System.Drawing;

namespace DScursor
{
    internal sealed partial class WhalePet
    {
        void FingerHeart(float amount,float phase,float x,float y) {
            float k=Smooth(amount),beat=Sin(phase*4*Math.PI);
            float px=Mix(20,x+20,k),py=Mix(-20,y+24+1.7f*beat,k);
            Sleeve(-14,-30,-20+11*k,-20-6*k,-5);
            Sleeve(14,-30,px,py,7);
            // A thumb and index finger cross as the little heart lifts off.
            if(k<.02f) return;
            var wrist=g.Save();g.TranslateTransform(px,py);g.RotateTransform(9*k);g.ScaleTransform(k,k);
            Line(M(-2,0).L(2,-6),outline,5.2f);Line(M(-2,0).L(2,-6),skin,2.65f);
            Line(M(2,-.4f).L(-2.7f,-4.8f),outline,5.35f);Line(M(2,-.4f).L(-2.7f,-4.8f),skin,2.85f);
            Oval(-.4f,1.3f,2.8f,1.9f,skin);g.Restore(wrist);
            float lift=Smooth((phase-.11f)/.78f),pop=Smooth((phase-.095f)/.15f);
            float size=k*pop*(.88f+.12f*beat);
            if(size<.025f) return;
            var heart=g.Save();g.TranslateTransform(x+31+17*lift+beat*1.2f,y+9-42*lift);
            g.RotateTransform(12+5*beat);g.ScaleTransform(size,size);
            Grad(M(0,9).C(-4,5,-14,-2,-9,-7).C(-6,-10,-2,-9,0,-5)
                .C(3,-10,8,-10,10,-6).C(14,-1,4,6,0,9).Z(),C(0xFFB6C9),C(0xFF437C),flour,2.5f);
            Line(M(-7,-4).C(-7,-6,-5,-6,-4,-6),flour,1.75f);
            for(int i=0;i<2;i++) {
                var ray=g.Save();g.TranslateTransform(i==0?11:15,i==0?-13:3);
                float h=i==0?4:2.6f;
                Fill(M(0,-h).L(1,-1).L(h,0).L(1,1).L(0,h).L(-1,1).L(-h,0).L(-1,-1).Z(),C(0xFFD456),flour,.93f);
                g.Restore(ray);
            }
            g.Restore(heart);
        }
        void Curious(float x,float y,float k,float t) {
            for(int i=0;i<3;i++) {
                float pulse=Sin(t*7-i*2.1f);
                float r=k*(1+.19f*pulse)*(i==0?8:i==1?4:6);
                if(r<.2f) continue;
                float px=x+(i==0?35:i==1?17:-34), py=y-(i==0?31:i==1?44:28)-pulse*2;
                var s=g.Save();g.TranslateTransform(Clamp(px,-65,65),Math.Max(-108,py));
                g.RotateTransform(10*pulse);g.ScaleTransform(r,r);
                Shape star=M(0,-1.1f).C(.14f,-.32f,.22f,-.18f,.92f,0)
                    .C(.22f,.18f,.14f,.32f,0,1.1f).C(-.14f,.32f,-.22f,.18f,-.92f,0)
                    .C(-.22f,-.18f,-.14f,-.32f,0,-1.1f).Z();
                using(star) using(var halo=RoundPen(flour,.52f)) {
                    g.DrawPath(halo,star.Path);
                    using(var fill=new SolidBrush(C(0xFFEB62))) g.FillPath(fill,star.Path);
                    using(var edge=RoundPen(C(0xDF8627),.2f)) g.DrawPath(edge,star.Path);
                }
                g.Restore(s);
            }
        }

        void Pencil(float k,float t) {
            float u=(t*1.25f)%1, pen=Smooth(u/.76f)-Smooth((u-.80f)/.20f);
            float stroke=Sin(10*Math.PI*pen), lift=Sin(Math.PI*Smooth((u-.74f)/.26f));
            // Draw the page and pencil around the same origin so the graphite stays on the line.
            float y=-14-2*k+Sin(t*3)*.65f, size=.67f+.33f*k;
            var book=g.Save();g.TranslateTransform(5,y);g.ScaleTransform(size,size);
            Fill(Box(-21,-13,42,28,3),ribbon,outline,1.75f);
            Grad(Box(-20,-14,39,26,2),flour,C(0xFFF5DF),outline,1.4f);
            for(int i=-2;i<=2;i++) Line(M(i*7,-16).L(i*7,-11),deep,2.2f);
            for(int i=-1;i<=1;i++) Line(M(-15,1+i*6).L(15,1+i*6),C(0xA5BFE3),1.2f);
            Line(M(-11,-9).L(-11,10),C(0xF1A4AD),.95f);
            Line(M(-7,-6).L(-1,-6),hair,1.9f);
            Line(M(3,-6).L(9,-6),hair,1.9f);
            int count=(int)(50*(u<.80f?pen:1-Smooth((u-.8f)/.2f)));
            if(count>0) {
                Shape marks=M(-7,0);
                for(int i=1;i<=count;i++) marks.L(-7+.33f*i,1.3f*Sin(i*Math.PI/5));
                Line(marks,deep,1.5f);
            }
            float px=-7+16.5f*pen, py=1.3f*stroke-5*lift, angle=52+5*stroke+6*lift;
            g.TranslateTransform(px,py);g.RotateTransform(angle);
            Grad(Box(-4,-42,8,36,1.3f),C(0xFFAB2A),C(0xFFDF50),outline,1.8f);
            Fill(M(-4,-7).L(0,1).L(4,-7).Z(),C(0xFFDAA3),outline,1.55f);
            Fill(M(-1.7f,-3).L(0,1).L(1.7f,-3).Z(),outline);
            Fill(Box(-4,-44,8,7,2),C(0xFF788A),outline,1.5f);
            Fill(Box(-4.5f,-38,9,4,.7f),C(0xBCD8F1),outline,1.35f);
            Line(M(-1.6f,-31).L(-1.6f,-10),C(0xFFF8A1),1.5f);
            g.Restore(book);
            Sleeve(-14,-30,5-20*size,y+3,-9);
            float a=angle*(float)Math.PI/180;
            Sleeve(14,-30,5+size*(px+19*Sin(a)),y+size*(py-19*Cos(a))+2,10);
        }

        // The pole pivots about the palm. A wave travels from the pole to the loose edge.
        void WaveFlag(float k,float t,bool white) {
            float beat=Sin(t*(white?6:9)), ripple=Sin(t*8-1.6f);
            float x=26+k*(4+beat*2), y=-20-k*((white?18:12)+3*Cos(t*8));
            float len=29+13*k, tilt=11+7*beat, edge=2.6f*ripple;
            var pole=g.Save();g.TranslateTransform(x,y);g.RotateTransform(tilt);
            Line(M(0,8).L(0,-len-2),outline,4.4f);
            Line(M(0,8).L(0,-len-2),gold,2);
            g.TranslateTransform(0,-len);
            Oval(0,-3,2.4f,2.4f,C(0xFFDB63),outline,1.2f);
            Grad(M(0,0).C(10,-6*beat,18,5*beat,29,edge).L(29,edge+20)
                .C(18,20+5*beat,10,20-6*beat,0,20).Z(),white?flour:C(0xFF877D),
                white?C(0xD6E9FF):C(0xEE3958),outline,1.8f);
            Fill(M(3,2).C(9,2-4*beat,8,13,11,17-2*beat).L(3,17-2*beat).Z(),
                white?A(96,0xABC2E2):A(88,0x9B1C4F));
            Line(M(18,3+beat).C(22,4+beat,24,4+edge,26,3+edge),A(155,0xFFFFFF),1.5f);
            if(!white) {
                g.TranslateTransform(14,10+.8f*beat); g.RotateTransform(-8+6*ripple);
                Fill(M(0,-8).L(2.5f,-3).L(8,-2).L(4,2).L(5,7).L(0,4.6f).L(-5,7)
                    .L(-4,2).L(-8,-2).L(-2.5f,-3).Z(),C(0xFFF16C),C(0xB74529),1.15f);
            }
            g.Restore(pole);
            Sleeve(14,-29,x,y,5);
        }

        void Working(float k,float t) {
            WaveFlag(k,t,false);
            float x=-13+2*k, y=-14-3*k+Sin(t*4);
            var mug=g.Save();g.TranslateTransform(x,y);
            for(int i=0;i<2;i++) {
                float drift=Sin(t*5+i*2)*2;
                for(int j=0;j<2;j++) Line(M(i*7-4,-12).C(i*7-8,-16,i*7-1,-17,i*7-4+drift,-21+i*2),
                    j==0?A(155,0x84564F):flour,j==0?2.9f:1.5f);
            }
            Grad(M(-8,-8).L(8,-8).L(6,9).L(-6,9).Z(),flour,C(0xFFD6AC),outline,1.6f);
            Fill(M(-7.4f,-4).L(7.4f,-4).L(6.4f,5).L(-6.4f,5).Z(),C(0xB46A4F),C(0x7B493C),1);
            Fill(M(0,3.6f).C(-7,-1,-2,-5,0,-1.6f).C(2,-5,7,-1,0,3.6f).Z(),flour);
            Fill(Box(-8,-11,16,5,1.7f),C(0x6C4551),outline,1.45f);
            Fill(Box(-9.5f,-9,19,3.3f,1),C(0xA96D51),outline,1.45f);
            g.Restore(mug);
            Sleeve(-14,-29,x-8,y+1,-7);
        }

        void Surrender(float k,float t) {
            Sleeve(-14,-30,-19+12*k,-20-k*(9+1.7f*Sin(t*6)),-7);
            WaveFlag(k,t,true);
        }

        void Oops(float k,float t) {
            float shake=Sin(t*12), x=29+4*k, y=-20-6*k+1.5f*Cos(t*6);
            Sleeve(-14,-30,-18+11*k,-18-10*k,-8);
            var sign=g.Save();g.TranslateTransform(x,y);g.RotateTransform(26+shake*4);
            Line(M(0,7).L(0,-22),outline,5);Line(M(0,7).L(0,-22),gold,2.4f);
            g.TranslateTransform(0,-29);g.RotateTransform(-26);
            Oval(0,0,16,16,C(0xFF6A77),outline,1.8f);
            Oval(0,0,13,13,flour,C(0xCE3D52),1.15f);
            for(int i=-1;i<=1;i+=2) Line(M(i*6,-6).L(-i*6,6),C(0xEC3F53),5);
            g.Restore(sign);
            Sleeve(14,-30,x,y,4);
        }

        void Shrug(float k,float t) {
            for(int i=-1;i<=1;i+=2) {
                float x=18+19*k,y=-20-(13+2.5f*Sin(t*7+i))*k;
                Sleeve(i*14,-30,i*x,y,i*7);
                var hand=g.Save();g.TranslateTransform(x*i,y);g.ScaleTransform(i,1);
                Fill(M(-2,-2).C(-5,-5,-2,-7,.5f,-4).L(5,-5).C(9,-6,10,-3,7,-1)
                    .C(5,1,2,3,-1,2).Z(),skin,outline,1.4f);
                Line(M(4,-2).L(7,-3),blush,1);
                g.Restore(hand);
            }
            if(k<.2f) return;
            var s=g.Save();g.TranslateTransform(45,-85+3*Sin(t*5));g.RotateTransform(10*Sin(t*4));g.ScaleTransform(k,k);
            for(int i=0;i<3;i++) {
                Color c=i==0?flour:i==1?outline:C(0xFFCB57);
                Line(M(-6,-6).C(-6,-15,8,-16,7,-7).C(7,-2,0,-3,0,4),c,9-3*i);
                Oval(0,11,4.6f-i*1.45f,4.6f-i*1.45f,c);
            }
            g.Restore(s);
        }
        void Puffer(float k,float t) {
            var s=g.Save();g.TranslateTransform(0,-45);float air=k*(1+.033f*Sin(t*23));
            g.ScaleTransform(.57f+.5f*air,.78f+.19f*air);
            for(int i=0;i<14;i++) {
                var spike=g.Save();g.RotateTransform(360*i/14f+3*Sin(11*t));
                float n=43+4*air+1.5f*Sin(t*17+i);
                Grad(M(-7,-35).L(0,-n).L(7,-35).Z(),gold,ribbon,outline,1.7f);
                g.Restore(spike);
            }
            Oval(0,0,41,40,hair,outline,2.1f);
            Oval(0,13,32,24,flour,shadow,1.5f);
            for(int i=-1;i<=1;i+=2) {
                var fin=g.Save();g.ScaleTransform(i,1);g.TranslateTransform(34,8);g.RotateTransform(12*Sin(17*t));
                Grad(M(-4,-7).C(5,-8,11,-12,17,-10).C(16,-7,16,-6,14,-3)
                    .L(18,-2).C(14,9,4,10,-4,7).Z(),tip,hair,outline,1.8f);
                Line(M(2,0).L(12,-5),ion,1.3f);Line(M(3,4).L(12,1),ion,1.3f);
                g.Restore(fin);
                Oval(i*34,-10,2,2,ion);Oval(i*36,-5,1.3f,1.3f,flour);
                Sleeve(i*23,7,i*16,14+2*Sin(20*t),i*8);
            }
            Tie(0,14,1.55f,0,ribbon,deep,true);
            g.Restore(s);
        }
        void Shy(float k,float t) {
            for(int i=-1;i<=1;i+=2) {
                float flutter=Sin(t*8+i*.45f);
                float x=i*19+k*(4-i*(4+flutter)), y=-20-k*(21+flutter);
                if(k>.1f) Oval(5+i*15,-43.5f,6,3,A((int)(125*k),0xFF6B86));
                Sleeve(i*14,-30,x,y,i*7);
            }
        }

        void Bubbles(float x,float y,float k,float t) {
            for(int i=0;i<4;i++) {
                float u=(t*.56f+i*.25f)%1;
                float a=k*Smooth(6*u)*Smooth(6*(1-u));
                if(a<.02f) continue;
                float r=(i%2==0?7:4.1f)*(.52f+.48f*a);
                float bx=Math.Min(69,x+34+21*u+5*Sin(t*4+i*2.4f));
                float by=Math.Max(-113,y+6-57*u);
                Oval(bx,by,r,r,A((int)(64*a),0x8CDFFF),A((int)(205*a),0x3774B1),1.6f);
                Oval(bx,by,r-.8f,r-.8f,Color.Transparent,A((int)(218*a),0xBCF4FF),1.2f);
                Oval(bx-r*.33f,by-r*.4f,r*.26f,r*.2f,A((int)(255*a),0xFFFFFF));
                Line(M(bx+.1f*r,by+.63f*r).L(bx+.42f*r,by+.47f*r),A((int)(235*a),0xF9CCFF),1.3f);
            }
        }
    }
}
