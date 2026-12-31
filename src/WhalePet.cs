using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor
{
    internal sealed partial class WhalePet
    {
        Pose pose;
        void Locks(float swing,float bend,float drift,float lift,float yaw) {
            // Single set of long locks throughout the turn. Their roots move
            // with the nape, while the tips swing in the direction of travel.
            float depth=Sin(yaw*Math.PI*.5),side=Math.Abs(depth);
            var s=g.Save();g.TranslateTransform(-depth*33*Unit,-63);
            float width=1-.31f*side;
            using(var flow=new Matrix(width,0,drift*.134f-depth*67/253,1-.10f*lift-.1f*bend,0,0))g.MultiplyTransform(flow);
            Grad(M(-22,-3).C(-26,13,-26,30,-15,36).L(15,36).C(26,29,26,10,22,-3).Z(),shadow,hair);
            for(int i=-1;i<=1;i+=2) {
                float angle=swing+i*(.5f+1.3f*Sin(swing*.32f));
                PartAt(Model.hair,-i*.55f,0,angle,i,1);
            }
            g.Restore(s);
        }
        void Leg(float x,float y,float ang,int side,int profile,float yaw=0) {
            var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(ang);
            Fill(Box(-4.2f,-13,8.4f,10,2.4f),skin,outline,.82f);
            Fill(Box(-4.18f,-9,8.36f,8,1.45f),flour,outline,.74f);
            if(yaw!=0) {
                float depth=Sin(yaw*Math.PI/180),q=Smooth(Math.Abs(depth));
                float rear=Smooth((-Cos(yaw*Math.PI/180)+.28f)/.56f);
                PartAt(Model.shoe,depth*.74f,.8f,0,-side*(1-.18f*q),1);
                if(rear>0) PartAt(Model.backFoot,depth*.74f,.8f,0,side,1,rear);
                PartAt(Model.sideFoot,depth*.74f,.8f,0,-Math.Sign(depth),1,q);
            }
            else if(profile!=0) PartAt(Model.sideFoot,0,.8f,0,-profile,1);
            else PartAt(Model.shoe,0,.8f,0,-side,1);
            g.Restore(s);
        }
        // The shoulder seams in the front view are at (186,416) and (330,416).
        // Store them once in device space. Hands may be drawn inside a rotating
        // bowl or a scaled abacus, but both sleeves stay attached to the bodice.
        readonly PointF[] shoulders=new PointF[2], elbows=new PointF[2], joint=new PointF[1], elbowPoint=new PointF[1];
        void BindShoulders(float yaw) {
            float c=Cos(yaw*Math.PI*.5),span=11.15f*c,across=Math.Abs(c);
            shoulders[0]=new PointF(-span,-43.1f);
            shoulders[1]=new PointF(span,-43.1f);
            // Each sleeve bends at an elbow that rests slightly outside and
            // below the shoulder. In profile the elbow drops straight down.
            float flare=7.1f*c,drop=6.3f+1.4f*(1-across);
            elbows[0]=new PointF(-span-flare,-43.1f+drop);
            elbows[1]=new PointF(span+flare,-43.1f+drop);
            g.TransformPoints(CoordinateSpace.Device,CoordinateSpace.World,shoulders);
            g.TransformPoints(CoordinateSpace.Device,CoordinateSpace.World,elbows);
        }
        void Arm(int side,float tx,float ty,float elbow) {
            int index=side<0?0:1;
            joint[0]=shoulders[index]; elbowPoint[0]=elbows[index];
            g.TransformPoints(CoordinateSpace.World,CoordinateSpace.Device,joint);
            g.TransformPoints(CoordinateSpace.World,CoordinateSpace.Device,elbowPoint);
            float ax=joint[0].X,ay=joint[0].Y,ex=elbowPoint[0].X,ey=elbowPoint[0].Y;
            // Ease each hand toward the gesture target with a critically damped
            // spring. Repeated calls inside one frame (a waving wrist that is
            // split into layers) share the same eased position.
            if(pose!=null) {
                int k=side<0?0:1;
                float dt=pose.Time-pose.ArmTime[k];
                if(!pose.ArmSet[k] || dt<0) {
                    pose.ArmX[k]=tx;pose.ArmY[k]=ty;pose.ArmVX[k]=0;pose.ArmVY[k]=0;
                } else if(dt>0) {
                    const float w=40f,maxSpeed=300f;
                    float e=(float)Math.Exp(-w*dt),oldX=pose.ArmX[k],oldY=pose.ArmY[k];
                    float ox=oldX-tx,oy=oldY-ty;
                    float cx=pose.ArmVX[k]+w*ox,cy=pose.ArmVY[k]+w*oy;
                    float nx=tx+(ox+cx*dt)*e,ny=ty+(oy+cy*dt)*e;
                    float vx=(pose.ArmVX[k]-w*cx*dt)*e,vy=(pose.ArmVY[k]-w*cy*dt)*e;
                    float move=(float)Math.Sqrt((nx-oldX)*(nx-oldX)+(ny-oldY)*(ny-oldY)),limit=maxSpeed*dt;
                    if(move>limit && move>0) {
                        // Long reach-overs are capped so a whole-arm swing stays readable.
                        float f=limit/move;
                        nx=oldX+(nx-oldX)*f;ny=oldY+(ny-oldY)*f;vx=(nx-oldX)/dt;vy=(ny-oldY)/dt;
                    }
                    pose.ArmX[k]=nx;pose.ArmY[k]=ny;pose.ArmVX[k]=vx;pose.ArmVY[k]=vy;
                }
                pose.ArmTime[k]=pose.Time;pose.ArmSet[k]=true;
                tx=pose.ArmX[k];ty=pose.ArmY[k];
            }
            // Raised poses flare the elbow a little more; relaxed poses let it rest.
            float flare=(elbow-side*5.5f)*side*.32f;
            ex+=(ex-ax)*flare/Math.Max(1f,(float)Math.Sqrt((ex-ax)*(ex-ax)+(ey-ay)*(ey-ay)));
            float dx=tx-ex,dy=ty-ey,len=(float)Math.Sqrt(dx*dx+dy*dy);
            if(len<.01f) { dx=tx-ax; dy=ty-ay; len=(float)Math.Sqrt(dx*dx+dy*dy); if(len<.01f) len=1; }
            float ux=dx/len,uy=dy/len;
            float wx=tx-3.65f*ux,wy=ty-3.65f*uy;
            float angle=(float)(Math.Atan2(dy,dx)*180/Math.PI)-90;
            BentSleeve(ax,ay,ex,ey,wx,wy);
            PartAt(Model.cuff,tx,ty,angle,side,1);
        }
        // A sleeve leaves the shoulder toward the elbow and arrives at the cuff
        // along the forearm. The curve rounds the elbow, and the cloth tapers
        // from the shoulder to the wrist instead of keeping one tube width.
        void BentSleeve(float ax,float ay,float ex,float ey,float wx,float wy) {
            const float rs=4.75f,rw=3.95f,rim=.62f;
            const int n=18;
            float c1x=ax+(ex-ax)*.55f,c1y=ay+(ey-ay)*.55f;
            float c2x=wx+(ex-wx)*.55f,c2y=wy+(ey-wy)*.55f;
            PointF[] left=new PointF[n+1],right=new PointF[n+1],innerL=new PointF[n+1],innerR=new PointF[n+1];
            float endRadius=rw;
            for(int i=0;i<=n;i++) {
                float t=i/(float)n,u=1-t;
                float x=u*u*u*ax+3*u*u*t*c1x+3*u*t*t*c2x+t*t*t*wx;
                float y=u*u*u*ay+3*u*u*t*c1y+3*u*t*t*c2y+t*t*t*wy;
                float dx=3*u*u*(c1x-ax)+6*u*t*(c2x-c1x)+3*t*t*(wx-c2x);
                float dy=3*u*u*(c1y-ay)+6*u*t*(c2y-c1y)+3*t*t*(wy-c2y);
                float len=(float)Math.Sqrt(dx*dx+dy*dy);
                if(len<.0001f) { dx=1;dy=0;len=1; }
                float nx=-dy/len,ny=dx/len;
                float r=rs+(rw-rs)*t+.22f*Sin(t*Math.PI),ri=r-rim;
                left[i]=new PointF(x+nx*r,y+ny*r); right[i]=new PointF(x-nx*r,y-ny*r);
                innerL[i]=new PointF(x+nx*ri,y+ny*ri); innerR[i]=new PointF(x-nx*ri,y-ny*ri);
                if(i==n) endRadius=r;
            }
            var behind=g.Save(); ExcludeHead();
            FillRibbon(left,right,outline,ax,ay,rs,wx,wy,endRadius);
            FillRibbon(innerL,innerR,dress,ax,ay,rs-rim,wx,wy,endRadius-rim);
            Line(M(ax-1,ay).C(c1x-1,c1y,c2x-1,c2y,wx-1,wy),A(125,0x424980),3.3f);
            g.Restore(behind);
        }
        void FillRibbon(PointF[] left,PointF[] right,Color color,float ax,float ay,float r0,float wx,float wy,float rw) {
            int n=left.Length-1;
            PointF[] outline=new PointF[n*2+2];
            for(int i=0;i<=n;i++) { outline[i]=left[i]; outline[n*2+1-i]=right[i]; }
            using(var path=new GraphicsPath()) using(var brush=new SolidBrush(Visible(color))) {
                path.FillMode=FillMode.Winding;
                path.AddPolygon(outline);
                g.FillPath(brush,path);
                g.FillEllipse(brush,ax-r0,ay-r0,r0*2,r0*2);
                g.FillEllipse(brush,wx-rw,wy-rw,rw*2,rw*2);
            }
        }
        void Sleeve(float ax,float ay,float mid,float my,float tx,float ty,int side) {
            float angle=(float)(Math.Atan2(ty-my,tx-mid)*180/Math.PI)-90;
            float endX=tx+3.65f*Sin(angle*Math.PI/180),endY=ty-3.65f*Cos(angle*Math.PI/180);
            var behind=g.Save(); ExcludeHead();
            Line(M(ax,ay).C(mid,my,mid,my,endX,endY),outline,9.4f);
            Line(M(ax,ay).C(mid,my,mid,my,endX,endY),dress,8.14f);
            Line(M(ax-1,ay).C(mid-1,my,mid-1,my,endX-1,endY),A(125,0x424980),3.7f);
            g.Restore(behind);
            PartAt(Model.cuff,tx,ty,angle,side,1);
        }
        void Clench(float amount,float t,float x,float y,bool excited) {
            float k=Smooth(amount);
            for(int i=-1;i<=1;i+=2) {
                float up=(excited?2.05f:1.1f)*Sin(t*(excited?11:24)+i*.2f);
                float px=Mix(19*i,x*.65f+i*(8+.65f*up),k);
                float py=Mix(-27,y+22.3f+up,k);
                Arm(i,px,py,i*6.4f);
            }
        }
        void Think(float amount,float x,float y,float side) {
            float k=Smooth(amount);
            Arm(1,Mix(19,-1,k),Mix(-26,-32,k),8);
            float px=Mix(-19,x-6+side,k),py=Mix(-26,y+19.2f,k);
            Arm(-1,px,py,-9);
            if(k<.05f) return;
            var s=g.Save();g.TranslateTransform(px,py);g.ScaleTransform(k,k);
            Line(M(-1.45f,0).L(-2.7f,-4.25f),outline,3.45f);
            Line(M(.4f,-1).L(4.7f,-3.05f),outline,3.45f);
            Line(M(-1.45f,0).L(-2.7f,-4.25f),skin,2.1f);
            Line(M(.4f,-1).L(4.7f,-3.05f),skin,2.1f);
            Oval(0,0,2.22f,1.4f,skin);g.Restore(s);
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
                    Arm(i,handX,handY,i*6);
                }
                if(eat>.5f && item!=1) for(int i=0;i<4;i++) {
                    float k=(phase*3+i*.25f)%1;
                    float dx=(i%2==0?1:-1)*(6+18*k), dy=-6-14*Sin(k*Math.PI);
                    Oval(dx,dy,1.6f,.98f,flour,shadow,.55f);
                }
            } else if(item==5) {
                for(int i=-1;i<=1;i+=2){
                    float px=i*18, py=-9+4*wave*i;
                    Arm(i,px,py,i*6);
                    Fill(M(px-2,py).L(px+i*32,py+44).L(px+i*60,py+27).L(px+3,py-2).Z(),A(86,0xFFF5A6));
                    Oval(px,py,6.6f,6.6f,deep,outline,1.2f);
                    Oval(px,py,5,5,C(0xFFDF8E));Oval(px,py,3.5f,3.5f,flour);
                }
            } else {
                if(present>.02f) ToyArt.Draw(g,item,0,-1,(30+eat*2)*present,wave*7);
                for(int i=-1;i<=1;i+=2) Arm(i,14*i,0,i*6);
            }
            g.Restore(s);
        }
        void Coin(float t,float k,float sit) {
            // A short catch with the palm down, then the coin follows a parabolic arc.
            float u=(t*1.04f)%1,flight=Clamp((u-.13f)/.79f,0,1),arc=4*flight*(1-flight);
            float hand=-26+sit*6-4*Sin(Math.PI*2*(u-.1f));
            Arm(-1,-18,-19+sit*4,-4);
            Arm(1,27+3*arc,hand,3);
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
            Arm(-1,x-12,y+4,-5);
            Arm(1,x+4,y+6,5);
            var s=g.Save(); g.TranslateTransform(x,y);g.ScaleTransform(1+.19f*lie,1-.35f*lie-.03f*breath);
            ToyArt.Draw(g,3,0,0,45,-3+3*breath);g.Restore(s);
            for(int i=-1;i<=1;i+=2) {
                float px=x+(i<0?-13:4),py=y+8-lie;
                PartAt(Model.cuff,px,py,i*13,i,1);
            }
        }
        void Yawn(float amount,float t) {
            float wipe=Smooth((amount-.38f)/.45f);
            Arm(-1,-17+wipe*(8+2*Sin(12*t)),-14-32*wipe,-6);
            Arm(1,15-6*amount,-20-15*amount+Sin(5*t)*2,6);
            if(amount>.55f) {
                var s=g.Save();g.TranslateTransform(-15,-42+2*Sin(6*t));
                Fill(M(0,-3).C(-2,-.5f,-3,2,0,2.4f).C(3,2,2,-.5f,0,-3).Z(),C(0xA4E7FF),shadow,.8f);g.Restore(s);
            }
        }
        void Stretch(float k,float t) {
            for(int i=-1;i<=1;i+=2) {
                // Lead with the elbow. The wrist travels on an arc from the hip
                // past the shoulder to the outside of the cheek, then settles.
                float lift=Smooth(k),arc=Sin(lift*Math.PI);
                float x=i*(19+6*lift+7*arc),y=-27-32*lift+i*1.1f*Sin(t*7)*k;
                Arm(i,x,y,i*(5+6*lift));
                if(k>.68f) for(int j=0;j<2;j++) {
                    Line(M(x+i*(6+j*3),y-8+j*6).L(x+i*(10+j*4),y-13+j*10),flour,3.4f);
                    Line(M(x+i*(6+j*3),y-8+j*6).L(x+i*(10+j*4),y-13+j*10),C(0xF3A33E),1.75f);
                }
            }
        }
        void HugTail(float k) {
            var s=g.Save();g.TranslateTransform(0,-10);g.RotateTransform(7*k);
            Grad(M(-7,1).C(-10,-9,-2,-11,-5,-22).L(5,-22).C(6,-13,15,-6,6,1).Z(),hair,deep,outline,1);
            PartAt(Model.fluke,0,-18,-39,1.45f,1.45f);
            g.Restore(s);
            for(int i=-1;i<=1;i+=2) Arm(i,i*5,-28+2*k,i*6);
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
            } else if(p.Scowl>.1f || p.Spray>.15f) {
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
            for(int i=-1;i<=1;i+=2) Arm(i,x+i*25,y-2,7*i);
        }
        void MotionMarks(Pose p,float hx,float hy) {
            if(p.Startle>.1f) {
                var s=g.Save(); g.TranslateTransform(hx-42,hy-25); g.RotateTransform(-19);
                g.ScaleTransform(p.Startle,p.Startle);
                Fill(M(-3,-9).C(-4,-14,4,-14,3,-9).L(1.5f,1).L(-1.5f,1).Z(),C(0xFFE773),outline,1.8f);
                Oval(0,6,2.3f,2.3f,C(0xFFE773),outline,1.6f);g.Restore(s);
            }
            if(p.BusySpin>.1f) {
                var s=g.Save(); g.TranslateTransform(0,-52);g.RotateTransform(p.SpinAngle);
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
            pose=p;
            ReleaseHeadCover();
            var root=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);BeginModel();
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
            float cheer=p.Hug,scowl=Math.Max(p.Scowl,p.Spray),meal=p.Meal;
            float bob=Sin(t*12.6f),phase=(t*.65f)%1,angle=beat*2.8f+1.66f*sway+arc*2.1f;
            float looking=Clamp(1.5f*Sin(t*1.6f),-1,1)*p.Wonder*(1-p.Think)*(1-p.Bow);
            float gestureWeight=Math.Max(p.Think,p.Bow);
            float nod=p.Pencil*Sin(t*7)+p.Working*Sin(t*5.5f)+p.Counting*Sin(t*10);
            float droop=p.Doze*(.5f+.5f*Sin(t*2.6f));
            float lean=Clamp(dir*(.63f+.31f*p.Walk-.63f*p.Wonder+.37f*p.Curious-.63f*p.Working)+looking-1.4f*p.Peek*Sin(t*4.2f),-1,1);
            float wink=p.Wink*(1-p.Startle)*(1-p.Oops)*(1-p.Dizzy)*(1-p.Grip);
            float squeeze=wink*Smooth((p.WinkPhase-.10f)/.11f)*Smooth((.76f-p.WinkPhase)/.19f);
            bool gesture=wink>.025f || p.Spray>.15f || p.Oops>.12f || p.Surrender>.12f || p.Peek>.12f || p.Working>.12f || p.Pencil>.12f ||
                p.Shy>.12f || p.Doze>.12f || p.Startle>.15f || p.BusySpin>.12f;
            bool special=gesture || gestureWeight>.02f || p.Curious>.12f || p.Wonder>.12f;
            float hold=Math.Max(meal,sit*(1-p.Rest))*(1-lie)*(1-scowl)*(1-cheer)*(1-p.Helmet)*(1-grip)*(1-p.Yawn)*(1-p.Stretch);
            if(special && meal<.1f) hold=0;
            float cuddling=p.Item==3?hold:0;
            bool eating=hold>.22f && (p.Item==0 || p.Item==2);
            float bite=eating?(1+bob)*.5f*hold:0;
            float hx=dir*(3.4f+run*2.5f+grip*4+swim*1.7f-p.Brake*2)+lead*3+lie*10+cheer*sway*3;
            float hy=-63.55f+sit*6.4f+lie*12+grip*7+hold*2+6*bite+1.2f*sway+.64f*beat+.45f*arc+p.Brake*2.1f-.6f*p.Yawn-.45f*p.Stretch;
            float tilt=angle+dir*(4*grip+run*4+swim*3+5*p.Pitch-6*p.Brake+3*p.LookY)+lead*7+lie*19+cheer*6*sway+5*scowl-9*p.Yawn+8*cuddling*sway;
            hx+=dir*p.Curious*(6+1.5f*sway)+4*looking+p.Peek*(8*Sin(t*4.2f)-3)+3*p.Surrender*bob;
            hy+=4*droop+p.Pencil*3+2*nod+p.Peek*(8+5*Sin(t*6))+3*p.Oops-3*p.Curious;
            tilt+=dir*8*p.Curious+7*looking+3*nod+12*droop+5*p.Peek*sway+5*p.Surrender*bob-8*p.Oops;
            tilt-=wink*9+11*p.Think; hx-=4*p.Think;hy+=7*p.Bow; hy-=wink*(2+Sin(4*Math.PI*p.WinkPhase));
            lean*=1-.68f*wink;
            float flat=Smooth((lie-.15f)/.85f);
            hx=Mix(hx,19,flat);hy+=flat*13;tilt+=flat*21+p.Shrug*16;
            // Rotate about the chin, with only a small amount of neck travel.
            float collar=-63.65f+6*sit+3*p.Bow;
            hy=Math.Max(hy,collar+16*(1-Cos(tilt*Math.PI/180)));
            hx=Mix(Clamp(hx,-6,6),hx,Math.Max(flat,p.Peek));
            float eyelid=Smooth(1-Math.Abs(t%3.7f-3.45f)*9);
            eyelid=Math.Max(eyelid,Smooth((bite-.34f)/.4f));
            float smile=Math.Max(Math.Max(cheer,cuddling),Math.Max(Math.Max(p.Shy,p.Stretch),special?0:p.Wave));
            if(p.Item==1) eyelid=Math.Max(eyelid,.23f*hold);
            eyelid=Math.Max(eyelid,1.3f*Smooth((smile-.21f)/.54f));
            eyelid=Mix(eyelid,.32f+.22f*Sin(6*t),Smooth(p.Peek));
            eyelid=Mix(eyelid,1,Smooth(Math.Max(lie,Math.Max(p.Yawn,p.Doze))*1.65f));
            eyelid=Mix(eyelid,.38f,p.Think);
            eyelid=Mix(eyelid,1,Smooth(p.Bow*1.37f));
            eyelid*=1-Smooth(p.Startle*2.5f);
            float shade=1-.29f*Smooth(lift/14);
            Oval(0,0,(34+lie*10)*shade,5.6f*shade,A((int)(48*shade),0x13284E));
            Oval(0,-1,(25+lie*8)*shade,3.1f*shade,A((int)(40*shade),0x1E2750));
            SeaFoam(p,swim);
            var spin=g.Save();g.TranslateTransform(0,-52-lift);g.RotateTransform(p.Roll);g.TranslateTransform(0,52);
            float going=Smooth(Math.Max(p.Walk,p.Turn)/.88f)*(1-sit)*(1-grip)*(1-p.Wave);
            bool resting=lie>.22f,stretch=p.Stretch>.15f,yawn=p.Yawn>.2f;
            bool free=gestureWeight<=.02f && p.Curious<=.04f && !gesture && !resting && !stretch && !yawn && hold<=.22f && cheer<=.22f && scowl<=.22f && grip<=.16f && p.Helmet<=.22f;
            bool spinning=p.BusySpin>.12f || p.SpinAngle!=0;
            float turnWeight=Smooth(p.BusySpin);
            // Fade the existing walking direction, never the absolute spin
            // angle. Interpolating the latter would reverse at the 360° seam.
            float rotation=p.SpinAngle/90;
            going*=1-turnWeight;
            float yaw=rotation+dir*going, strideTurn=rotation+p.BodySide*going;
            if(yaw>2) yaw-=4;
            if(strideTurn>2) strideTurn-=4;
            float bodyDepth=Sin(strideTurn*Math.PI*.5);
            float back=Smooth(Math.Abs(strideTurn)-1);
            hx=Mix(hx,0,Math.Max(Math.Abs(Sin(yaw*Math.PI*.5)),back));
            hx=Mix(hx,0,turnWeight); hy=Mix(hy,-63.55f,turnWeight); tilt=Mix(tilt,angle*.6f,turnWeight);
            // The hair follows the head down onto the cushion. The hips turn
            // about the tucked knees, independently of the head and hands.
            var body=g.Save();
            g.TranslateTransform(Mix(0,hx,flat),Mix(6*sit,hy,flat));
            g.RotateTransform(78*flat);g.ScaleTransform(1-.47f*flat,1+.16f*flat);
            g.TranslateTransform(0,63*flat);
            float hairSwing=angle+step*1.8f+lag*8,hairWind=Clamp(.67f*p.Trail+.33f*wind,-1,1);
            float hairTurn=Smooth(Math.Abs(yaw)/.76f);
            float waveSwing=Mix(hairSwing,hairSwing*.45f,hairTurn);
            // Keep a single set of trailing locks at the front. They follow
            // the head all the way round and relax for sitting and lying down.
            if(flat>0 || lie>0 || p.Hug>0 || p.Roll!=0 || p.Hop>0) {
                Locks(waveSwing,lie,hairWind,swim,yaw);
                g.Restore(body);
            } else {
                g.Restore(body);
                var cap=g.Save();g.TranslateTransform(hx,hy);g.RotateTransform(tilt);
                float mirror=yaw>0?-1:1;
                g.ScaleTransform(mirror*Unit,Unit);
                RearHair(new Portrait(yaw),waveSwing*mirror,wind*mirror,false);
                g.Restore(cap);
            }
            var tail=g.Save();g.TranslateTransform(-5*flat,6*sit-3*flat);
            SweepingTail(p,step,bodyDepth);
            g.Restore(tail);
            Shoes(p,walk,swim,rise,flat);
            float greeting=free && !special && p.Dizzy<.05f && p.Roll==0?p.Wave:0;
            float swayDress=angle*.55f+bodyDepth*2.5f-lag*9+wind*3.5f;
            bool paddling=free || spinning;
            if(paddling && Math.Abs(bodyDepth)>.12f) {
                var far=g.Save();g.TranslateTransform(0,6*sit);
                DressFrame(swayDress,strideTurn,sit);g.Restore(far);
                Paddle(p,step,swim,greeting,false,strideTurn,true);
            }
            var skirt=g.Save();g.TranslateTransform(-10*lie-24*flat,6*sit-17*flat);
            g.RotateTransform(72*flat);g.ScaleTransform(1-.55f*flat,1-.17f*lie);
            g.ScaleTransform(1+p.Bow*.12f,1-p.Bow*.07f);
            Dress(swayDress,strideTurn*(1-lie),sit);
            g.Restore(skirt);
            // Reveal the toes gradually over the hem as the knees fold.
            float seated=Smooth((sit-.19f)/.75f)*(1-Smooth(flat/.49f));
            if(seated>.01f) {
                var toes=g.Save();
                g.SetClip(new RectangleF(-62,2-5.8f*seated,124,22),CombineMode.Intersect);
                Shoes(p,walk,swim,rise,flat);g.Restore(toes);
            }
            if(paddling) Paddle(p,step,swim,greeting,false,strideTurn);

            float mouth=Math.Max(Math.Max(bite,p.Yawn),Math.Max(p.Helmet,.5f*grip));
            mouth=Math.Max(mouth,Math.Max(p.Startle,p.Surrender*.8f));
            mouth=Math.Max(mouth,Math.Max(p.Stretch*.81f,p.Curious*.71f));
            Head(hx,hy,1,tilt,lean*(1-scowl),p.LookY*.45f+.6f*bite-p.Yawn*.9f+droop*.65f+.38f*p.Pencil-.5f*p.Startle,
                eyelid,scowl,mouth,step*dir+sway*.5f+lag*2,p.Dizzy>.2f || (p.Surrender>.4f && p.Spray<=.15f),p.Oops,p.Curious,t*1.75f,gaze,wind,fin,squeeze,Math.Max(smile,p.Think),yaw,waveSwing);
            // The fork of the fin emerges over the tips of the long hair in
            // the rear view. Its base stays tucked behind the hem.
            float finFront=Smooth((back-.53f)/.37f)*turnWeight;
            if(finFront>0) SweepingTail(p,step,bodyDepth,finFront);
            if(p.Helmet>.1f && p.Oops<.1f) {
                var hat=g.Save();g.TranslateTransform(hx,hy-25-9*(1-p.Helmet));g.RotateTransform(tilt+180+Sin(t*8)*3);
                ToyArt.Bowl(g,0,0,61*Smooth(p.Helmet/.82f),0);g.Restore(hat);
            }
            if(spinning) { /* arms sweep with the shoulders */ }
            else if(resting) Pillow(lie,t);
            else if(grip>.16f) {
                // Keep both hands within a chibi arm's natural reach toward the
                // dragged toy: the near sleeve stretches toward it, the far one
                // bends across the tummy instead of spanning the whole dress.
                float extend=Smooth((grip-.16f)/.84f),reach=hand*19;
                for(int i=-1;i<=1;i+=2) Arm(i,Mix(i*20,reach+i*13,extend),-19-(5+3*i*hand)*extend,i*5);
            } else if(p.Shrug>.25f) Shrug(p.Shrug,t);
            else if(p.Oops>.12f) Oops(p.Oops,t);
            else if(p.Spray>.15f) WhaleSpray(p.Spray,t);
            else if(p.Surrender>.12f) Surrender(p.Surrender,t);
            else if(p.Peek>.12f) Peek(p.Peek,t);
            else if(p.Startle>.15f) Stretch(p.Startle,t);
            else if(wink>.025f) FingerHeart(wink,p.WinkPhase,hx,hy);
            else if(p.Working>.12f && p.Counting>.42f) Abacus(p.Counting,t);
            else if(p.Working>.12f) Working(p.Working,t);
            else if(p.Shy>.12f) Shy(p.Shy,t,hx,hy);
            else if(p.Curious>.04f) Clench(p.Curious,t,hx,hy,true);
            else if(p.Think>.02f) Think(p.Think,hx,hy,looking);
            else if(p.Bow>.02f) {
                for(int i=-1;i<=1;i+=2) Arm(i,i*(19+1.8f*p.Bow),-27+5*p.Bow,i*5);
            }
            else if(p.Pencil>.12f) Pencil(p.Pencil,t);
            else if(p.Doze>.12f) {
                for(int i=-1;i<=1;i+=2) Arm(i,i*6,-14,i*6);
            } else if(stretch) Stretch(p.Stretch,t);
            else if(yawn) Yawn(p.Yawn,t);
            else if(cheer>.22f) HugTail(sway);
            else if(scowl>.22f) {
                Clench(scowl,t,hx,hy,false);
            } else if(hold>.22f && p.Item==3) Pillow(0,t);
            else if(hold>.22f && p.Item==4) Coin(t,hold,sit);
            else if(hold>.22f) Eat(hold,bob,phase,p.Item,lean);
            else if(p.Helmet>.22f) {
                Arm(-1,-9,-36,-6);Arm(1,9,-36,6);
            } else if(greeting>.01f) Paddle(p,step,swim,greeting,true);
            if(p.Curious>.04f) Curious(hx,hy,p.Curious,t);
            if(p.Bubble>.04f) Bubbles(hx,hy,p.Bubble,t);
            MotionMarks(p,hx,hy);
            g.Restore(spin);
            Flair(p,hx,hy-lift,p.Sleep>.3f);
            ReleaseHeadCover();
            g.Restore(root);
        }
    }
}
