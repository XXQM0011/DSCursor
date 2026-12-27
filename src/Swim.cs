using System;

namespace DScursor
{
    internal sealed partial class WhalePet
    {
        // All moving parts use the same stride clock. The supporting foot stays
        // low until the airborne stroke takes over, including during a reversal.
        void Shoes(Pose p,float walk,float swim,float rise,float flat) {
            float sit=Smooth(p.Sit),side=p.BodySide;
            float plant=rise*(1-.7f*p.Run)*(1-swim),stride=p.Stride;
            for(int i=-1;i<=1;i+=2) {
                float push=Sin(stride)*walk*i, tuck=Math.Max(0,i*Cos(stride))*walk;
                float px=i*(10-1.3f*p.Turn)+push*side*(5+p.Run*2);
                float py=-3+plant-tuck*(4+3*p.Run);
                float angle=push*19+side*6;
                px=Mix(px,i*9-7*side,swim);
                py=Mix(py,-4-2*i*Sin(stride-.62f),swim);
                angle=Mix(angle,side*35+i*12*Sin(stride-.43f),swim);
                px=Mix(px,i*20,sit);
                py=Mix(py,-5,sit);
                angle=Mix(angle,i*42,sit);
                Leg(Mix(px,-44-3*i,flat),Mix(py,-4-2*i,flat),Mix(angle,63+5*i,flat));
            }
        }
        void Paddle(Pose p,float step,float swim,float wave,bool foreground) {
            // Shoulders stay under the chin. On a wave only the wrist passes in front.
            for(int i=foreground?1:-1;i<=1;i+=2) {
                float stroke=Sin(p.Stride-.73f)*i;
                float x=i*(20-p.Sit*13)+step*4+p.BodySide*1.5f;
                float y=-20+step*5*i+p.Sit*4-p.Turn*2;
                x=Mix(x,i*(31+stroke*3)-p.BodySide*3,swim);
                y=Mix(y,-27+5*stroke-i*p.BodySide*3,swim);
                if(i==1) {
                    x=Mix(x,31+5*Sin(15*p.Time),wave);
                    y=Mix(y,-44+3*Cos(15*p.Time),wave);
                }
                var layer=g.Save();
                if(i==1 && wave>.01f) {
                    var wrist=new System.Drawing.RectangleF(19,-63,36,9+31*Smooth(wave*1.6f));
                    if(foreground) g.SetClip(wrist,System.Drawing.Drawing2D.CombineMode.Intersect);
                    else g.SetClip(wrist,System.Drawing.Drawing2D.CombineMode.Exclude);
                }
                Sleeve(i*13,-34+p.Sit*5,x,y,i*(4+wave*3));
                g.Restore(layer);
            }
        }
        void SeaFoam(Pose p,float swim) {
            float amp=swim*(1-p.Turn)*(1-p.BusySpin)*(1-p.Dizzy);
            if(amp<.02f || p.Roll!=0) return;
            for(int i=0;i<3;i++) {
                float age=(p.Time*1.24f+i/3f)%1;
                float life=amp*Sin(Math.PI*age),r=1.1f+life*(i==1?3.5f:2.45f);
                float x=-(38+45*age)*p.TailSide;
                float y=-7-19*age*age-4*Sin(age*6.28f+i)-p.Pitch*age*12;
                Oval(x,y,r,r,A((int)(124*life),0x8BEBFF),A((int)(242*life),0x50BCF0),1.1f);
                Oval(x-r*.26f,y-r*.31f,r*.35f,r*.28f,A((int)(255*life),0xFFFFFF));
            }
        }
    }
}
