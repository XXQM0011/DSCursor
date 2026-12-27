using System;
using System.Drawing;

namespace DScursor
{
    internal sealed partial class WhalePet
    {
        void CountingBead(float x,float y,Color color) {
            Fill(M(x-4,y).L(x-2.2f,y-2.2f).L(x+2.2f,y-2.2f).L(x+4,y)
                .L(x+2.2f,y+2.2f).L(x-2.2f,y+2.2f).Z(),color,outline,.85f);
            Line(M(x-1.6f,y-.83f).L(x+.45f,y-.83f),A(198,0xFFF9DB),.93f);
        }

        // Each rod has its own beat. The fingertip follows the same travel as the beads.
        void Abacus(float k,float t) {
            var state=g.Save();
            float size=.65f+.35f*k,beat=t*3.6f;
            g.TranslateTransform(0,-13.6f+.55f*Sin(t*5.5f));
            g.ScaleTransform(size,size);
            Grad(Box(-27,-15,54,30,3),C(0xFCA059),C(0xB94C2E),outline,1.85f);
            Fill(Box(-23.4f,-11.9f,46.8f,23.8f,1),C(0x372C48),outline,1.25f);
            for(int i=-1;i<=1;i+=2) {
                Line(M(-21,i*13.4f).L(21,i*13.4f),gold,.94f);
                for(int j=-1;j<=1;j+=2) Oval(i*24.6f,j*12.6f,1.17f,1.17f,C(0xFFF39C),outline,.75f);
            }
            for(int i=-2;i<=2;i++) {
                float x=i*9.2f;
                Line(M(x,-12).L(x,12),C(0xF5DEBB),1.4f);
            }
            Fill(Box(-24,-4.6f,48,2.7f,.8f),C(0xE98A45),outline,.75f);
            Oval(0,-3.25f,.93f,.93f,flour);
            for(int i=-2;i<=2;i++) {
                bool inner=Math.Abs(i)==1;
                float u=(beat+8-(i>0?1:0)-(inner?2:0))%8;
                float travel=Smooth((u-.23f)/.35f)-Smooth((u-4.23f)/.35f);
                if(inner) travel=1-travel;
                if(i==0) travel=1;
                float x=i*9.2f,y=4.9f-4.65f*travel;
                Color beads=i==0?C(0x64DEEA):C(0xFFD460);
                CountingBead(x,-9.45f+2.35f*(1-travel),C(0xFF6560));
                CountingBead(x,y,beads);
                CountingBead(x,y+4.7f,beads);
            }
            for(int side=-1;side<=1;side+=2) {
                float u=(beat+8-(side>0?1:0))%8,phase=u%2;
                bool inner=u%4>=2,up=(u<4)!=inner;
                float reach=Smooth(phase/.24f)*(1-Smooth((phase-.65f)/.42f));
                float x=Mix(30,(inner?9.2f:18.4f)+4.7f,reach);
                float y=Mix(1,4.9f+(up?1:-1)*(3.1f-6.2f*Smooth((phase-.23f)/.35f)),reach);
                Sleeve(side*21,-12,side*x,y,side*10);
                float tap=Smooth((phase-.45f)/.12f)*(1-Smooth((phase-.61f)/.28f));
                if(tap>.02f) {
                    for(int i=0;i<2;i++) {
                        float ax=side*(33+i*2),ay=-9+i*5;
                        Line(M(ax,ay).L(ax+side*tap*5,ay-tap*(6-4*i)),flour,3.3f*tap);
                        Line(M(ax,ay).L(ax+side*tap*5,ay-tap*(6-4*i)),C(0xF69D28),1.8f*tap);
                    }
                }
            }
            g.Restore(state);
        }
    }
}
