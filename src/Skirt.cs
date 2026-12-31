using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor {
    internal sealed partial class WhalePet {
        void DressFrame(float sway,float yaw,float sit) {
            g.TranslateTransform(0,-42);g.RotateTransform(sway);g.TranslateTransform(0,42);
            g.ScaleTransform(1+.08f*sit,1);
            BindShoulders(yaw);
        }
        void Dress(float sway,float yaw,float sit) {
            var s=g.Save();DressFrame(sway,yaw,sit);
            Grad(M(-9,-49).L(9,-49).L(9,-36).L(14,-24).L(-14,-24).L(-9,-36).Z(),dress,deep,outline,1);
            g.ScaleTransform(Unit,Unit);
            float angle=yaw*(float)Math.PI*.5f,depth=Sin(angle),side=Math.Abs(depth),away=Smooth((Math.Abs(yaw)-1)/.40f);
            float waist=-229,spread=1-.16f*side*side;
            g.ScaleTransform(spread,1);
            using(var gown=M(-66,-312).L(66,-312).L(53,waist)
                .C(65,-207,104,-166,146,-139).L(151,-126)
                .C(79,-76,-79,-76,-151,-126).L(-146,-139)
                .C(-106,-163,-69,-203,-53,waist).Z()) {
                using(var fabric=new LinearGradientBrush(new Point(-156,0),new Point(156,0),dress,deep)) {
                    fabric.InterpolationColors=new ColorBlend {Positions=new[]{0f,.45f,.84f,1f},
                        Colors=new[]{C(0x191D3F),C(0x373F70),C(0x2B3056),C(0x191A37)}};
                    g.FillPath(fabric,gown.Path);
                }
                using(var pen=RoundPen(outline,4)) g.DrawPath(pen,gown.Path);
                var mask=g.Save();g.SetClip(gown.Path,CombineMode.Intersect);
                for(int i=-2;i<=2;i++) {
                    float f=(i*.42f+.32f*depth),x=54*f;
                    Grad(M(x,waist).C(x*1.6f,-192,x*2,-150,x*2.55f,-119)
                        .L(x*2.55f-13,-114).C(x*2-6,-161,x*1.6f-3,-197,x,waist).Z(),A(36,0x181533),A(135,0x181533));
                }
                if(away<.999f) {
                    float width=Math.Max(.003f,(1-away)*(1-.23f*side*side));
                    Stamp(Model.bib,52*depth,waist,0,width,1);
                    // The apron is attached to the belt. Its lower edge
                    // travels farther than the knot as the skirt widens.
                    var apr=g.Save();g.TranslateTransform(53*depth,waist);
                    using(var fold=new Matrix(width,0,depth*.49f,1,0,0))g.MultiplyTransform(fold);
                    Stamp(Model.apron,0,0,0,1,1);g.Restore(apr);
                }
                g.Restore(mask);
            }
            Stamp(Model.trim,0,0,0,1,1);

            g.Restore(s);
        }
    }
}
