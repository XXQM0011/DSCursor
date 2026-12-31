using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor
{
    internal sealed partial class WhalePet : Ink
    {
        static readonly Color outline=C(0x17142F),deep=C(0x20254E),skin=C(0xFFF0E7),blush=C(0xDD9393),
            gold=C(0xF0BE87),flour=C(0xFFFBFC),shadow=C(0x232955),hair=C(0x495FA4),
            tip=C(0x70A7F4),dress=C(0x303864),ribbon=C(0x58AFF2),ion=C(0xA5E3FF);
        public WhalePet(Graphics graphics) : base(graphics) {}
        void Tie(float x,float y,float size,float lean,Color color,Color shade,bool tails) {
            var before=g.Save(); g.TranslateTransform(x,y); g.RotateTransform(lean); g.ScaleTransform(size,size);
            for(int i=-1;i<=1;i+=2) {
                var s=g.Save(); g.ScaleTransform(i,1);
                if(tails) Fill(M(.3f,0).L(5,7).L(2.5f,6).L(1,7).L(-.3f,2).Z(),shade,outline,1.1f);
                Grad(M(0,0).C(2,-2,5,-4.8f,6,-3.6f).C(7,-2,7,3,6,4).C(5,5,2,2,0,1).Z(),color,shade,outline,1.1f);
                Line(M(1,0).L(3.5f,-.4f),A(138,0x20305A),.86f);
                g.Restore(s);
            }
            Fill(M(0,-2.1f).L(1.75f,0).L(0,2.25f).L(-1.75f,0).Z(),gold,outline,.8f);
            Oval(-.25f,-.45f,.51f,.59f,flour); g.Restore(before);
        }
        void Eye(int side,float close,float look,float up,bool dizzy,float sad,float sparkle,float pout,float tear) {
            var st=g.Save();
            g.TranslateTransform(side<0?-9:9.15f,6.05f);
            var lashes=C(0x251322);
            float smile=Smooth((close-1)/.27f),open=1-Smooth((close-.04f)/.96f);
            if(dizzy) {
                Line(M(-.4f,.6f).C(-2,-1,1,-2.3f,2,.2f).C(3.5f,4,-3,5,-4,.8f)
                    .C(-6,-6,4,-6,4.5f,.2f),deep,1.45f);
            } else {
                if(open>.02f) {
                    PartAt(side<0?Model.eyeL:Model.eyeR,look*.44f,.45f*up+.7f*(1-open),side*(-14*pout+11*sad),1,open);
                    if(sparkle>.02f) {
                        var star=g.Save(); g.TranslateTransform(look*.44f,.35f+up*.45f);
                        float r=3.9f*sparkle*open;
                        Fill(M(0,-r).C(.24f*r,-.24f*r,.24f*r,-.24f*r,r,0)
                            .C(.24f*r,.24f*r,.24f*r,.24f*r,0,r).C(-.24f*r,.24f*r,-.24f*r,.24f*r,-r,0)
                            .C(-.24f*r,-.24f*r,-.24f*r,-.24f*r,0,-r).Z(),C(0xFFE16D),flour,.68f*sparkle);
                        g.Restore(star);
                    }
                }
                if(open<.72f) {
                    var shut=g.Save(); g.ScaleTransform(side,1);
                    float y=.7f-4.1f*open, curve=Mix(2.15f,-2.8f,smile)*(1-open);
                    float weight=1.45f*Smooth((.72f-open)/.57f);
                    Line(M(-4.2f,y).C(-2,y+curve,2,y+curve,4.7f,y-.54f),lashes,weight);
                    Line(M(3.2f,y+.14f).L(5.25f,y-1.6f),lashes,weight*.77f);
                    g.Restore(shut);
                }
            }
            if(pout>.08f) {
                var brow=g.Save();g.ScaleTransform(side,1);
                Line(M(-3,-6.2f).L(3,-8.4f),A((int)(238*pout),0x232044),.9f);g.Restore(brow);
            }
            if(sad>.01f) {
                float k=(tear+(side+1)*.24f)%1,r=sad*(1-Smooth((k-.76f)*4.2f));
                Oval(0,4,3*sad,.94f*sad,ion);
                if(r>.05f) {
                    float y=4.5f+k*k*14;
                    Oval(side*1.4f,y,2.27f*r,2.75f*r,C(0x86DDFE),shadow,.6f*r);
                    Oval(side*1.4f-.63f,y-.7f,.8f*r,.8f*r,flour);
                }
            }
            g.Restore(st);
        }
        void CrownCurl(Portrait view,float sign,float angle) {
            float loop=view.C+sign*.89f*view.S;
            float edge=1-Smooth((Math.Abs(loop)-.2f)/.33f);
            var st=g.Save();g.TranslateTransform(-.62f*view.C,-33.49f+.8f*view.S);g.RotateTransform(angle);
            PartAt(Model.tuft,0,0,0,loop,1,1-edge);
            if(edge>0) {
                // A twisted strand still has thickness when seen edge-on.
                // Bend the apex in depth as the tip crosses the root.
                float bend=sign*view.S*edge*7,tip=-17*loop;
                float old=opacity;opacity*=edge;
                using(var strand=M(0,0).C(2*loop+bend,-11,tip+bend,-11,tip,2.8f)) {
                    using(var ink=RoundPen(Visible(rim),3.0f)) g.DrawPath(ink,strand.Path);
                    using(var blue=RoundPen(Visible(cobalt),2.0f)) g.DrawPath(blue,strand.Path);
                }
                opacity=old;
            }
            g.Restore(st);
        }
        void Head(float x,float y,float scale,float tilt,float turn,float up,float blink,float pout,float bite,float sway,bool dizzy,
                  float sad=0,float sparkle=0,float tear=0,float gaze=0,float hairWind=0,float earSpring=0,float wink=0,float smile=0,float pivotView=0,float hairSwing=0) {
            var origin=g.Save();g.TranslateTransform(x,y);g.RotateTransform(tilt);g.ScaleTransform(scale,scale);
            BindHeadCover();
            var view=new Portrait(pivotView);
            float q=view.Q,sign=pivotView>0?-1:1;
            float flap=sway*2+sad*21-sparkle*12-Clamp(earSpring,-1,1)*12;
            float front=1-Smooth(q/.23f);
            var viewSpace=g.Save();g.ScaleTransform(sign,1);
            TurnPortrait(view,flap,hairWind*sign,hairSwing*sign,front,sign,turn);
            g.Restore(viewSpace);
            CrownCurl(view,sign,hairWind*15-sway*5-earSpring*6);
            if(q>=1.40f) { g.Restore(origin);return; }
            float look=Clamp(turn*1.1f+gaze*.48f,-1.6f,1.6f);
            for(int side=-1;side<=1;side+=2) {
                bool near=side==sign;
                float size=near?view.NearWidth:view.FarWidth;
                if(size<.01f || (!near && q>.71f) || q>1.27f) continue;
                float start=side<0?-9:9.15f;
                float tx=sign*(near?view.Near:view.Far)*Unit;
                if(front>0) tx=Mix(tx,start+sign*view.Lip*Unit*.82f,front);
                var orbital=g.Save();
                // Keep each iris round as it passes behind the cheek. Clip the
                // hidden portion, instead of shrinking an entire eye to a line.
                if((!near && q>.43f) || q>1) {
                    float low=view.Left+2+9*Smooth((q-.46f)/.52f);
                    float highEdge=view.Right-5;
                    if(highEdge<=low) { g.Restore(orbital);continue; }
                    g.SetClip(new RectangleF((sign>0?low:-highEdge)*Unit,-12,(highEdge-low)*Unit,31),CombineMode.Intersect);
                }
                g.TranslateTransform(tx,.36f*view.S);
                g.ScaleTransform(size,1);g.TranslateTransform(-start,0);
                float lid=Mix(blink,side>0?1.3f:0,wink);
                Eye(side,lid,look,up,dizzy,sad,Math.Max(sparkle,side<0?wink*.5f:0),pout,tear);
                float warmth=Math.Max(pout,Math.Max(wink,smile));
                if(warmth>.05f) for(int j=0;j<3;j++) Oval(12.4f*side,11.3f,4.1f-j*.75f,1.93f-j*.4f,A((int)(42*warmth),0xF18089));
                g.Restore(orbital);
            }
            float lipScale=(1-.41f*view.S)*(1-Smooth((q-.98f)/.23f));
            if(lipScale<.01f) { g.Restore(origin);return; }
            g.TranslateTransform(sign*view.Lip*Unit*(1-.18f*front)+look*.6f*(1-view.S),12.95f+.19f*up+.52f*view.S);
            g.ScaleTransform(lipScale,1);
            Color lip=C(0xAB555F);
            if(sad>.3f) Line(M(-2,.55f).C(-1.1f,-.89f,1.1f,-.89f,2,.55f),lip,.82f);
            else if(pout>.24f) {
                Line(M(-1.6f,.5f).C(-1.1f,-.46f,1.1f,-.46f,1.6f,.5f),lip,.76f);
                for(int i=-1;i<=1;i+=2) Line(M(2.1f*i,-1.28f).C(1.4f*i,-.5f,1.4f*i,.62f,2.05f*i,1.34f),lip,.71f);
            } else if(bite>.05f) {
                float open=Smooth(bite);
                Oval(0,-.58f,1.38f+open*1.94f,open*2.83f,C(0xD57878),lip,.93f);
                Oval(0,-.58f+1.05f*open,1.18f+open,open*1.48f,C(0xFFB2AF));
            } else if(smile>.08f || wink>.1f) {
                Line(M(-2,-.25f).C(-1.15f,.8f,.67f,.96f,2.38f,-.66f),lip,.72f);
            } else Line(M(-1.2f,.15f).C(-.72f,-.58f,.72f,-.58f,1.2f,.15f),lip,.63f);
            g.Restore(origin);
        }
        public void IconFace(float x,float y,float scale) {
            var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);BeginModel();
            Head(0,0,1,0,0,0,0,0,0,0,false);ReleaseHeadCover();g.Restore(s);
        }
    }
}
