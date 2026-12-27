using System;

namespace DScursor
{
    internal sealed partial class WhalePet
    {
        // The tail sweeps up behind the curls. Its fork is completely hidden by
        // the head when it passes through the center, including on a reversal.
        void SweepingTail(Pose p,float step) {
            float side=Mix(p.TailSide,1,p.Lie), spread=Math.Abs(side);
            float tuck=Math.Max(p.BusySpin,p.Roll==0?0:1);
            float t=p.Time;
            float sweep=1-p.Doze,swim=p.Glide*(1-p.Lie);
            float wag=(4*Sin(5*t)+step*4+3*p.Lie*Sin(3*t)+12*Sin(t*17)*p.Shy+8*Sin(t*12)*p.Curious)*sweep;
            float up=Math.Max(p.Run,p.Grip)+p.Lie*1.05f+p.Startle*.7f;
            float angle=Mix(-60,3+wag-up*13+swim*11-p.Brake*7-p.Pitch*5,spread);
            float flick=(.44f*Sin(5*t-1.24f)+.54f*Sin(p.Stride-1.35f)*p.Walk+.27f*p.Trail*side)*sweep;
            float length=1-Smooth(p.Hug*2.25f);
            if(length<.02f) return;
            var tail=g.Save();
            g.TranslateTransform((-17+p.Lie*6)*side,-17-p.Sit*3-p.Lie*2);
            g.ScaleTransform((side>0?-1:1)*(1-.24f*tuck)*length,length);
            g.RotateTransform(angle);
            Tail(flick*spread);
            g.Restore(tail);
        }
    }
}
