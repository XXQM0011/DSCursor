using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor
{
    // All items are centered in a 100-unit coordinate system before the caller's turn.
    internal sealed class ToyArt : Ink
    {
        public const int Count = 6;
        static readonly string[] Names = { "白米饭", "空铁盆", "鲑鱼饭团", "鲸鱼抱枕", "算力币", "手电筒" };
        static readonly Color Navy = C(0x182348), White = Color.White, Snow = C(0xfffef7);
        static readonly Color Blue = C(0x43648f), RiceShade = C(0xcedbed);
        const float Rim = 3.6f;

        ToyArt(Graphics canvas) : base(canvas) { }
        public static string Name(int index) { return Names[index >= 0 && index < Count ? index : 0]; }

        public static void Draw(Graphics g, int index, float x, float y, float size, float degrees)
        {
            if (size <= 0) return;
            var previous = g.Save();
            try {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(x,y); g.RotateTransform(degrees); g.ScaleTransform(size/100,size/100);
                var art = new ToyArt(g);
                switch (index) {
                    case 1: g.TranslateTransform(0,-12); g.ScaleTransform(1,1.28f); art.SteelBowl(0); break;
                    case 2: art.Onigiri(); break;
                    case 3: art.WhalePlush(); break;
                    case 4: art.WhaleCoin(); break;
                    case 5: art.Flashlight(); break;
                    default: g.TranslateTransform(0,7); art.Steam(-10,-27,1); art.Steam(9,-26,.78f); art.SteelBowl(1); break;
                }
            } finally { g.Restore(previous); }
        }

        // For the eating animation, (x,y) stays at the center of the rim as the rice is eaten.
        public static void Bowl(Graphics g, float x, float y, float width, float fullness)
        {
            if (width <= 0) return;
            var previous = g.Save();
            try {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(x,y); g.ScaleTransform(width/100,width/100);
                new ToyArt(g).SteelBowl(Clamp(fullness,0,1));
            } finally { g.Restore(previous); }
        }

        void Steam(float x,float y,float size)
        {
            var s = g.Save(); g.TranslateTransform(x,y); g.ScaleTransform(size,size);
            for (int i=0;i<2;i++)
                Line(M(0,0).C(8,-8,-9,-10,-2,-18),i==0?A(200,0x5477a3):White,i==0?6:2.4f);
            g.Restore(s);
        }

        void Metal(Shape body)
        {
            using (body) using (var brush = new LinearGradientBrush(new Point(-50,0),new Point(50,0),White,Blue)) {
                brush.InterpolationColors = new ColorBlend {
                    Positions = new[] {0f,.13f,.23f,.32f,.45f,.58f,.74f,.89f,1f},
                    Colors = new[] { C(0x99b2d2), C(0xedf6ff), White, C(0xf6e9da), C(0xabb7c9),
                        C(0x929eb5), C(0x526988), C(0xb7cfec), C(0x516488) }
                };
                g.FillPath(brush,body.Path);
                using (var outline = RoundPen(Navy,Rim)) g.DrawPath(outline,body.Path);
            }
        }

        void SteelBowl(float full)
        {
            Metal(M(-46,0).C(-40,25,-29,32,0,32).C(29,32,40,25,46,0).Z());
            Fill(M(-32,18).C(-17,29,14,28,30,20).C(19,32,-16,36,-32,18).Z(), A(92,0x374266));
            Line(M(-31,9).C(-28,15,-25,20,-21,21),White,4.2f);
            Line(M(23,24).C(27,22,31,17,32,15),A(190,0xd6eaff),2.1f);
            Oval(0,0,48,12.2f,C(0xe8f6ff),Navy,Rim);
            Grad(M(-44,0).C(-44,-12,44,-12,44,0).C(44,13,-44,13,-44,0).Z(), C(0x475978), C(0xc0d1e5),Blue,1.6f);
            Oval(0,3,29,5.1f,C(0x93afce));
            Line(M(-35,0).C(-31,-4,-19,-5,-12,-5),A(195,0xedf5ff),2.2f);
            if (full>0) {
                var state = g.Save();
                float stretch=.21f+.79f*full;
                g.TranslateTransform(0,6*(1-full)); g.ScaleTransform(.55f+.45f*full,stretch);
                Grad(M(-42,1).C(-43,-5,-38,-9,-34,-8).C(-34,-13,-30,-15,-25,-14)
                    .C(-24,-19,-18,-21,-14,-19).C(-11,-22,-6,-22,-4,-21)
                    .C(0,-25,7,-23,10,-21).C(15,-22,21,-19,22,-16)
                    .C(28,-17,32,-15,33,-11).C(40,-11,41,-6,40,-5)
                    .C(43,-4,44,1,41,3).C(26,12,-30,11,-42,1).Z(), White,C(0xfff4dd),Navy,2.5f);
                Fill(M(-41,0).C(-30,3,-28,-4,-21,0).C(-19,-3,-13,-3,-11,0)
                    .C(-2,3,2,-5,8,-2).C(11,-7,16,-7,20,-6).C(23,-12,30,-9,33,-10)
                    .C(39,-10,37,-4,40,-4).C(43,-2,43,2,39,3).C(24,11,-31,11,-41,0).Z(),A(168,0xc8d6ed));
                Grain(-24,-9,-29); Grain(-12,-5,25); Grain(-4,-16,16);
                Grain(6,-8,-27); Grain(15,-13,25); Grain(29,-4,32); Grain(15,1,15);
                g.Restore(state);
            }
            Line(M(-45,2).C(-34,13,34,13,45,2),Blue,2.2f);
            Line(M(-38,7).C(-20,13,14,13,28,9),White,1.8f);
        }

        void Grain(float x,float y,float angle)
        {
            var state=g.Save(); g.TranslateTransform(x,y); g.RotateTransform(angle);
            Oval(0,.5f,3.5f,2.2f,C(0xd9cfc6)); Oval(0,-.55f,3.5f,1.8f,Snow);
            g.Restore(state);
        }

        void Roe(float x,float y,float r)
        {
            Oval(x,y,r,r,C(0xf05a30),C(0xac3825),1.5f);
            Oval(x-.12f*r,y-.28f*r,.83f*r,.62f*r,C(0xff963b));
            Oval(x-.34f*r,y-.4f*r,.3f*r,.2f*r,C(0xffeb9d));
        }

        void Onigiri()
        {
            Grad(M(-46,15).C(-43,5,-26,-29,-15,-38).C(-6,-47,8,-48,17,-38)
                .C(28,-27,45,5,47,17).C(51,36,38,42,25,43).C(8,45,-18,45,-32,42)
                .C(-49,38,-50,27,-46,15).Z(),Snow,C(0xffefd1),Navy,4);
            Fill(M(-45,21).C(-44,38,-13,35,-4,33).C(27,31,33,19,34,-5)
                .C(52,20,54,37,27,41).C(12,43,-18,44,-31,40).C(-43,37,-47,30,-45,21).Z(),RiceShade);
            Grain(-25,-10,-49); Grain(25,-2,32); Grain(-34,9,-63); Grain(21,13,-44);
            Grain(-31,25,12); Grain(33,24,-44); Grain(-10,-4,31);
            Fill(M(-16,42).L(-17,9).C(-15,5,12,5,16,7).L(17,42).C(9,44,-9,44,-16,42).Z(),C(0x203948),Navy,2.8f);
            Fill(M(-15,11).L(14,9).L(14,16).L(-15,28).Z(),C(0x31545b));
            Line(M(-10,18).L(-10,30),C(0x568985),2.8f); Line(M(-4,12).L(-4,17),C(0x699895),2.2f);
            Roe(-9,-30,6); Roe(2,-34,7); Roe(12,-27,6.5f); Roe(-13,-21,6);
            Roe(5,-21,7); Roe(-5,-24,7.6f); Roe(-3,-14,4.7f);
        }

        static Shape Whale()
        {
            return M(-26,3).C(-21,-15,-10,-31,12,-31).C(34,-31,48,-16,48,3)
                .C(48,23,34,31,11,31).C(-9,31,-28,24,-36,0)
                .C(-43,-1,-49,-7,-48,-14).C(-47,-19,-40,-19,-35,-15)
                .C(-35,-23,-28,-28,-23,-26).C(-18,-24,-19,-9,-29,-4)
                .C(-29,-1,-28,2,-26,3).Z();
        }

        void WhalePlush()
        {
            Grad(Whale(),C(0x80ceff),C(0x4365c9),Navy,4);
            Fill(M(-32,3).C(-14,27,21,25,46,7).C(44,21,35,29,11,29)
                .C(-9,29,-24,21,-32,3).Z(),C(0x364f9e));
            Grad(M(-10,23).C(3,11,34,17,46,6).C(45,22,32,29,11,29)
                .C(2,29,-5,26,-10,23).Z(),Snow,C(0xc9eafa));
            Line(M(31,10).C(35,16,43,12,46,8),Navy,2.7f);
            Oval(22,-1,5,5.5f,Navy); Oval(20.7f,-2.8f,1.7f,1.7f,White);
            Oval(20,8,6.6f,3.2f,C(0xff9caf));
            Line(M(-8,-15).C(-3,-21,5,-24,10,-24),C(0xb4e8ff),4.6f);
            Oval(17,-24,2.3f,1.8f,C(0xc8eeff));
            // A separate flipper with pale blanket stitches along its curved seam.
            Grad(M(-9,5).C(-19,12,-16,23,-8,22).C(-1,21,4,16,5,11)
                .C(6,4,-2,1,-9,5).Z(),C(0x79c7fc),C(0x4266ca),C(0x253c86),2.7f);
            Line(M(-10,12).L(-10,15),Snow,1.8f); Line(M(-6,18).L(-4,16.5f),Snow,1.8f);
            Line(M(-1,13).L(0,11),Snow,1.8f);
        }

        void WhaleCoin()
        {
            Color bronze=C(0x9e491b), butter=C(0xfff7aa), gold=C(0xffca34);
            Oval(0,3,45,44,C(0xe48923),Navy,4);
            for (int i=-3;i<=3;i++) {
                float x=9*i, y=(float)Math.Sqrt(44*44-x*x);
                Line(M(x,y-4).L(x,y+1),bronze,2.6f);
            }
            Oval(0,-5,45,42,gold,Navy,3.8f);
            Line(M(-40,-6).C(-39,-26,-22,-42,0,-42),butter,4.9f);
            Line(M(13,30).C(26,26,36,16,39,5),butter,3.6f);
            Oval(0,-5,35,32,C(0xffde51),bronze,3);
            Line(M(-31,-5).C(-30,14,-11,28,9,22),butter,3.6f);
            Line(M(-15,-29).C(3,-40,26,-25,30,-10),C(0xf79724),4);
            var stamp = g.Save();
            g.TranslateTransform(-1,-5); g.ScaleTransform(.55f,.56f);
            Grad(Whale(),C(0xffc834),C(0xe37717),bronze,5.3f);
            Fill(M(-12,19).C(3,9,29,19,44,4).C(42,28,9,35,-12,19).Z(),butter);
            Line(M(-6,-14).C(0,-21,11,-24,21,-21),butter,5);
            Oval(23,-2,5,5,bronze);
            g.Restore(stamp);
            Fill(M(29,-47).C(30,-36,32,-33,42,-32).C(32,-31,30,-27,29,-18)
                .C(28,-27,25,-31,16,-32).C(25,-33,28,-36,29,-47).Z(),White,C(0xf29a1c),1.6f);
        }

        void Flashlight()
        {
            g.TranslateTransform(-5.8f,4.9f); g.RotateTransform(45); g.ScaleTransform(1.035f,1.035f);
            Fill(M(-19,-24).L(-28,-43).L(-12,-39).L(-6,-57).L(5,-44).L(21,-53).L(18,-27).Z(),C(0xffdc55),C(0xd88a28),2.3f);
            Grad(Box(-13,-12,26,59,7),C(0x446198),C(0x2b3c73),Navy,3.6f);
            Fill(Box(-9,5,6,33,2.5f),C(0x6690c7));
            Fill(Box(-14,35,28,10,3),C(0x344c7b),Navy,3.3f);
            Fill(Box(-11,28,22,3,1),C(0xffcb56));
            Fill(Box(-4,7,9,14,4),C(0xff9164),Navy,2.3f);
            Grad(M(-23,-23).L(-21,-9).L(-13,1).C(-4,5,6,5,13,1).L(21,-9).L(23,-23).Z(),C(0x6795d3),C(0x243b66),Navy,3.6f);
            Fill(M(-18,-18).L(-15,-6).L(-9,0).L(-12,-16).Z(),C(0xbfe0fc));
            Oval(0,-24,23,10.5f,C(0xffd34d),Navy,3.5f); Oval(0,-25,17,6.8f,C(0xfffed8));
            Oval(-3,-26,10,4.5f,White);
        }
    }
}
