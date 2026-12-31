using System;

namespace DScursor
{
    internal sealed partial class WhalePet
    {
        // All moving parts use the same stride clock. The supporting foot stays
        // low until the airborne stroke takes over, including during a reversal.
        void Shoes(Pose p,float walk,float swim,float rise,float flat,bool profile=false) {
            float sit=Smooth(p.Sit),side=p.BodySide;
            float plant=rise*(1-.7f*p.Run)*(1-swim),stride=p.Stride;
            for(int i=-1;i<=1;i+=2) {
                float push=Sin(stride)*walk*i, tuck=Math.Max(0,i*Cos(stride))*walk;
                float px=i*(6.45f-1.3f*p.Turn)*(1-.88f*walk)+push*side*(12+p.Run*2);
                float py=-3+plant-tuck*(4+3*p.Run)-1.4f*Math.Abs(push);
                float angle=-push*side*30+side*3*walk;
                px=Mix(px,i*9-7*side,swim);
                py=Mix(py,-4-2*i*Sin(stride-.62f),swim);
                angle=Mix(angle,side*35+i*12*Sin(stride-.43f),swim);
                // Knees tuck under the skirt. Both toes settle gently to the
                // same side, keeping the hem closed throughout the transition.
                px=Mix(px,i*3.8f+2,sit);
                py=Mix(py,-1+i*.32f,sit);
                angle=Mix(angle,8+i*2,sit);
                float yaw=p.SpinAngle;
                if(yaw!=0) px=px*Cos(yaw*Math.PI/180)+Sin(yaw*Math.PI/180)*1.2f;
                Leg(Mix(px,-37-2*i,flat),Mix(py,-10-4*i,flat),Mix(angle,68+5*i,flat),i,profile?Math.Sign(side):0,yaw);
            }
        }
        void Paddle(Pose p,float step,float swim,float wave,bool foreground,float yaw=0,bool behind=false) {
            // Shoulders stay under the chin. On a wave only the wrist passes in front.
            for(int i=foreground?1:-1;i<=1;i+=2) {
                float stroke=Sin(p.Stride-.73f)*i;
                float x=i*(19.3f-p.Sit*13)+step*7+p.BodySide*1.5f;
                float y=-27+step*4*i+p.Sit*8-p.Turn*2;
                x=Mix(x,i*(31+stroke*3)-p.BodySide*3,swim);
                y=Mix(y,-27+5*stroke-i*p.BodySide*3,swim);
                float depth=Sin(yaw*Math.PI*.5),across=Cos(yaw*Math.PI*.5);
                // The projected far arm is drawn before the dress. Its sleeve
                // can no longer float on top of the apron or end at a cut line.
                bool far=i*depth>.12f && wave<.01f;
                if(far!=behind) continue;
                float arc=i*step*11-depth*13*swim;
                x=x*across+arc*Math.Abs(depth)+i*5*p.BusySpin*across;
                y=Mix(y,-23-5*Math.Abs(step)-7*swim,Math.Abs(depth));
                y-=p.BusySpin*(3+2*across);
                if(i==1) {
                    x=Mix(x,33+4*Sin(15*p.Time),wave);
                    y=Mix(y,-49+3*Cos(15*p.Time),wave);
                }
                var layer=g.Save();
                if(i==1 && wave>.01f) {
                    var wrist=new System.Drawing.RectangleF(19,-63,36,9+31*Smooth(wave*1.6f));
                    if(foreground) g.SetClip(wrist,System.Drawing.Drawing2D.CombineMode.Intersect);
                    else g.SetClip(wrist,System.Drawing.Drawing2D.CombineMode.Exclude);
                }
                Arm(i,x,y,i*(4*across+wave*6));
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
