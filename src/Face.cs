using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor
{
    // Drawn from the supplied reaction images. Each contour is local to the
    // face so the eyes, bangs, ribbon and ear fins can move independently.
    internal sealed partial class WhalePet : Ink
    {
        public static readonly string[] Coats={"经典","樱花","薄荷"};
        readonly Color outline=C(0x141A38), deep=C(0x202950), skin=C(0xFFF0E7), blush=C(0xF6BDB3),
            gold=C(0xF4C585), flour=C(0xFFFCFF), lace=C(0xC6C6DE), shadow=C(0x252E59),
            hair,light,tip,dress,ribbon,ion;
        public WhalePet(Graphics graphics,int outfit) : base(graphics) {
            hair=C(outfit==1?0x60508F:outfit==2?0x325A80:0x455C9E);
            light=C(outfit==1?0x9371B1:outfit==2?0x4785AA:0x5774B9);
            tip=C(outfit==1?0xFFADD2:outfit==2?0x54D5CF:0x6CA9EF);
            dress=C(outfit==1?0x57395F:outfit==2?0x23485A:0x2B3259);
            ribbon=C(outfit==1?0xFF89B3:outfit==2?0x4CE2BD:0x59B9F6);
            ion=C(outfit==1?0xFFCEDA:outfit==2?0xBAFDE8:0x9FDFFF);
        }
        void Tie(float x,float y,float size,float lean,Color color,Color shade,bool tails) {
            var before=g.Save(); g.TranslateTransform(x,y); g.RotateTransform(lean); g.ScaleTransform(size,size);
            for(int i=-1;i<=1;i+=2) {
                var s=g.Save(); g.ScaleTransform(i,1);
                if(tails) Fill(M(.3f,0).L(5,7).L(2.5f,6).L(1,7).L(-.3f,2).Z(),shade,outline,1.1f);
                Grad(M(0,0).C(2,-2,5,-4.8f,6,-3.6f).C(7,-2,7,3,6,4).C(5,5,2,2,0,1).Z(),color,shade,outline,1.1f);
                Line(M(1,0).L(3.5f,-.4f),A(138,0x20305A),.86f);
                g.Restore(s);
            }
            Fill(M(0,-2.1f).L(1.75f,0).L(0,2.25f).L(-1.75f,0).Z(),gold,outline,.8f);
            Oval(-.25f,-.45f,.51f,.59f,flour); g.Restore(before);
        }
        void Ear(float flap,float far) {
            var state=g.Save(); g.TranslateTransform(26,3.6f); g.RotateTransform(flap);
            g.ScaleTransform(1-.15f*far,1-.07f*far);
            Grad(M(-2,-9).C(7,-7,11,5,22,8).C(24,9,19,12,15,11.5f)
                .C(13,13.8f,9,13.5f,8,12.8f).C(5,15,1,14.4f,-3,11).Z(),hair,shadow,outline,1.65f);
            Grad(M(1,1).C(7,5,15,8.6f,21.6f,8.7f).C(19.8f,10.5f,16.9f,10.8f,15,10.2f)
                .C(13.4f,12.6f,9.5f,12.8f,8,11.4f).C(6,14,2,13.1f,-1,11).Z(),C(0x8189BD),C(0xF4F4FF));
            Line(M(9,2).C(12,5,16,6,18,6.7f),A(96,0xA4DFFF),.84f);
            g.Restore(state);
        }
        void Headband(float turn) {
            for(int i=-5;i<=5;i++) {
                var s=g.Save();g.RotateTransform(i*14+turn*1.5f);
                g.TranslateTransform(0,-35.4f);g.RotateTransform(i%2*3);
                Grad(M(-4.3f,5).L(-5.9f,-1.7f).C(-7,-6,6.7f,-7.8f,5.9f,-2.7f)
                    .L(4.2f,5).Z(),flour,lace,outline,1.15f);
                Fill(M(-2.8f,4).L(-3.7f,-1.9f).L(-.6f,3.5f).Z(),A(120,0x9A99B5));
                Line(M(.8f,-4.1f).L(2.8f,-3.8f),flour,1.15f);g.Restore(s);
            }
            Grad(M(-35,-1).C(-35,-48,35,-48,35,-1).L(31,-2).C(31,-41,-31,-41,-31,-2).Z(),flour,lace,outline,1.3f);
        }
        void WhaleClip(float wind,float turn) {
            var s=g.Save();g.TranslateTransform(31.7f,-2);g.RotateTransform(-13+wind*12);
            float size=1-.08f*turn;
            g.ScaleTransform(size,size);
            // A tiny enamel whale nested in a blue bow.
            Tie(0,0,1.18f,0,ribbon,light,true);
            Grad(M(-3,-.4f).C(-2.2f,-3.8f,1.2f,-3.2f,1.9f,-.2f)
                .C(2.4f,-.5f,2.6f,-2,2.6f,-2.4f).C(3.6f,-2.4f,3.9f,-2,4,-1.9f)
                .L(5,-2.6f).C(5,0,3.3f,.3f,3,.3f).C(1.4f,3.6f,-3.7f,3.2f,-3,-.4f).Z(),flour,ion,outline,.84f);
            Oval(-1.35f,-.24f,.58f,.68f,deep);
            Oval(-1.2f,-4.4f,.92f,1.04f,gold,outline,.45f);
            g.Restore(s);
        }
        void Eye(float side,float turn,float blink,float pout,float look,float up,bool dizzy,float sad,float sparkle) {
            var state=g.Save();g.TranslateTransform(11.6f-side*turn*.6f,9.4f);
            g.ScaleTransform(1-.11f*side*turn,1);
            Color lash=C(0x271B32);
            float brow=pout*4-sad*2.2f-.28f;
            Line(M(-5.5f,-9+brow).C(-2,-10+brow,2,-10.5f,5,-9-brow*.5f),shadow,1.28f);
            if(dizzy) {
                Line(M(-.4f,.6f).C(-2,-1,1,-2.3f,2,.2f).C(3.5f,4,-3,5,-4,.8f)
                    .C(-6,-6,5,-7,6,.2f),deep,1.65f);
                g.Restore(state);return;
            }
            // Both eyelids follow the same curve on contact. The pupil stays round
            // behind the closing lids, and the lash keeps its weight throughout.
            float close=Clamp(blink,0,1), smile=Smooth((blink-1)/.30f), open=1-close;
            float inner=Mix(-4.4f+3.4f*pout-1.6f*sad,1.4f,close);
            float outer=Mix(-5.3f+sad*2,.4f,close);
            float curve=Mix(5.8f,-4.8f,smile);
            float lid1=Mix(-8.1f+pout*3-sad,curve,close);
            float lid2=Mix(-8.6f+sad,curve,close);
            float baseY=Mix(10,curve,close);
            if(open>.015f) {
                var clip=g.Save();
                using(var visible=M(-7.9f,inner).C(-5,lid1,4,lid2,7.9f,outer)
                    .C(4+4.8f*open,baseY,-5-3.6f*open,baseY,-7.9f,inner).Z()) {
                    using(var b=new SolidBrush(flour)) g.FillPath(b,visible.Path);
                    g.SetClip(visible.Path,CombineMode.Intersect);
                }
                g.TranslateTransform(side*look-.35f,up*.9f);
                Grad(M(-6.35f,0).C(-6.35f,-10.7f,6.35f,-10.7f,6.35f,0)
                    .C(6.35f,9.25f,-6.35f,9.25f,-6.35f,0).Z(),C(0x0E1947),C(0x58A6FB),shadow,.84f);
                Fill(M(-5.9f,1).C(-3,4,3,4,5.9f,1).C(4.2f,8.25f,-4.2f,8.25f,-5.9f,1).Z(),ion);
                Oval(0,-1.1f,3.45f,4.65f,C(0x19234C));
                Oval(-side*2.05f,-3,2.05f,1.99f,Color.White);
                Oval(side*3.28f,1.95f,1.15f,1.18f,flour);
                Oval(side*1.08f,-4.35f,.72f,.72f,flour);
                if(sparkle>.03f) {
                    float r=4.9f*sparkle;
                    Fill(M(0,-r).C(.24f*r,-.24f*r,.24f*r,-.24f*r,r,0)
                        .C(.24f*r,.24f*r,.24f*r,.24f*r,0,r).C(-.24f*r,.24f*r,-.24f*r,.24f*r,-r,0)
                        .C(-.24f*r,-.24f*r,-.24f*r,-.24f*r,0,-r).Z(),C(0xFFF384),flour,1.2f*sparkle);
                }
                g.Restore(clip);
            }
            Line(M(-7.9f,inner).C(-5,lid1,4,lid2,7.9f,outer),lash,2.25f);
            Fill(M(3.3f,outer-1.1f).L(7.8f,outer-3.5f).L(7.2f,outer-1.7f).L(10,outer-1.9f)
                .L(8.1f,outer+.2f).L(7.2f,outer+.35f+3.7f*open).L(6.1f,outer-.15f).Z(),lash);
            g.Restore(state);
        }
        void Fringe(float sway,float down,float turn,float wind) {
            float fringe=Clamp(1.25f*sway+2.8f*wind,-4.5f,4.5f);
            var state=g.Save(); g.TranslateTransform(0,down);
            Grad(M(-29,-4).C(-29,-42,25,-42,29,-6).L(22,4).C(13,-2,12,-9,10,-15)
                .C(9,-7,7,2,fringe,6).L(-12,-11).L(-20,5).Z(),hair,light);
            for(int i=-1;i<=1;i+=2) {
                var s=g.Save();g.ScaleTransform(i,1);
                float w=i*(wind*3.2f+sway*1.2f), edge=i*turn*2.5f;
                float end=17+edge+w;
                Grad(M(-.2f,-30).C(14,-36,30,-25,32,-7).C(34,3,33+w,14,27+w,18)
                    .L(28+w,14.5f).C(27+w,19,22+w,21.3f,end,21).L(end+3.2f,18.2f)
                    .C(end+2,18.8f,end+1,18.7f,end-.45f,18.7f)
                    .C(24+edge+w,13,23+edge,6,21+edge,-4).L(21+edge,2)
                    .C(15,-3,13,-11,11,-18).C(9,-24,5,-28,-.2f,-30).Z(),hair,light,shadow,1.1f);
                Fill(M(32,-1).C(30,11,27+w,16,end+2,20).C(25+w,18,30+w,15,32,-1).Z(),A(110,0xB4DDFF));
                Fill(M(22+edge,-8).C(26+edge,2,24+edge+w,16,end,18).C(24+edge+w,9,22+edge,2,22+edge,-8).Z(),A(115,0x222B56));
                Fill(M(28,-14).C(21,-23,15,-29,5,-29).C(14,-33,25,-23,28,-14).Z(),A(140,0x222B56));
                var shine=g.Save();g.TranslateTransform(19,-16);g.RotateTransform(-28);
                Oval(0,0,1.36f,2.65f,A(92,0xB1DCFF));Oval(3,1,.73f,1.38f,A(112,0xB1DCFF));
                g.Restore(shine);g.Restore(s);
            }
            // The tuft is anchored at the crown. Only the tips follow inertia.
            float k=fringe;
            Grad(M(-11,-23).C(-16,-15,-12,3,-8+k,6).C(-10+k,1,-10,-6,-9,-9)
                .C(-8,2,-4+k,8,2.7f+k,9).L(.3f+k,5).C(5+k,10,5+k,7,6+k,8)
                .C(3+k,5,8,-5,7,-14).C(8,-6,13,0,18+turn,2.5f).C(14,-6,16,-18,9,-24)
                .C(4,-31,-6,-31,-11,-23).Z(),hair,light);
            Fill(M(-9,-15).C(-9,-2,-7+k,6,2.7f+k,9).C(-4+k,9,-9,2,-9,-15).Z(),shadow);
            Fill(M(7,-15).C(8,-4,5+k,2,5+k,6).C(3+k,2,7,-4,7,-15).Z(),shadow);
            Fill(M(-10,-18).C(-8,-23,-6,-19,-4,-18).C(-3,-16,-1,-20,-1,-17)
                .C(0,-13,-4,-13,-5,-14).C(-6,-12,-10,-14,-10,-18).Z(),A(102,0xB5E9FF));
            Oval(1.6f,-16,1,2.4f,A(105,0xB9E7FF));Oval(4.4f,-16,.72f,1.38f,A(104,0xB9E7FF));
            g.Restore(state);
        }
        void Head(float x,float y,float scale,float tilt,float turn,float up,float blink,float pout,float bite,float sway,bool dizzy,
                  float sad=0,float sparkle=0,float tear=0,float gaze=0,float hairWind=0,float earSpring=0,float wink=0) {
            var origin=g.Save(); g.TranslateTransform(x,y);g.RotateTransform(tilt);g.ScaleTransform(scale,scale);
            float wind=Clamp(hairWind,-1,1),spring=Clamp(earSpring,-1,1);
            for(int side=-1;side<=1;side+=2) {
                var s=g.Save();g.ScaleTransform(side,1);
                Ear(sway*3.5f+up*3+sad*31-sparkle*14+side*turn*3-spring*14,side*turn);
                g.Restore(s);
            }
            Oval(0,-2,33.5f,30.9f,deep,outline,1.55f);
            Headband(turn);
            Grad(M(-32,6).C(-36,-44,36,-44,32,6).C(32,35,-32,35,-32,6).Z(),hair,shadow,outline,1.55f);
            var face=g.Save();g.TranslateTransform(turn*4.4f,up*1.8f);
            float look=Clamp(turn*1.9f+gaze,-2.55f,2.55f);
            float cheek=pout*2.95f+bite*1.55f;
            Grad(M(-25,-9).C(-26,-2,-26-cheek,10,-22-cheek,18).C(-16,30,16,30,22+cheek,18)
                .C(26+cheek,10,26,-2,25,-9).C(20,-28,-20,-28,-25,-9).Z(),blush,skin,outline,1.25f);
            Oval(0,8,23+cheek,17.5f,skin);
            for(int i=-1;i<=1;i+=2) {
                var s=g.Save();g.ScaleTransform(i,1);
                float blushX=14.5f-.6f*i*turn;
                for(int j=0;j<4;j++) Oval(blushX,17,7.4f-j,4.5f-j*.71f,A(48+(int)(pout*13),0xFF808B));
                for(int j=-1;j<=1;j++) Line(M(blushX+j*1.8f,16.8f).L(blushX-.85f+j*1.8f,18.35f),C(0xED8586),.76f);
                Oval(blushX+3,17,.95f,.58f,A(218,0xFFF9EC));
                float lid=Mix(blink,i>0?1.3f:0,wink);
                Eye(i,turn,lid,pout,look,up,dizzy,sad,Math.Max(sparkle,i<0?wink*.54f:0));
                if(sad>.01f) {
                    float u=(tear+(i+1)*.24f)%1,cy=16+u*u*13;
                    float r=sad*(1-Smooth((u-.76f)*4.2f));
                    Oval(14,15.4f,4*sad,1.22f*sad,ion);
                    if(r>.05f) {
                        Oval(15,cy,2.7f*r,3.25f*r,C(0x86DDFE),shadow,.72f*r);
                        Oval(14.25f,cy-.96f,1*r,1*r,flour);
                    }
                }
                g.Restore(s);
            }
            var mouth=g.Save();g.TranslateTransform(turn*1.35f,19.65f);
            var lip=C(0x80354E);
            if(sad>.3f) Line(M(-2.7f,1).C(-1.9f,-1.4f,1.8f,-1.4f,2.7f,1),lip,1.25f);
            else if(pout>.35f) {
                Line(M(-2.6f,.85f).C(-2.2f,-1.2f,-.1f,-1.36f,1.45f,.28f),lip,1.18f);
                Line(M(2,1.2f).C(.8f,.2f,.9f,-1.62f,1.95f,-2.34f),lip,1.12f);
            } else if(bite>.05f) {
                float open=Smooth(bite);
                Oval(0,.45f,2.6f+open,open*3.2f,C(0xB7475E),lip,1.15f);
                Oval(0,.45f+1.35f*open,1.85f,open*1.15f,C(0xFFADAE));
            } else {
                Line(M(-3,-.5f).C(-2.6f,1.05f,-1.15f,1.6f,0,.13f).C(1.15f,1.6f,2.6f,1.05f,3,-.5f),lip,1.17f);
            }
            g.Restore(mouth);g.Restore(face);
            g.TranslateTransform(turn*1.8f,0);
            Fringe(sway,up*1.7f,turn,wind);
            WhaleClip(wind,turn);
            Tie(-31,-1,.73f,12+wind*8,ribbon,hair,false);
            var tuft=g.Save();g.TranslateTransform(0,-30);g.RotateTransform(wind*21-sway*7-spring*5);
            Grad(M(-.6f,-.4f).C(-2,-17,-19,-16,-20,-4).C(-14,-15,-3,-10,-.6f,-.4f).Z(),light,shadow,outline,1.13f);
            Line(M(-14,-10).L(-11.2f,-11),A(158,0xC8EDFF),1.08f);
            g.Restore(tuft);g.Restore(origin);
        }
        public void IconFace(float x,float y,float scale) { Head(x,y,scale,-4,0,0,0,0,0,0,false); }
    }
}
