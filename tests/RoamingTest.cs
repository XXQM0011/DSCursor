using System;
using System.Drawing;

namespace DScursor
{
    internal static class RoamingTest
    {
        static void Check(bool ok,string message) {
            if(!ok) throw new Exception(message);
        }

        static void Simulate(int seed,int rate,Rectangle area,float scale) {
            var route=new Roaming(seed);
            var m=new Motion { X=area.Left+85*scale, Y=area.Bottom-16*scale };
            float dt=1f/rate, start=m.X, far=m.X, high=m.Y;
            bool walk=false, jog=false, sit=false, look=false, nap=false, awake=false;
            int heading=0, reversals=0, lastTurn=0;
            for(int i=0;i<rate*360;i++) {
                float x=m.X, y=m.Y;
                route.Step(m,dt,area,scale);
                float dx=(m.X-x)/scale, dy=(m.Y-y)/scale;
                Check(m.X>=area.Left+85*scale && m.X<=area.Right-85*scale &&
                      m.Y>=area.Top+130*scale && m.Y<=area.Bottom-16*scale,"left the work area");
                Check(Math.Sqrt(dx*dx+dy*dy)<500*dt,"abrupt change in position");
                if(Math.Abs(dx)>20*dt) {
                    if(heading*dx<0) {
                        Check(i-lastTurn>rate,"rapid reversal");
                        ++reversals; lastTurn=i;
                    }
                    heading=Math.Sign(dx);
                }
                far=Math.Max(m.X,far); high=Math.Min(m.Y,high);
                Pose p=m.Pet;
                walk|=p.Walk>.9f && p.Run<.05f;
                jog|=p.Run>.5f;
                sit|=p.Sit>.95f;
                look|=p.Wonder>.95f;
                nap|=p.Doze>.95f;
                awake|=nap && p.Walk>.9f && p.Doze<.01f;
                if(p.Sit>.95f || p.Wonder>.95f || p.Doze>.95f)
                    Check(Math.Abs(dx)+Math.Abs(dy)<2*dt,"drift at rest");
                Check(!m.Held && m.Opacity==0 && p.Meal==0 && p.Dizzy==0,"unexpected pointer reaction");
            }
            Check(far-start>300*scale && area.Bottom-high>100*scale && reversals>2,"insufficient exploration");
            Check(walk && jog && sit && look && nap && awake,"missing activity or failed to wake");
            Console.WriteLine("Roaming passed at {0} Hz, scale {1}, {2} turns",rate,scale,reversals);
        }

        static Motion Start(int rate) {
            var route=new Roaming(17);
            var m=new Motion { X=400, Y=390 };
            var area=new Rectangle(0,0,1280,720);
            for(int i=0;i<rate;i++) route.Step(m,1f/rate,area,1);
            Check(Math.Abs(m.X-400)>25,"no autonomous departure");
            float x=m.X, y=m.Y;
            route.Step(m,5,area,1);
            Check(Math.Abs(m.X-x)+Math.Abs(m.Y-y)<22,"jump after long frame");
            return m;
        }

        static void Resize() {
            var route=new Roaming(72);
            var m=new Motion { X=380, Y=260 };
            var area=new Rectangle(0,0,960,640);
            for(int i=0;i<30;i++) route.Step(m,1f/60,area,1);
            // Simulate placement on a narrow secondary display while walking.
            area=new Rectangle(-400,-150,400,480);
            m.X=-200; m.Y=150;
            for(int i=0;i<60*45;i++) {
                route.Step(m,1f/60,area,2);
                Check(m.X>=-230 && m.X<=-170 && m.Y>=110 && m.Y<=298,"stale route after resize");
            }
        }

        public static int Main() {
            try {
                Motion slow=Start(30), fast=Start(144);
                Check(Math.Abs(slow.X-fast.X)+Math.Abs(slow.Y-fast.Y)<5,"frame rate changed route");
                Resize();
                Simulate(42,30,new Rectangle(-1920,-160,1920,1040),1.18f);
                Simulate(17,60,new Rectangle(0,32,1280,688),.57f);
                Simulate(8,144,new Rectangle(320,0,2048,1152),1.5f);
                return 0;
            } catch(Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }
    }
}
