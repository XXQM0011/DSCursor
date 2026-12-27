using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor
{
    // The sea is a separate illustration. Its clock never resets when the pose changes.
    internal sealed class Seaside : Ink
    {
        const float Period=5.2f;
        float phase;
        public Seaside(Graphics g) : base(g) { }
        public void Draw() { Draw(0); }
        // Cache the landscape at the monitor's actual pixel density. Only the
        // moving strokes, beluga and character are repainted on every frame.
        public static Bitmap Landscape(float scale) {
            var image=new Bitmap((int)Math.Ceiling(432*scale),(int)Math.Ceiling(176*scale),
                System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(var canvas=Graphics.FromImage(image)) {
                canvas.ScaleTransform(image.Width/432f,image.Height/176f);
                canvas.SmoothingMode=SmoothingMode.AntiAlias;
                canvas.PixelOffsetMode=PixelOffsetMode.HighQuality;
                new Seaside(canvas).Background();
            }
            return image;
        }
        void Background() { Sky(); Sea(); Cape(); Beach(); }
        public void Draw(float seconds,Bitmap landscape=null) {
            var state=g.Save();
            try {
                phase=(float)(2*Math.PI*(seconds%Period)/Period);
                g.SetClip(new RectangleF(0,0,432,176),CombineMode.Intersect);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                if(landscape==null) Background();
                else g.DrawImage(landscape,new RectangleF(0,0,432,176),
                    new RectangleF(0,0,landscape.Width,landscape.Height),GraphicsUnit.Pixel);
                Breeze();
                Highlights();
                Beluga();
            } finally { g.Restore(state); }
        }

        void Sky() {
            Grad(Box(-2,-2,436,88,0),C(0x76CFF2),C(0xFFF6D6));
            // Warm glow reaching to the distant headland.
            using(var path=new GraphicsPath()) {
                path.AddEllipse(182,-59,252,201);
                using(var glow=new PathGradientBrush(path)) {
                    glow.CenterColor=C(0xFFE19A);
                    glow.SurroundColors=new[]{A(0,0xFFFDD7)};
                    g.FillPath(glow,path);
                }
            }
            Oval(305,59,33,33,A(59,0xFFF7BF));
            Oval(305,59,26,26,A(145,0xFFF1AC));
            Oval(305,59,22,22,C(0xFFFEE2));
            Cloud(27,39,.99f);
            Grad(M(-1,64).C(24,49,54,53,77,69).C(101,63,116,69,147,78)
                .L(160,78).L(-1,82).Z(),C(0x92C1D3),C(0xBDE5DB));
            Grad(M(316,79).C(341,73,346,66,362,67).C(390,68,411,50,434,51)
                .L(434,82).Z(),C(0x93BACD),C(0xBAE1D9));
            Fill(M(378,79).C(391,73,397,75,405,70).C(411,67,419,64,435,63).L(435,82).Z(),C(0x75BEC4));
        }

        void Breeze() {
            Cloud(103+Sin(phase-.6f)*4,54,.65f);
            Cloud(374+Sin(phase+.3f)*8,37,1.2f);
            Cloud(416+Sin(phase)*3,50,.67f);
            Line(M(288,58).L(343,58),A(163,0xFFFFEE),1.2f);
            Line(M(293,63).L(266,63),A(150,0xFFFFF6),1.65f);
            for(int i=0;i<3;i++) {
                float u=phase+i*1.17f;
                var bird=g.Save(); g.TranslateTransform(92+i*19+5*Sin(phase),25-i*3+2*Sin(u));
                g.RotateTransform(-11+i*4); float scale=1-i*.18f;
                g.ScaleTransform(scale,scale);
                float flap=2*Sin(u*3);
                Line(M(-7,-2+flap).C(-4,-4+flap,-1,-1,0,1).C(1,-1,4,-4+flap,7,-2+flap),C(0x4A81A6),1.85f);
                g.Restore(bird);
            }

            Oval(52,39,8,8,A((int)(32+21*Sin(phase*2)),0xFFF295));
        }

        void Cloud(float x,float y,float scale) {
            var st=g.Save(); g.TranslateTransform(x,y); g.ScaleTransform(scale,scale);
            Grad(M(-55,0).C(-55,-5,-48,-8,-40,-7).C(-39,-15,-32,-20,-23,-17)
                .C(-21,-32,-1,-35,6,-25).C(11,-26,17,-21,18,-16)
                .C(27,-20,35,-14,36,-6).C(45,-8,53,-3,54,0).Z(),C(0xFFFEF8),C(0xFFEBCD));
            Fill(M(-51,0).C(-42,-1,-30,-1,-26,-5).C(-23,-9,-17,-10,-13,-8)
                .C(-5,-3,3,-6,4,-14).C(9,-10,11,-9,16,-9)
                .C(20,-9,24,-6,23,-4).L(47,0).Z(),A(145,0xFFFDF1));
            Line(M(-59,3).L(-4,3),A(189,0xFFFFF3),1.75f);
            Line(M(7,3).L(23,3),A(161,0xFFFFF3),1.3f);
            g.Restore(st);
        }

        void Sea() {
            Grad(Box(-2,78,436,62,0),C(0x59BBD8),C(0x91F2DC));
            Line(M(70,78).L(434,78),A(164,0xFFFFFF),1.6f);
            Fill(M(-2,100).C(42,90,66,107,111,101).C(153,95,171,101,217,103)
                .C(273,112,308,101,343,104).C(377,107,402,96,434,97)
                .L(434,134).L(-2,134).Z(),A(88,0x60F5D9));
        }

        void Highlights() {
            // Small ripples break up the reflection. Their centers drift continuously.
            for(int i=0;i<15;i++) {
                float ripple=Sin(phase*3+i*1.2f);
                float x=305+Sin(i*6.9)*(7+i*.7f)+ripple*2, y=80+i*2.7f+ripple*.45f;
                Oval(x,y,9+i*.55f+ripple*2,.62f+i*.022f,A(i%3==0?181:91,0xFFF6BE));
            }
            for(int i=0;i<26;i++) {
                float x=(11+i*113)%434+3*Sin(i+phase), y=82+(i*19)%41+Sin(i+2*phase);
                if((x<102 && y<91) || y>116) continue;
                float w=5+(i*73)%15;
                Line(M(x,y).C(x+w*.3f,y-1,x+w*.6f,y+1,x+w,y),
                    i%4==0?A(74,0x198AC2):A(136,0xF2FEFF),i%3==0?1.8f:1.1f);
            }
            Sparkle(33,111,3.3f); Sparkle(58,98,2.3f); Sparkle(90,105,5.5f);
            Sparkle(97,98,2.5f); Sparkle(300,89,3.6f); Sparkle(324,97,4.1f);
            Sparkle(419,94,3.6f); Sparkle(351,114,2.2f);
        }


        void Sparkle(float x,float y,float r) {
            float pulse=Sin(phase*3+x*.1f);
            r*=.77f+.23f*pulse;
            var state=g.Save(); g.TranslateTransform(x,y+pulse*.7f); g.ScaleTransform(r,r);
            Fill(M(0,-1.35f).C(.16f,-.36f,.27f,-.19f,1,0).C(.27f,.19f,.16f,.36f,0,1.35f)
                .C(-.16f,.36f,-.27f,.19f,-1,0).C(-.27f,-.19f,-.16f,-.36f,0,-1.35f).Z(),Color.White);
            g.Restore(state);
        }

        void Cape() {
            Fill(M(-2,63).L(30,69).L(60,71).L(77,80).L(97,84).L(104,88).L(-2,88).Z(),C(0x5E94BA));
            Fill(M(18,80).L(33,72).L(54,75).L(66,88).L(24,88).Z(),C(0x80B3C6));
            Fill(M(69,82).L(90,83).L(97,88).L(75,88).Z(),C(0x99C5CE));
            Fill(M(42,75).L(47,44).L(57,44).L(62,75).Z(),C(0xFFFBED));
            Fill(M(44,63).L(45.5f,53).L(58.6f,53).L(60.1f,63).Z(),C(0xFF7163));
            Fill(M(42,75).L(47,44).L(51,44).L(49,75).Z(),A(62,0x376591));
            Fill(Box(48,36,8,8,1),C(0xFFF5B3),C(0x385C84),1.7f);
            Fill(Box(45,42,14,3,1),C(0x385C84));
            Fill(M(45,36).L(52,30).L(59,36).Z(),C(0xFF7163),C(0xAC5463),1);
            Line(M(52,28).L(52,30),C(0x385C84),1.6f);
            Fill(Box(51,47,2.6f,4.2f,1.3f),C(0x385C84));
            Fill(Box(50,66,5,8,2.5f),C(0x385C84));
            Fill(M(-1,62).C(18,63,23,69,35,68).C(57,73,68,69,79,80)
                .C(57,75,30,83,11,78).L(-1,77).Z(),C(0x9CDB98));
            Fill(M(-1,62).C(3,49,16,52,19,61).C(26,56,33,61,34,67)
                .C(40,64,43,71,43,73).C(22,69,16,83,-1,82).Z(),C(0x44AD97));
            Line(M(-2,88).L(99,88),C(0xD3FAF9),1.8f);
            Line(M(83,91).L(108,91),A(208,0xDEFAFF),1.7f);
        }

        void Beluga() {
            var layer=g.Save();
            float bob=Sin(phase*2), lift=Sin(phase*2-.45f);
            g.TranslateTransform(372+Sin(phase)*4,104);
            Oval(4,1,34,3,A(88,0x178EB3));
            var body=g.Save();g.TranslateTransform(0,2.3f*bob);g.RotateTransform(lift*5);
            var tail=g.Save();g.TranslateTransform(17,-6);g.RotateTransform(-12*Sin(phase*2+1));
            Grad(M(-6,-1).C(3,-3,6,-6,6,-9).C(1,-9,-1,-12,-1,-17)
                .C(4,-17,8,-15,9,-12).C(11,-16,14,-18,19,-18)
                .C(19,-13,16,-10,12,-9).C(11,1,8,5,-6,6).Z(),C(0xFFFFF5),C(0xACD7EE),C(0x4D8AB0),1.25f);
            g.Restore(tail);
            Grad(M(-25,-5).C(-25,-21,-6,-25,4,-16).C(10,-10,12,-7,19,-9)
                .C(21,-8,22,-5,20,-2).C(15,5,-5,7,-18,3).C(-23,2,-25,-1,-25,-5).Z(),
                C(0xFFFFF9),C(0xDFF3FA),C(0x4D8AB0),1.35f);
            Fill(M(-23,-3).C(-9,-1,4,-2,13,-7).L(19,-6).L(15,1).C(10,6,-20,7,-23,-3).Z(),C(0xBDE4F2));
            Line(M(17,-7.8f).L(19.2f,-8.4f),C(0xEFFAFF),2.2f);
            Oval(-14,-6,4,1.8f,C(0xFFB7A9));
            float blink=Smooth((Cos(phase-2.1f)-.985f)/.014f);
            Oval(-13,-9,1.7f,2-1.5f*blink,C(0x20446C));
            Line(M(-24,-5).C(-22,-4,-20,-4,-19,-5),C(0x32658A),1.45f);
            Grad(M(0,-5).C(4,-8,15,-5,11,-2).C(7,1,2,1,0,-5).Z(),C(0xF7FFFF),C(0xBDE0F6),C(0x78ADCA),1.1f);
            for(int i=-1;i<=1;i+=2) {
                float h=3+lift*2;
                Line(M(-9,-23).C(-9,-23-h,-9+i*3,-24-h,-9+i*5,-24-h),C(0xFFFFFF),1.7f);
                Oval(-9+i*(7+lift),-26-h+i*2,1.65f,1.65f,C(0xFFFFFF));
            }
            g.Restore(body);
            Fill(M(-35,1).C(-23,3,-17,-3,-8,0).C(4,5,10,-3,20,0)
                .C(26,2,30,1,36,1).L(32,6).L(-27,6).Z(),C(0x77E7D9));
            Line(M(-35,1).C(-23,3,-17,-3,-8,0).C(4,5,10,-3,20,0).C(26,2,30,1,36,1),C(0xF1FFFF),1.85f);
            Line(M(-18,5).L(2,5),A(186,0xF1FFFF),1.45f);
            g.Restore(layer);
        }

        void Beach() {
            Fill(M(-2,114).C(29,124,62,106,110,117).C(159,127,250,109,306,117)
                .C(358,125,409,110,434,117).L(434,150).L(-2,150).Z(),A(142,0xE2FFF6));
            Grad(M(-2,121).C(40,128,55,114,96,121).C(159,132,214,119,293,122)
                .C(363,125,384,116,434,121).L(434,183).L(-2,183).Z(),C(0xFFE4B1),C(0xFFF5D7));
            Line(M(-2,121).C(40,128,55,114,96,121).C(159,132,214,119,293,122)
                .C(363,125,384,116,434,121),C(0xFFFFF2),3.4f);
            for(int i=0;i<29;i++) {
                float x=(11+i*67)%439, y=130+(i*13)%53;
                if(x>100 && x<350) continue;
                Oval(x,y,1+i%3,.78f,A(90,0xCF8B61));
                Oval(x+4,y-2,1.6f,1,C(0xFFFCE0));
            }
            var star=g.Save();g.TranslateTransform(52,148);g.RotateTransform(-13);
            Oval(0,8,14,3,A(68,0xC18254));
            Grad(M(0,-12).C(2,-12,3,-5,5,-4).C(8,-3,14,-4,13,-1).L(7,3)
                .C(7,5,10,12,7,11).L(0,7).C(-2,7,-9,13,-9,10).L(-6,3)
                .C(-7,2,-14,0,-13,-3).L(-4,-4).C(-2,-5,-2,-12,0,-12).Z(),C(0xFFB467),C(0xFC8061),C(0xD6784F),1.25f);
            for(int s=-1;s<=1;s+=2) { Oval(s*3,.3f,1,1.25f,C(0x9D5244)); Oval(s*5.8f,2,1.45f,.8f,C(0xFFE2A9)); }
            Line(M(-1,2).C(-.5f,3,.5f,3,1,2),C(0xA85941),.9f);
            g.Restore(star);
            var shell=g.Save();g.TranslateTransform(388,153);g.RotateTransform(14);
            Oval(0,3,12,2.8f,A(75,0xCC9864));
            Grad(M(-3,4).C(-8,0,-13,-3,-10,-7).C(-10,-10,-7,-11,-5,-10)
                .C(-3,-14,2,-14,4,-11).C(7,-12,10,-10,10,-7).C(14,-3,9,0,3,4).Z(),
                C(0xFFF4ED),C(0xFFAE98),C(0xE78A76),1.15f);
            for(int i=-1;i<=1;i+=2) Line(M(i*5,-9).L(i*1.4f,2),C(0xF59B84),1.2f);
            Oval(0,3,3.7f,2.7f,C(0xFFF8D2),C(0xE98261),1);
            g.Restore(shell);
        }
    }
}
