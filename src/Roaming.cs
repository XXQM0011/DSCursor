using System;
using System.Drawing;

namespace DScursor
{
    // The route is a moving foot target. Motion owns the actual position and gait.
    internal sealed class Roaming
    {
        readonly Random random;
        Rectangle area;
        float scale, x0, y0, x1, y1, bend, duration, ramp;
        double elapsed, rest;
        int heading, tripsUntilNap;

        internal Roaming() : this(new Random()) { }
        internal Roaming(int seed) : this(new Random(seed)) { }
        Roaming(Random random) {
            this.random=random;
            tripsUntilNap=random.Next(10,19);
        }

        float Range(float min,float max) { return min+(max-min)*(float)random.NextDouble(); }
        static float Clamp(float v,float lo,float hi) { return Math.Max(lo,Math.Min(hi,v)); }

        void Depart(float x,float y) {
            float left=area.Left+85*scale, right=area.Right-85*scale;
            float top=area.Top+130*scale, bottom=area.Bottom-16*scale;
            if(right<left) left=right=area.Left+area.Width*.5f;
            if(bottom<top) top=bottom=area.Top+area.Height*.5f;
            x0=Clamp(x,left,right); y0=Clamp(y,top,bottom);

            // Usually continue in the same direction. Turn inwards before a
            // short trip would leave us pacing against the side of the screen.
            bool first=heading==0;
            if(first) heading=random.Next(2)==0?-1:1;
            else if(random.Next(4)==0) heading=-heading;
            float room=heading>0?right-x0:x0-left;
            if(room<Math.Min(155*scale,(right-left)*.4f)) {
                heading=-heading;
                room=heading>0?right-x0:x0-left;
            }
            bool jog=!first && room>320*scale && random.Next(5)==0;
            float step=Math.Min(room*Range(.68f,.94f),scale*(jog?Range(310,620):Range(150,430)));
            x1=x0+heading*step;
            float rise=Range(-1,1)*Math.Max(step*.53f,115*scale);
            if(y0+rise<top || y0+rise>bottom) rise=-rise;
            float clearance=Math.Min(4*scale,(bottom-top)*.25f);
            y1=Clamp(y0+rise,top+clearance,bottom-clearance);
            // A quadratic arc stays in bounds when its control point does.
            float mid=(y0+y1)*.5f;
            bend=Clamp(mid+step*Range(-.20f,.20f),top,bottom)-mid;
            float distance=(float)Math.Sqrt(step*step+(y1-y0)*(y1-y0));
            float pace=scale*(jog?Range(295,365):Range(78,124));
            ramp=Math.Min(.55f,distance/pace);
            duration=Math.Max(.9f,distance/pace+ramp);
        }

        float Pause() {
            if(--tripsUntilNap==0) {
                tripsUntilNap=random.Next(10,19);
                return IdleTiming.Doze+Range(3,7);
            }
            int choice=random.Next(10);
            if(choice==0) return IdleTiming.LookAround+Range(3,6);
            return choice<4?Range(4,8):Range(1.1f,2.5f);
        }

        public void Step(Motion m,float dt,Rectangle area,float scale) {
            if(dt<=0) return;
            if(duration==0 || this.area!=area || this.scale!=scale) {
                this.area=area; this.scale=scale;
                elapsed=rest=0;
                Depart(m.X,m.Y);
            }
            if(rest>0) {
                rest-=dt;
                m.WanderTo(dt,x1,y1,area,scale,false);
                if(rest<=0) {
                    // Carry fractional frames so route timing stays consistent
                    // on displays with different refresh rates.
                    elapsed=Math.Min(-rest,.075);
                    Depart(x1,y1);
                }
                return;
            }

            // Integrate a trapezoidal speed profile. A stall can advance idle
            // time in full, but walking resumes without skipping across the desk.
            elapsed+=Math.Min(dt,.075f);
            float t=Math.Min((float)elapsed,duration), remaining=duration-t;
            float u;
            if(t<ramp) u=t*t/(2*ramp);
            else if(remaining<ramp) u=duration-ramp-remaining*remaining/(2*ramp);
            else u=t-ramp*.5f;
            u/=duration-ramp;
            m.WanderTo(dt,x0+(x1-x0)*u,y0+(y1-y0)*u+2*bend*u*(1-u),area,scale,true);
            if(t>=duration) rest=Pause()-(elapsed-duration);
        }
    }
}
