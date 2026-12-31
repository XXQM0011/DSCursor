using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor {
    internal sealed partial class WhalePet {
        static PointF BandPoint(Portrait v,float t,float r) {
            return new PointF((172+r)*Sin(t)*v.C+(62-(62+r*.28f)*Cos(t))*v.S,
                -31-(157+5*v.S+r)*Cos(t));
        }
        static Shape BandStrip(Portrait v,float from,float to,float r) {
            var p=BandPoint(v,from,r);var path=M(p.X,p.Y);
            for(int i=1;i<=32;i++) {
                p=BandPoint(v,Mix(from,to,i/32f),r);path.L(p.X,p.Y);
            }
            return path;
        }
        void Band(Portrait v,bool far) {
            float from=0,to=(far?-1:1)*(float)Math.PI*.5f;
            // Individual scallops stay at fixed points on a rigid arched band.
            // Hidden ones pass behind the hair instead of bunching up at its top.
            const int count=6;
            Line(BandStrip(v,from,to,12),rim,34);
            Line(BandStrip(v,from,to,12),C(0xF8F1F2),29);
            for(int i=0;i<count;i++) {
                float t=Mix(from,to,(i+.5f)/count);
                var p=BandPoint(v,t,14);
                float dx=172*Cos(t)*v.C+62*Sin(t)*v.S,dy=157*Sin(t);
                float width=Clamp((float)Math.Sqrt(dx*dx+dy*dy)/155,.38f,1.12f);
                var save=g.Save();g.TranslateTransform(p.X,p.Y);
                float a=(float)(Math.Atan2(dy,dx)*180/Math.PI);
                g.RotateTransform(a);g.ScaleTransform(width,v.C<0?-1:1);
                Oval(0,0,26,20,flour,Visible(rim),3.2f);
                g.Restore(save);
            }
            Line(BandStrip(v,from,to,10),C(0xFFFBF8),28);
            for(int i=0;i<count;i++) {
                float t=Mix(from,to,(i+.5f)/count);
                PointF p=BandPoint(v,t,13);
                float dx=172*Cos(t)*v.C+62*Sin(t)*v.S,dy=157*Sin(t);
                float width=Clamp((float)Math.Sqrt(dx*dx+dy*dy)/155,.42f,1.08f);
                var st=g.Save();g.TranslateTransform(p.X,p.Y);g.RotateTransform((float)(Math.Atan2(dy,dx)*180/Math.PI));
                g.ScaleTransform(width,v.C<0?-1:1);
                Line(M(-19,-4).C(-18,-13,-14,-13,-11,-13).C(-9,-18,-4,-17,0,-15)
                    .C(5,-17,9,-16,11,-13).C(16,-13,18,-10,19,-4),C(0xDCC7D0),1.6f);
                Grad(M(-13,15).C(-11,-5,7,-3,7,15).Z(),C(0xDFD4E6),C(0xB6AECB));
                Oval(-2,7,4.7f,6.6f,flour);
                g.Restore(st);
            }
            Line(BandStrip(v,from,to,-2),rim,13);
            Line(BandStrip(v,from,to,-2),C(0x3C4A82),8);
        }
        void Wing(Portrait v,int side,float flap) {
            var p=BandPoint(v,side*(float)Math.PI*.5f,0);
            float sx=side*.85f*v.C+v.S*.79f;
            float facing=side*v.C;
            if(Math.Abs(sx)>.015f) Stamp(Model.wing,p.X,p.Y,facing*flap,sx,1);
            float bow=Smooth((.91f-Math.Abs(sx))/.35f);
            if(bow>.001f) PartAt(Model.bow,p.X,p.Y,flap*.38f*facing,side*(.73f+.27f*v.S)/Unit,(.88f+.12f*v.S)/Unit,bow);
        }
        void TurnPortrait(Portrait v,float flap,float wind,float swing,float front,float mirror,float lean) {
            var save=g.Save();g.ScaleTransform(Unit,Unit);
            RearHair(v,swing,wind,true);
            if(v.Q<1.45f) {
                Cheeks(v);
                Fringe(v,wind);
                if(front>0) {
                    // The front inlay contains the artist's linework and fringe.
                    // It is clipped inside the band so each bow has one owner.
                    var art=g.Save();g.TranslateTransform(v.Lip*.82f,0);
                    g.ScaleTransform(mirror/Unit,1/Unit);
                    using(var region=M(-24,-4).C(-23,-17,-15,-28,0,-28)
                        .C(14,-28,22,-20,22,-6).L(24,4).C(21,12,18,17,1,17)
                        .C(-16,17,-25,11,-24,-4).Z()) g.SetClip(region.Path,CombineMode.Intersect);
                    Model.face.Draw(g,high,front);g.Restore(art);
                }
            }
            float back=Smooth((v.Q-1.61f)/.34f),approach=1-Smooth((v.Q-.07f)/.25f);
            float visibility=Math.Max(back,approach);
            if(visibility>0) {
                var far=g.Save();
                if(visibility<1) {
                    float edge=Mix(-283,35,visibility);
                    if(v.Q>1) g.ScaleTransform(-1,1);
                    using(var reveal=M(-320,-270).L(15,-270).L(15,-210)
                        .C(edge+87,-182,edge+17,-136,edge,-36)
                        .C(edge-2,9,edge+7,89,edge+7,112).L(-320,112).Z())
                        g.SetClip(reveal.Path,CombineMode.Intersect);
                    if(v.Q>1) g.ScaleTransform(-1,1);
                }
                Band(v,true);Wing(v,-1,flap-lean*mirror*2);
                g.Restore(far);
            }
            Band(v,false);Wing(v,1,flap+lean*mirror*2);
            // The center rosette hides the overlap of the two arcs.
            Oval(0,-204-5*v.S,14,12,flour,C(0xDECBD3),1.8f);
            g.Restore(save);
        }
    }
}
