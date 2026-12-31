using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace DScursor {
    internal static class SprayTest {
        public static int Main() {
            using(var frame=new Bitmap(220,180)) using(var g=Graphics.FromImage(frame)) {
                g.Clear(Color.White);g.SmoothingMode=SmoothingMode.AntiAlias;
                new WhalePet(g).Draw(Pose.Preview(21,1.21f,1.21f,0),110,145,1);
                int water=0;
                for(int y=20;y<44;y++) for(int x=88;x<133;x++) {
                    Color c=frame.GetPixel(x,y);
                    if(c.B>c.R+25 && c.G>c.R+15 && c.G>135) water++;
                }
                if(water<20) {
                    Console.Error.WriteLine("FAIL: rapid-click reaction has no whale water spout above the head");return 1;
                }
                frame.Save("build/whale-spray.png");
            }
            Console.WriteLine("PASS: rapid-click reaction produces a whale water spout.");return 0;
        }
    }
}
