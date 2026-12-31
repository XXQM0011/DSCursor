using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DScursor
{
    // A smooth angle in Pose may still select two unrelated drawings, especially
    // away from dead center. Compare pixels from the real renderer, not angles.
    internal static class RotationTest
    {
        const int W=120,H=124;
        static int failures;
        static void Check(bool ok,string problem) {
            if(!ok) { Console.Error.WriteLine("FAIL: "+problem); failures++; }
        }
        static void Capture(Bitmap frame,Pose p,byte[] data) {
            using(var g=Graphics.FromImage(frame)) {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.Clear(Ink.C(0xECF7FF));
                new WhalePet(g).Draw(p,W/2,H-9,1);
            }
            var region=frame.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try { Marshal.Copy(region.Scan0,data,0,data.Length); }
            finally { frame.UnlockBits(region); }
        }
        static double Delta(byte[] a,byte[] b) {
            int change=0;
            for(int i=0;i<a.Length;i++) change+=Math.Abs(a[i]-b[i]);
            return change/(3.0*W*H);
        }
        static void Sweep(string name,int steps,Func<int,Pose> sample,double limit,double minRange) {
            var last=new byte[W*H*4];var now=new byte[last.Length];var first=new byte[last.Length];
            int peak=0;double high=0,range=0;
            using(var frame=new Bitmap(W,H,PixelFormat.Format32bppPArgb)) {
                Capture(frame,sample(0),first); Array.Copy(first,last,first.Length);
                for(int i=1;i<=steps;i++) {
                    Capture(frame,sample(i),now);
                    double d=Delta(last,now);
                    if(d>high) { high=d;peak=i; }
                    range=Math.Max(range,Delta(first,now));
                    var swap=now;now=last;last=swap;
                }
            }
            Console.WriteLine("{0}: peak {1:F3} at {2}/{3}, range {4:F2}",name,high,peak,steps,range);
            Check(range>minRange,name+" lost its change of view");
            Check(high<limit,name+" abrupt change at sample "+peak);
        }
        public static int Main() {
            Sweep("front seam",1,i=>new Pose { Walk=1,Side=i==0?-.000001f:.000001f,Time=.85f,Stride=1.15f },.25,0);
            // Freeze all motion except yaw. Each step covers half a degree.
            Sweep("walking yaw",360,i=>new Pose { Walk=1,Side=1-i/180f,Time=.85f,Stride=1.15f },3,14);
            Sweep("loading spin",720,i=>new Pose { BusySpin=1,SpinAngle=i*.5f,Time=.85f },3,14);
            Sweep("start and coast",240,i=>new Pose { Side=1,Walk=i/240f,Time=.85f,Stride=.65f },3,14);
            Sweep("spin settles",240,i=>new Pose { BusySpin=i/240f,SpinAngle=0,Time=.85f },3,1);
            Sweep("walk to spin",240,i=>new Pose { Walk=1,Side=-1,BusySpin=i/240f,SpinAngle=0,Time=.85f },3,14);
            Sweep("spin seam",1,i=>new Pose { BusySpin=1,SpinAngle=i==0?359.99999f:.00001f,Time=.85f },.25,0);
            foreach(float start in new[]{.26f,1.56f}) {
                Sweep("preview turn "+start,150,i=>{
                    float t=start+i/240f;
                    return Pose.Preview(1,t,t,0);
                },8,14);
            }
            if(failures==0) Console.WriteLine("PASS: full rendered turn, acceleration, deceleration and spin.");
            return failures==0?0:1;
        }
    }
}
