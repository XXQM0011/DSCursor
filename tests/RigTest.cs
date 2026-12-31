using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace DScursor {
    internal sealed partial class WhalePet {
        internal void CheckOcclusion(bool arm) {
            BeginModel();
            Head(0,-64,1.1f,12,0,0,0,0,0,0,false);
            if(arm) Sleeve(-11,-43,0,-62,28,-82,1);
            ReleaseHeadCover();
        }
        internal void CheckSeat(float sit) {
            BeginModel(); Shoes(new Pose { Sit=sit },0,0,0,0);
        }
    }
    internal static class RigTest {
        static int failures;
        static void Check(bool ok,string message) {
            if(!ok) { Console.Error.WriteLine("FAIL: "+message);failures++; }
        }
        static Bitmap Render(bool arm) {
            var b=new Bitmap(300,360);
            using(var g=Graphics.FromImage(b)) {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.Clear(Color.White);g.TranslateTransform(150,330);g.ScaleTransform(3,3);
                new WhalePet(g).CheckOcclusion(arm);
            }
            return b;
        }
        public static int Main() {
            using(var head=Render(false)) using(var arms=Render(true)) {
                int changes=0;
                for(int y=132;y<171;y++) for(int x=132;x<168;x++)
                    if(head.GetPixel(x,y)!=arms.GetPixel(x,y)) changes++;
                Check(changes==0,"sleeve paints across the face under a tilted head ("+changes+" pixels)");
            }
            using(var b=new Bitmap(240,120)) using(var g=Graphics.FromImage(b)) {
                g.Clear(Color.Transparent);g.TranslateTransform(120,90);g.ScaleTransform(3,3);
                new WhalePet(g).CheckSeat(1);
                int left=b.Width,right=0;
                for(int y=0;y<b.Height;y++) for(int x=0;x<b.Width;x++)
                    if(b.GetPixel(x,y).A>128) { left=Math.Min(left,x);right=Math.Max(right,x); }
                Check(right>left,"seated feet disappeared");
                Check(right-left<75,"seated knees and feet spread wider than the closed skirt ("+(right-left)+" pixels)");
                b.Save("build/seated-feet.png");
            }
            if(failures==0) Console.WriteLine("PASS: sleeves stay behind the face and seated feet remain together.");
            return failures==0?0:1;
        }
    }
}
