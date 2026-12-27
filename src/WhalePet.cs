using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor
{
    internal sealed partial class WhalePet
    {
        // The origin is between the shoes. Tail, hair tips and dress hem trail the stride.
        void Tail(float flick) {
            float a=flick*5,b=flick*2;
            Grad(M(0,1).C(11,3,32,b,36,-12+b).C(28,-14+b,25,-18+a,25,-24+a)
                .C(32,-23+a,38,-24+b,40,-18+b).C(42,-23+b,48,-28+a,55,-31+a)
                .C(56,-22+a,53,-15+b,44,-12+b).C(39,6+b,22,13,0,10).Z(),shadow,hair,outline,1.9f);
            Fill(M(0,5).C(17,13,36,6+b,43,-11+b).C(38,5+b,23,12,0,9).Z(),A(170,0x8D9EDD));
            Fill(M(42,-15+b).C(44,-23+b,50,-26+a,54,-29+a).C(52,-20+a,49,-18+b,42,-15+b).Z(),light);
            Line(M(43,-16+b).C(47,-20+b,48,-20+a,51,-24+a),A(170,0xB2EAFF),1.15f);
            Line(M(29,-20+a).C(32,-20+a,35,-19+b,37,-17+b),light,1.4f);
        }
        void LongHair(float swing,float bend,float drift,float lift) {
            var state=g.Save(); g.TranslateTransform(0,-60); g.ScaleTransform(1,1-bend*.13f);
            using(var flow=new Matrix(1,0,drift*.21f,1-.12f*lift,0,0)) g.MultiplyTransform(flow);
            Grad(M(-28,-7).C(-35,17,-38,38,-24,45).C(-9,56,19,52,27,39).L(28,-7).Z(),hair,shadow,outline,2);
            for(int i=-1;i<=1;i+=2){
                var s=g.Save();g.ScaleTransform(i,1);g.RotateTransform(swing*i);
                Grad(M(11,-6).C(29,-10,32,3,32,11).C(33,19,46,19,44,32)
                    .C(43,38,36,35,39,42).C(42,46,46,44,46,41)
                    .C(48,51,36,53,30,48).C(31,51,32,53,35,53)
                    .C(22,57,16,41,15,33).C(12,21,9,16,11,-6).Z(),shadow,tip,outline,1.85f);
                Grad(M(17,0).C(38,2,24,19,33,27).C(42,35,41,41,38,42)
                    .C(37,39,34,38,31,35).C(32,37,31,42,28,42)
                    .C(28,35,20,35,17,27).Z(),hair,light);
                Line(M(38,43).C(29,37,43,38,28,24),shadow,1.1f);
                Line(M(32,16).C(31,25,44,23,41,31),A(150,0x90C6FE),1.7f);
                Grad(M(17,4).C(16,13,28,15,28,26).C(28,30,33,36,35,31)
                    .C(35,39,25,36,23,32).C(23,38,29,41,28,43)
                    .C(22,42,14,36,15,28).Z(),hair,tip,shadow,1.15f);
                g.Restore(s);
            }
            g.Restore(state);
        }
        void Dress(float sway,float direction) {
            var state=g.Save(); g.RotateTransform(sway);
            Grad(M(-14,-41).L(14,-41).C(16,-26,23,-23,29,-15)
                .C(19,-2,-19,-2,-29,-15).C(-27,-22,-16,-26,-14,-41).Z(),dress,deep,outline,2);
            for(int j=-6;j<=6;j++) {
                float u=j/6f; var hem=g.Save(); g.TranslateTransform(u*27,-9.5f-7*u*u); g.RotateTransform(-u*32);
                Fill(Box(-3.3f,-2,6.6f,5.8f,1.8f),flour,shadow,1.1f);
                Fill(M(-2,2.7f).L(-1,-1).L(-.15f,3).Z(),lace);g.Restore(hem);
            }
            Grad(M(-14,-40).L(14,-40).C(14,-29,23,-27,29,-18).C(21,-6,-20,-6,-29,-18)
                .C(-24,-26,-16,-31,-14,-40).Z(),dress,deep,outline,1.65f);
            Line(M(-26,-19).C(-17,-9,16,-9,26,-19),gold,.9f);
            for(int i=-1;i<=1;i+=2) {
                var st=g.Save(); g.ScaleTransform(i,1);
                Fill(M(7,-40).L(11,-40).L(8,-29).L(4,-29).Z(),flour,lace,1);
                for(int k=0;k<4;k++) Oval(11-k,-38+3*k,2,2,flour,lace,.58f);
                Tie(21,-19,.52f,-14,gold,C(0xAB7955),true);
                g.Restore(st);
            }
            g.TranslateTransform(direction*2.1f,0);
            for(int j=-4;j<=4;j++) Oval(j*3.15f,-15.3f-j*j*.47f,2.6f,2.45f,flour,shadow,.95f);
            Grad(M(-10,-30).L(10,-30).C(21,-11,-20,-11,-10,-30).Z(),lace,flour,C(0x888DAF),1.15f);
            Fill(Box(-11,-31,22,3,1),flour,shadow,.9f);
            Fill(M(-4,-20).C(-6,-25,0,-26,2,-22).C(4,-20,4,-22,4,-23)
                .L(3,-24).C(4,-24,5,-24,5,-23).L(6.5f,-24).C(6,-20,2,-17,-4,-20).Z(),hair);
            Oval(-2.6f,-22,.6f,.6f,flour);
            Line(M(-1,-25).C(-1,-26,-.6f,-27,.4f,-27),light,.95f);
            Line(M(-2,-25).L(-3,-26),light,.93f);
            Tie(0,-37,.98f,0,hair,deep,true);
            g.Restore(state);
        }
        void Leg(float x,float y,float ang) {
            var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(ang);
            Fill(Box(-4,-11,8,11,3),flour,outline,1.5f);
            Grad(M(-5,-3).C(-5,-8,6,-9,6,-3).C(8,4,-7,4,-5,-3).Z(),hair,deep,outline,1.7f);
            Oval(1,-5.1f,2.4f,1.15f,lace);g.Restore(s);
        }
        void Sleeve(float ax,float ay,float tx,float ty,float elbow) {
            float mid=(ax+tx)/2+elbow, my=(ay+ty)/2+3;
            Line(M(ax,ay).C(mid,my,mid,my,tx,ty),outline,13);
            Line(M(ax,ay).C(mid,my,mid,my,tx,ty),dress,10.2f);
            float dx=tx-mid,dy=ty-my;
            var s=g.Save();g.TranslateTransform(tx,ty);g.RotateTransform((float)(Math.Atan2(dy,dx)*180/Math.PI));
            Line(M(-6,-4.8f).L(-6,4.8f),gold,.88f);
            Fill(Box(-4,-5.6f,4,11.2f,1.5f),flour,shadow,1.2f);
            Oval(.5f,0,4.2f,4.1f,skin,outline,1.45f); Line(M(1.8f,-2).L(2.1f,-.8f),blush,.92f);
            g.Restore(s);
        }
        void Eat(float eat,float wave,float phase,int item,float lean) {
            float present=Smooth((eat-.22f)/.60f);
            float bx=5*lean*present,by=-15-3*present-4*eat-wave*1.5f;
            if(item==2) by+=5;
            var s=g.Save(); g.TranslateTransform(bx,by);g.RotateTransform(3*lean);
            if(item==0 || item==1) {
                float fullness=item==1?0:1-eat*.61f*phase;
                if(present>.02f) ToyArt.Bowl(g,0,0,49*present,fullness);
                for(int i=-1;i<=1;i+=2){
                    float scoop=item==1?0:Math.Max(wave*i,0)*eat;
                    float handX=i*(Mix(10,21,present)-scoop*12),handY=2-scoop*10;
                    Sleeve(16*i-bx,-30-by,handX,handY,i*6);
                }
                if(eat>.5f && item!=1) for(int i=0;i<4;i++) {
                    float k=(phase*3+i*.25f)%1;
                    float dx=(i%2==0?1:-1)*(6+18*k), dy=-6-14*Sin(k*Math.PI);
                    Oval(dx,dy,1.6f,.98f,flour,shadow,.55f);
                }
            } else if(item==5) {
                for(int i=-1;i<=1;i+=2){
                    float px=i*18, py=-9+4*wave*i;
                    Sleeve(i*14-bx,-31-by,px,py,i*6);
                    Fill(M(px-2,py).L(px+i*32,py+44).L(px+i*60,py+27).L(px+3,py-2).Z(),A(86,0xFFF5A6));
                    Oval(px,py,6.6f,6.6f,deep,outline,1.2f);
                    Oval(px,py,5,5,C(0xFFDF8E));Oval(px,py,3.5f,3.5f,flour);
                }
            } else {
                if(present>.02f) ToyArt.Draw(g,item,0,-1,(30+eat*2)*present,wave*7);
                for(int i=-1;i<=1;i+=2) Sleeve(15*i-bx,-31-by,14*i,0,i*6);
            }
            g.Restore(s);
        }
        void Coin(float t,float k,float sit) {
            // A short catch with the palm down, then the coin follows a parabolic arc.
            float u=(t*1.04f)%1,flight=Clamp((u-.13f)/.79f,0,1),arc=4*flight*(1-flight);
            float hand=-26+sit*6-4*Sin(Math.PI*2*(u-.1f));
            Sleeve(-14,-30+sit*3,-18,-19+sit*4,-4);
            Sleeve(14,-29+sit*3,27+3*arc,hand,3);
            var s=g.Save();g.TranslateTransform(27+18*arc,hand-13-48*arc*k);
            g.RotateTransform(-30+flight*360);g.ScaleTransform(.22f+.78f*Math.Abs(Cos(flight*4*Math.PI)),1);
            ToyArt.Draw(g,4,0,0,21,0);g.Restore(s);
            if(arc>.68f) {
                float z=4*Smooth((arc-.68f)/.32f);
                Fill(M(57,-90-z).L(58,-91).L(57+z,-90).L(58,-89).L(57,-90+z)
                    .L(56,-89).L(57-z,-90).L(56,-91).Z(),C(0xFFEC76),C(0xA85B1A),.85f);
            }
        }
        void Pillow(float lie,float time) {
            float breath=Sin(time*2.4f), x=4+19*lie,y=-21+11*lie+breath;
            Sleeve(-14+lie*6,-28+lie*12,x-12,y+4,-5);
            Sleeve(17+lie*14,-28+lie*12,x+4,y+6,5);
            var s=g.Save(); g.TranslateTransform(x,y);g.ScaleTransform(1+.19f*lie,1-.35f*lie-.03f*breath);
            ToyArt.Draw(g,3,0,0,45,-3+3*breath);g.Restore(s);
            for(int i=-1;i<=1;i+=2) {
                float px=x+(i<0?-13:4),py=y+8-lie;
                Oval(px,py,5.8f,5.3f,dress,outline,1.6f);
                Oval(px+i*1.5f,py+.6f,4.1f,3.7f,skin,outline,1.3f);
                Line(M(px+i*2,py-2).L(px+i*2.3f,py-.65f),blush,1);
            }
        }
        void Yawn(float amount,float t) {
            float wipe=Smooth((amount-.38f)/.45f);
            Sleeve(-13,-28,-17+wipe*(8+2*Sin(12*t)),-14-32*wipe,-6);
            Sleeve(15,-29,15-6*amount,-20-15*amount+Sin(5*t)*2,6);
            if(amount>.55f) {
                var s=g.Save();g.TranslateTransform(-15,-42+2*Sin(6*t));
                Fill(M(0,-3).C(-2,-.5f,-3,2,0,2.4f).C(3,2,2,-.5f,0,-3).Z(),C(0xA4E7FF),shadow,.8f);g.Restore(s);
            }
        }
        void Stretch(float k,float t) {
            for(int i=-1;i<=1;i+=2) {
                float x=i*(18+18*k), y=-21-38*k+i*1.5f*Sin(t*7);
                Sleeve(16*i,-31,x,y,7*i);
                if(k>.68f) for(int j=0;j<2;j++) {
                    Line(M(x+i*(6+j*3),y-8+j*6).L(x+i*(10+j*4),y-13+j*10),flour,3.4f);
                    Line(M(x+i*(6+j*3),y-8+j*6).L(x+i*(10+j*4),y-13+j*10),C(0xF3A33E),1.75f);
                }
            }
        }
        void HugTail(float k) {
            var state=g.Save();g.TranslateTransform(0,-7);g.RotateTransform(7*k);
            Grad(M(-5,0).C(-12,-13,-1,-24,-7,-27).C(-13,-30,-17,-33,-17,-41)
                .C(-9,-41,-3,-36,0,-32).C(4,-38,8,-40,16,-41)
                .C(16,-34,11,-30,5,-27).C(-3,-22,21,-7,5,1).Z(),shadow,hair,outline,2);
            Fill(M(-6,-15).C(-4,-9,3,-4,8,-5).C(8,4,-9,3,-6,-15).Z(),light);
            g.Restore(state);
            for(int i=-1;i<=1;i+=2) Sleeve(i*14,-31,i*5,-28+2*k,i*6);
        }
        void Flair(Pose p,float x,float y,bool sleeping) {
            if(sleeping) {
                for(int i=0;i<3;i++) {
                    float k=(p.Time*.52f+i/3f)%1,dx=x+22+14*k,dy=y-32-28*k,w=2.3f+3*k;
                    for(int j=0;j<2;j++) Line(M(dx-w,dy-w).L(dx+w,dy-w).L(dx-w,dy+w).L(dx+w,dy+w),
                        A((int)(255*Sin(Math.PI*k)),j==0?0xFFFFFF:0x344574),j==0?4:2);
                }
            } else if(p.Hug>.05f || p.Affection>.05f) {
                var s=g.Save();g.TranslateTransform(x+35,y-30+3*Sin(p.Time*5));
                float k=Math.Max(p.Hug,p.Affection);g.ScaleTransform(k,k);
                Fill(M(0,7).C(-23,-8,-4,-13,0,-5).C(4,-13,23,-8,0,7).Z(),C(0xFF658D),flour,2);
                g.Restore(s);
            } else if(p.Scowl>.1f || p.Puff>.15f) {
                var s=g.Save();g.TranslateTransform(x-37,y-23);g.RotateTransform(Sin(p.Time*19)*8);
                for(int i=0;i<4;i++) {
                    Line(M(2,-7).C(2,-3,3,-2,7,-2),flour,4.7f);
                    Line(M(2,-7).C(2,-3,3,-2,7,-2),C(0xED5366),2.5f);
                    g.RotateTransform(90);
                }
                g.Restore(s);
            } else if(p.Dizzy>.04f) {
                for(int j=0;j<3;j++) {
                    float angle=p.Time*6+j*2.094f,dx=x+36*Cos(angle),dy=y-38+8*Sin(angle),r=6*p.Dizzy;
                    Fill(M(dx,dy-r).L(dx+2,dy-1.5f).L(dx+r,dy).L(dx+2,dy+1.5f).L(dx,dy+r)
                        .L(dx-2,dy+1.5f).L(dx-r,dy).L(dx-2,dy-1.5f).Z(),C(0xFFE775),outline,1.1f);
                }
            }
        }
        void Peek(float k,float t) {
            float x=5*Sin(t*4.2f)*k, y=-19-13*k+1.5f*Sin(t*6);
            ToyArt.Bowl(g,x,y,63,0);
            for(int i=-1;i<=1;i+=2) Sleeve(15*i,-31,x+i*25,y-2,7*i);
        }
        void MotionMarks(Pose p,float hx,float hy) {
            if(p.Startle>.1f) {
                var s=g.Save(); g.TranslateTransform(hx-42,hy-25); g.RotateTransform(-19);
                g.ScaleTransform(p.Startle,p.Startle);
                Fill(M(-3,-9).C(-4,-14,4,-14,3,-9).L(1.5f,1).L(-1.5f,1).Z(),C(0xFFE773),outline,1.8f);
                Oval(0,6,2.3f,2.3f,C(0xFFE773),outline,1.6f);g.Restore(s);
            }
            if(p.BusySpin>.1f) {
                var s=g.Save(); g.TranslateTransform(0,-52);g.RotateTransform(p.Time*265%360);
                for(int i=0;i<3;i++) {
                    int a=(int)(p.BusySpin*222);
                    Line(M(-64,-1).C(-65,-20,-52,-43,-30,-55),A(a,0xFFFFFF),4.1f);
                    Line(M(-64,-1).C(-65,-20,-52,-43,-30,-55),A(a,0x57BCFB),2);
                    Oval(-22,-59,3.6f,3.6f,A(a,0x90E1FF),A(a,0xFFFFFF),1.5f);
                    g.RotateTransform(120);
                }
                g.Restore(s);
            }
        }
        public void Draw(Pose p,float x,float y,float scale) {
            var root=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
            float t=p.Time,sway=Sin(3.1f*t),run=p.Run,dir=p.HeadSide,sit=p.Sit,lie=p.Lie,grip=p.Grip;
            float lead=p.Side-dir,lag=dir-p.BodySide,pivot=1-.62f*p.Turn;
            float swim=p.Glide*pivot*(1-sit)*(1-grip);
            float walk=p.Walk*pivot*(1-.66f*swim),step=Sin(p.Stride)*walk;
            float beat=Sin(p.Stride-.52f)*walk,arc=Sin(p.Stride-.95f)*swim;
            float wind=Clamp(.67f*p.Wind+.33f*p.Trail-1.35f*lag,-1,1);
            float fin=Clamp(p.FinLift+.26f*beat+.13f*sway+.55f*p.Startle,-1,1);
            float rise=walk*(1-Cos(2*p.Stride-.26f))*(.86f+run*1.15f)+p.Turn*1.45f+swim*6+arc*2.1f;
            float lift=rise+p.Hop*9+10*Math.Abs(Sin(p.Roll*Math.PI/180))+p.Startle*15+p.BusySpin*5;
            float hand=p.ReachSide??p.BodySide;
            float gaze=lead*4.5f+(hand-dir)*grip+(p.LookX-p.Side)*p.Walk*.76f;
            float cheer=p.Hug,scowl=Math.Max(p.Scowl,p.Puff),meal=p.Meal;
            float bob=Sin(t*12.6f),phase=(t*.65f)%1,angle=beat*2.8f+1.66f*sway+arc*2.1f;
            float looking=Clamp(1.5f*Sin(t*1.6f),-1,1)*p.Wonder;
            float nod=p.Pencil*Sin(t*7)+p.Working*Sin(t*5.5f)+p.Counting*Sin(t*10);
            float droop=p.Doze*(.5f+.5f*Sin(t*2.6f));
            float lean=Clamp(dir*(.63f+.31f*p.Walk-.63f*p.Wonder+.37f*p.Curious-.63f*p.Working)+looking-1.4f*p.Peek*Sin(t*4.2f),-1,1);
            float wink=p.Wink*(1-p.Startle)*(1-p.Oops)*(1-p.Dizzy)*(1-p.Grip);
            float squeeze=wink*Smooth((p.WinkPhase-.10f)/.11f)*Smooth((.76f-p.WinkPhase)/.19f);
            bool gesture=wink>.025f || p.Puff>.15f || p.Oops>.12f || p.Surrender>.12f || p.Peek>.12f || p.Working>.12f || p.Pencil>.12f ||
                p.Shy>.12f || p.Doze>.12f || p.Startle>.15f || p.BusySpin>.12f;
            bool special=gesture || p.Curious>.12f || p.Wonder>.12f;
            float hold=Math.Max(meal,sit*(1-p.Rest))*(1-lie)*(1-scowl)*(1-cheer)*(1-p.Helmet)*(1-grip)*(1-p.Yawn)*(1-p.Stretch);
            if(special && meal<.1f) hold=0;
            float cuddling=p.Item==3?hold:0;
            bool eating=hold>.22f && (p.Item==0 || p.Item==2);
            float bite=eating?(1+bob)*.5f*hold:0;
            float hx=dir*(3.4f+run*2.5f+grip*4+swim*1.7f-p.Brake*2)+lead*3+lie*10+cheer*sway*3;
            float hy=-63+sit*8+lie*12+grip*7+hold*2+6*bite+1.2f*sway+.64f*beat+.45f*arc+p.Brake*2.1f-4*p.Yawn-3*p.Stretch;
            float tilt=angle+dir*(4*grip+run*4+swim*3+5*p.Pitch-6*p.Brake+3*p.LookY)+lead*7+lie*19+cheer*6*sway+5*scowl-9*p.Yawn+8*cuddling*sway;
            hx+=dir*p.Curious*(6+1.5f*sway)+4*looking+p.Peek*(8*Sin(t*4.2f)-3)+3*p.Surrender*bob;
            hy+=4*droop+p.Pencil*3+2*nod+p.Peek*(8+5*Sin(t*6))+3*p.Oops-3*p.Curious;
            tilt+=dir*8*p.Curious+7*looking+3*nod+12*droop+5*p.Peek*sway+5*p.Surrender*bob-8*p.Oops;
            tilt-=wink*9; hy-=wink*(2+Sin(4*Math.PI*p.WinkPhase));
            lean*=1-.68f*wink;
            float flat=Smooth((lie-.15f)/.85f);
            hx+=flat*13+p.Puff*2*Sin(t*29);hy+=flat*6+p.Puff*4;tilt+=flat*22+p.Shrug*16;
            float eyelid=Smooth(1-Math.Abs(t%3.7f-3.45f)*9);
            eyelid=Math.Max(eyelid,Smooth((bite-.34f)/.4f));
            float smile=Math.Max(Math.Max(cheer,cuddling),Math.Max(Math.Max(p.Shy,p.Stretch),special?0:p.Wave));
            if(p.Item==1) eyelid=Math.Max(eyelid,.23f*hold);
            eyelid=Math.Max(eyelid,1.3f*Smooth((smile-.21f)/.54f));
            eyelid=Mix(eyelid,.32f+.22f*Sin(6*t),Smooth(p.Peek));
            eyelid=Mix(eyelid,1,Smooth(Math.Max(lie,Math.Max(p.Yawn,p.Doze))*1.65f));
            eyelid*=1-Smooth(p.Startle*2.5f);
            float shade=1-.29f*Smooth(lift/14);
            Oval(0,0,(34+lie*10)*shade,5.6f*shade,A((int)(48*shade),0x13284E));
            Oval(0,-1,(25+lie*8)*shade,3.1f*shade,A((int)(40*shade),0x1E2750));
            SeaFoam(p,swim);
            var spin=g.Save();g.TranslateTransform(0,-52-lift);g.RotateTransform(p.Roll+p.SpinAngle);g.TranslateTransform(0,52);
            var body=g.Save();g.TranslateTransform(-10*lie-flat*2,6*sit-lie*3.5f);g.ScaleTransform(1,1-.26f*lie-.17f*flat);
            SweepingTail(p,step);
            LongHair(angle+step*1.8f+lag*12,lie,Clamp(.67f*p.Trail+.33f*wind,-1,1),swim);
            if(flat>.1f) {
                // Let the heavy waves rest across the dress as she rolls onto her side.
                var loose=g.Save();g.TranslateTransform(0,-25);g.ScaleTransform(flat,flat);
                Grad(M(29,-29).C(10,-37,-8,-39,-21,-42).C(-33,-45,-39,-39,-44,-34)
                    .C(-37,-35,-32,-34,-31,-31).C(-44,-28,-39,-5,-52,-5)
                    .C(-38,6,-29,-17,-13,-8).C(-4,-3,13,-13,29,-29).Z(),hair,tip,outline,1.9f);
                Line(M(-28,-26).C(-21,-38,-5,-19,7,-28),A(130,0xAFDCFF),2.2f);
                g.Restore(loose);
            }
            g.Restore(body);
            Shoes(p,walk,swim,rise,flat);
            var skirt=g.Save();g.TranslateTransform(-10*lie-flat*2,6*sit-lie*3.5f);g.ScaleTransform(1,1-.26f*lie-.17f*flat);
            Dress(angle*.55f+p.BodySide*2.5f-lag*9+wind*3.5f,p.BodySide*(1-lie));g.Restore(skirt);
            // Reveal the toes gradually over the hem as the knees fold.
            float seated=Smooth((sit-.19f)/.75f)*(1-Smooth(flat/.49f));
            if(seated>.01f) {
                var toes=g.Save();
                g.SetClip(new RectangleF(-62,2-19*seated,124,22),CombineMode.Intersect);
                Shoes(p,walk,swim,rise,flat);g.Restore(toes);
            }
            bool resting=lie>.22f,stretch=p.Stretch>.15f,yawn=p.Yawn>.2f;
            bool free=!gesture && !resting && !stretch && !yawn && hold<=.22f && cheer<=.22f && scowl<=.22f && grip<=.16f && p.Helmet<=.22f;
            float greeting=free && !special && p.Dizzy<.05f && p.Roll==0?p.Wave:0;
            if(free) Paddle(p,step,swim,greeting,false);
            float mouth=Math.Max(Math.Max(bite,p.Yawn),Math.Max(p.Helmet,.5f*grip));
            mouth=Math.Max(mouth,Math.Max(p.Startle,p.Surrender*.8f));
            if(p.Puff>.15f) Puffer(p.Puff,t);
            Head(hx,hy,1.035f+.105f*p.Puff,tilt,lean*(1-scowl),p.LookY*.45f+.6f*bite-p.Yawn*.9f+droop*.65f+.38f*p.Pencil-.5f*p.Startle,
                eyelid,scowl,mouth,step*dir+sway*.5f+lag*2,p.Dizzy>.2f || (p.Surrender>.4f && p.Puff<=.15f) || p.BusySpin>.35f,p.Oops,p.Curious,t*1.75f,gaze,wind,fin,squeeze);
            if(p.Helmet>.1f && p.Oops<.1f) {
                var hat=g.Save();g.TranslateTransform(hx,hy-25-9*(1-p.Helmet));g.RotateTransform(tilt+180+Sin(t*8)*3);
                ToyArt.Bowl(g,0,0,61*Smooth(p.Helmet/.82f),0);g.Restore(hat);
            }
            if(resting) Pillow(lie,t);
            else if(grip>.16f) {
                float extend=Smooth((grip-.16f)/.84f),reach=hand*27;
                for(int i=-1;i<=1;i+=2) Sleeve(14*i,-29,Mix(i*20,reach+i*9,extend),-19-4*i*hand*extend,i*5);
            } else if(p.Shrug>.25f) Shrug(p.Shrug,t);
            else if(p.Oops>.12f) Oops(p.Oops,t);
            else if(p.Puff>.15f) { /* Puffer already drew both sleeves. */ }
            else if(p.Surrender>.12f) Surrender(p.Surrender,t);
            else if(p.Peek>.12f) Peek(p.Peek,t);
            else if(p.Startle>.15f) Stretch(p.Startle,t);
            else if(wink>.025f) FingerHeart(wink,p.WinkPhase,hx,hy);
            else if(p.Working>.12f && p.Counting>.42f) Abacus(p.Counting,t);
            else if(p.Working>.12f) Working(p.Working,t);
            else if(p.Shy>.12f) Shy(p.Shy,t);
            else if(p.Pencil>.12f) Pencil(p.Pencil,t);
            else if(p.Doze>.12f || p.BusySpin>.12f) {
                for(int i=-1;i<=1;i+=2) Sleeve(i*14,-28,i*(6+23*p.BusySpin),-14-14*p.BusySpin,i*6);
            } else if(stretch) Stretch(p.Stretch,t);
            else if(yawn) Yawn(p.Yawn,t);
            else if(cheer>.22f) HugTail(sway);
            else if(scowl>.22f) {
                Sleeve(-15,-30,10,-31,-8);Sleeve(15,-30,-10,-31,8);
            } else if(hold>.22f && p.Item==3) Pillow(0,t);
            else if(hold>.22f && p.Item==4) Coin(t,hold,sit);
            else if(hold>.22f) Eat(hold,bob,phase,p.Item,lean);
            else if(p.Helmet>.22f) {
                Sleeve(-14,-30,-11,-31,-8);Sleeve(14,-30,11,-31,8);
            } else if(greeting>.01f) Paddle(p,step,swim,greeting,true);
            if(p.Curious>.04f) Curious(hx,hy,p.Curious,t);
            if(p.Bubble>.04f) Bubbles(hx,hy,p.Bubble,t);
            MotionMarks(p,hx,hy);
            g.Restore(spin);
            Flair(p,hx,hy-lift,p.Sleep>.3f);
            g.Restore(root);
        }
    }
}
