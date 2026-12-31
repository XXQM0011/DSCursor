using System;

namespace DScursor
{
    internal sealed partial class WhalePet
    {
        void SweepingTail(Pose p,float step,float yaw,float foreground=0) {
            float t=p.Time,rest=1-p.Doze;
            float wag=(5*Sin(5*t)+step*6+3*p.Lie*Sin(3*t)+15*Sin(t*17)*p.Shy+9*Sin(t*12)*p.Curious)*rest;
            // Turn behind the skirt. The fin is edge-on and completely occluded
            // at the crossing, so an interrupted turn never flips a visible tip.
            float side=Mix(1,-p.TailSide,Smooth((p.Walk+p.Grip)*1.6f));
            double angle=p.SpinAngle*Math.PI/180;
            side=Mix(side,Clamp(Cos(angle)-.9f*Sin(angle),-1,1),Smooth(p.BusySpin));
            side=Mix(side,-1,p.Lie);
            float show=Smooth(Math.Abs(side)*2.2f)*(1-Smooth(p.Hug*2.25f));
            if(show<.012f) return;
            var s=g.Save();g.ScaleTransform(side<0?-1:1,1);
            float spread=Math.Abs(side),reach=Math.Abs(yaw)*(8-5*p.BusySpin)+p.Glide*5+p.Lie*5;
            g.TranslateTransform((15+reach*.54f)*spread,-17-p.Sit*2);
            g.RotateTransform(wag-10*p.Run+9*p.Glide-12*p.Lie);
            g.ScaleTransform(show,show);
            float fork=10+reach*.6f;
            if(foreground==0) Grad(M(-10,-4).C(2,-1,fork-3,-6,fork+2,-7).L(fork+3,-1)
                .C(fork-3,6,-2,6,-10,4).Z(),hair,deep,outline,1.05f);
            PartAt(Model.fluke,fork,-3.6f,5*rest*Sin(5*t-1)+step*6,1+.12f*p.Run,1,foreground>0?foreground:1);
            g.Restore(s);
        }
    }
}
