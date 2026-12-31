using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor {
    // Exercise the portrait with all walking offsets frozen. A smooth series
    // of broken faces can pass a frame-to-frame difference test.
    internal sealed partial class WhalePet {
        internal void TestPortrait(float yaw) {
            BeginModel();
            Head(0,0,1,0,0,0,0,0,0,0,false,pivotView:yaw);
            ReleaseHeadCover();
        }
    }
    internal static class TurnPortraitTest {
        const int W=360,H=368,X=180,Y=183;
        static int failures;
        static void Expect(bool ok,string what) {
            if(!ok) {Console.Error.WriteLine("FAIL: "+what);failures++;}
        }
        static Bitmap Frame(float q) {
            var b=new Bitmap(W,H);
            using(var g=Graphics.FromImage(b)) {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TranslateTransform(X,Y);g.ScaleTransform(4,4);
                new WhalePet(g).TestPortrait(q);
            }
            return b;
        }
        static bool Skin(Color c) { return c.A>200 && c.R>228 && c.G>174 && c.B>155 && c.R-c.B>12; }
        static float Mean(Bitmap one,Bitmap two,Rectangle box) {
            long d=0;
            for(int y=box.Top;y<box.Bottom;y++) for(int x=box.Left;x<box.Right;x++) {
                var a=one.GetPixel(x,y);var b=two.GetPixel(x,y);
                d+=Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B)+Math.Abs(a.A-b.A);
            }
            return d/(4f*box.Width*box.Height);
        }
        public static int Main() {
            foreach(float q in new[]{.0001f,1.9999f}) {
                using(var left=Frame(-q)) using(var right=Frame(q)) {
                    float delta=Mean(left,right,new Rectangle(40,18,280,231));
                    Console.WriteLine("Portrait seam at {0:F4}: {1:F3}",q,delta);
                    Expect(delta<1,"the face or hair changes abruptly at the axis");
                }
            }
            for(int side=-1;side<=1;side+=2) {
                int holes=0,worst=0,after=0,missing=0;
                for(int n=0;n<=72;n++) using(var b=Frame(side*n/36f)) {
                    for(int y=123;y<=190;y+=2) for(int x=120;x<=240;x+=2)
                        if(b.GetPixel(x,y).A<245) holes++;
                    int skin=0,first=W,last=0;
                    for(int x=50;x<W-50;x++) if(Skin(b.GetPixel(x,Y+46))) {
                        first=Math.Min(first,x);last=Math.Max(last,x);skin++;
                    }
                    if(n<=36) {
                        if(skin<20) missing++;
                        if(skin>0) worst=Math.Max(worst,last-first+1-skin);
                    }
                    if(n>=51) after=Math.Max(after,skin);
                }
                Console.WriteLine("Yaw {0}: scalp holes {1}, cheek gaps {2}, rear skin {3}, missing faces {4}",side,holes,worst,after,missing);
                Expect(holes==0,"a transparent hole travels through the scalp");
                Expect(worst<12,"the cheek is split while passing the three-quarter view");
                Expect(after<4,"a floating face remains in the rear view");
                Expect(missing==0,"the visible face vanishes before profile");
            }
            if(failures==0) Console.WriteLine("PASS: frontal identity, opaque crown, connected cheeks and rear occlusion.");
            return failures==0?0:1;
        }
    }
}
