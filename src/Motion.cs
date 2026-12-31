using System;
using System.Drawing;

namespace DScursor
{
    // Simulation has no OS dependencies. Every position is in physical screen pixels.
    internal sealed class Motion
    {
        public readonly Pose Pet=new Pose();
        public float X,Y,ToyX,ToyY,Angle,Opacity;
        public bool Held { get; private set; }
        public bool Busy { get { return Held || Opacity>0 || idle<1.2f || roll>0 || Pet.Walk>.04f || shake>0 ||
            meal>0 || helmet>0 || hug>0 || scowl>0 || wink>0 || Pet.BusySpin>0 || Pet.SpinAngle!=0; } }
        public bool Sleeping { get { return Pet.Sleep>.98f; } }
        float vx,vy,idle,spin,roll,shake,calm,heart,drop,vtx,vty,flight,turn=1,slip;
        int reversals,clicks;
        float clickAge,backwards,meal,wink,scowl,helmet,hug;
        float stretch,wave,crossing,crossOffset;
        const float CrossingDuration=.30f;
        double time,quiet;
        float startled,turning,panic,shy,petCooldown,error,writing,contextAge,spinRemaining,spinSpeed;
        bool returningFromSpin;
        float keyHold,workTime,spray;
        int burst,kind;
        bool fault,petting;
        public void Context(int cursorKind,float typing,bool failure) {
            if(kind!=cursorKind) contextAge=0;
            kind=cursorKind;
            writing=Limit(typing,0,1);
            if(failure && !fault) Failure();
            fault=failure;
        }
        public void Failure() { Wake(); error=2.3f; }
        public void Wake() {
            if(idle>=IdleTiming.Sleep) startled=.92f;
            else if(idle>=IdleTiming.Doze) stretch=1.1f;
            quiet=idle=0;
        }
        public float ToyScale { get; private set; }
        Rectangle toyBounds;
        Point previous,origin,lastSample;
        float windRate,tipRate,brakeRate,earRate,previousRun;
        // Exact step for a damped oscillator about a fixed target. On reversal
        // both the position and the velocity of each joint are preserved.
        static void Spring(ref float value,ref float velocity,float target,float damping,float frequency,float dt) {
            float offset=value-target;
            float decay=(float)Math.Exp(-damping*dt);
            float c=(float)Math.Cos(frequency*dt)*decay;
            float s=(float)Math.Sin(frequency*dt)*decay/frequency;
            value=target+offset*c+(velocity+damping*offset)*s;
            velocity=velocity*c-(damping*velocity+(frequency*frequency+damping*damping)*offset)*s;
        }
        void Travel(float dt,float tx,float ty,float scale,Rectangle bounds,Point pointer) {
            float dx=tx-X,dy=ty-Y,dist=Length(dx,dy);
            float speed=Math.Min((Held?1650:1180)*scale,dist*(Held?16:10));
            float norm=speed/Math.Max(.001f,dist);
            if(dist<.16f) norm=0;
            float oldX=vx,oldY=vy;
            vx=Fade(vx,dx*norm,dt,21); vy=Fade(vy,dy*norm,dt,21);
            X=Limit(X+(oldX+vx)*.5f*dt,bounds.Left+80*scale,bounds.Right-80*scale);
            Y=Limit(Y+(oldY+vy)*.5f*dt,bounds.Top+112*scale,bounds.Bottom-9*scale);
            float pace=Length(vx,vy)/scale;
            Pet.Walk=Fade(Pet.Walk,Ease((pace-4)/56),dt,19);
            Pet.Run=Fade(Pet.Run,Ease((pace-150)/245),dt,12);
            // Carry the same footfall clock across gaits. Once the feet reach
            // jogging cadence, additional speed goes into the length of the stride.
            float rate=(8.65f+5.95f*Pet.Run)*Ease(pace/78);
            Pet.Stride=(Pet.Stride+rate*dt)%Pose.Cycle;
            float x=(pointer.X-X)/scale,y=(pointer.Y-Y)/scale+25;
            float bearing=(float)Math.Atan2(y,Math.Abs(x)+16);
            Pet.LookY=Fade(Pet.LookY,Limit(bearing*1.06f,-1,1),dt,17);
            Pet.LookX=Fade(Pet.LookX,x/Length(x,24+Math.Abs(y)*.86f),dt,21);
            float breeze=Limit(-vx/(scale*510),-1,1);
            Pet.Pitch=Fade(Pet.Pitch,Limit(vy/(scale*460),-1,1),dt,16);
            Spring(ref Pet.Wind,ref windRate,breeze,13,14,dt);
            Spring(ref Pet.Trail,ref tipRate,Pet.Wind,10,11,dt);
            float brake=Limit((previousRun-Pet.Run)/(dt*7),0,1);
            Spring(ref Pet.Brake,ref brakeRate,brake,12,19,dt);
            Spring(ref Pet.FinLift,ref earRate,.42f*Pet.Run+Pet.Brake-.46f*Pet.Pitch,12,20,dt);
            previousRun=Pet.Run;
            Pet.Glide=Fade(Pet.Glide,Pet.Run*Ease((pace-240)/340),dt,10);
        }
        bool started,down;
        static float Limit(float v,float lo,float hi) { return Math.Max(lo,Math.Min(hi,v)); }
        static float Ease(float x) { x=Limit(x,0,1); return x*x*(3-2*x); }
        static float Fade(float v,float goal,float dt,float speed)
        { return v+(goal-v)*(1-(float)Math.Exp(-dt*speed)); }
        static float Length(float x,float y) { return (float)Math.Sqrt(x*x+y*y); }
        static float Pulse(float t) { return Ease(t*2)*Ease((1-t)*4); }
        public void Input(int id,Point pt,int delta,bool shift=false)
        {
            if(id==0x202) { down=false; Release(); return; }
            if(id==0x20a || id==0x20e) {
                if(delta!=0 && !Held) {
                    if(roll==0) spin=Math.Sign(delta);
                    if(roll==0) roll=.54f;
                    else if(roll<.36f) slip=.24f;
                    Wake();
                }
                return;
            }
            if(id!=0x201 && id!=0x204 && id!=0x207) return;
            // Keep the held toy's reaction exclusive to the left-button drag.
            // Other button presses must not replace the grip with a click pose.
            if(Held) return;
            Wake();
            meal=wink=scowl=helmet=hug=wave=stretch=shy=0;
            if(clickAge>.31f) burst=0;
            ++burst;
            if(burst>=6 || panic>1.8f) {
                spray=Math.Min(spray,.26f);
                panic=3.2f; clicks=0; heart=0; clickAge=0;
                if(id==0x201) {down=true;origin=pt;}
                return;
            }
            panic=0;
            if(burst>=4) {
                spray=.82f; heart=0; clicks=0; clickAge=0;
                if(id==0x201) {down=true;origin=pt;}
                return;
            }
            spray=0;
            if(id==0x201) meal=1.78f;
            if(id==0x204) {
                if(shift) scowl=1.18f;
                else wink=1.32f;
            }
            if(id==0x207) helmet=1.58f;
            if(id==0x201) { down=true; origin=pt; }
            if(clickAge>.58f) clicks=0;
            clickAge=0;
            if(++clicks>=3) { heart=1; hug=1.6f; meal=wink=scowl=helmet=0; clicks=0; }
        }
        void Release()
        {
            if(!Held) return;
            Held=false; drop=0; quiet=idle=0;
            float speed=Length(vtx,vty);
            if(speed<60) { vtx=0; vty=0; }
            else if(speed>1100) { vtx*=1100/speed; vty*=1100/speed; }
        }
        void Toy(Point pt,Rectangle bounds,float dt,float scale)
        {
            if(down && !Held && Length(pt.X-origin.X,pt.Y-origin.Y)>=3) {
                meal=wink=scowl=helmet=hug=panic=shy=spray=0;
                Held=true; ToyX=pt.X; ToyY=pt.Y; Angle=0; vtx=vty=0; heart=roll=slip=0;
            }
            if(Held) {
                toyBounds=bounds; ToyScale=scale;
                float dx=pt.X-ToyX,dy=pt.Y-ToyY;
                vtx=Fade(vtx,dx/dt,dt,25); vty=Fade(vty,dy/dt,dt,25);
                ToyX=pt.X; ToyY=pt.Y; Opacity=1; quiet=idle=0;
                Angle=(Angle+dx*2.3f/scale)%360;
            } else if(Opacity>0) {
                bounds=toyBounds;
                drop+=dt;
                float radius=15*ToyScale;
                ToyX+=vtx*dt; ToyY+=vty*dt;
                if(ToyX<bounds.Left+radius || ToyX>bounds.Right-radius) {
                    vtx*=-.62f; ToyX=Limit(ToyX,bounds.Left+radius,bounds.Right-radius);
                }
                if(ToyY<bounds.Top+radius || ToyY>bounds.Bottom-radius) {
                    vty*=-.62f; ToyY=Limit(ToyY,bounds.Top+radius,bounds.Bottom-radius);
                }
                Angle=(Angle+vtx*dt*3.3f/ToyScale)%360;
                vtx=Fade(vtx,0,dt,3.8f); vty=Fade(vty,0,dt,3.8f);
                Opacity=1-Ease((drop-.38f)/.67f);
            }
        }
        void FaceTarget(float dt) {
            turning=Math.Max(0,turning-dt);
            float facing=1-Ease(turning/Pose.TurnDuration);
            Pet.Turn=turning<=0?0:(float)Math.Sin(Math.PI*facing);
            Pet.Side=turn*(2*facing-1);
            Pet.FollowThrough(dt);
        }
        // Fixed and autonomous modes never use a screen cursor, button or key event.
        // Pass a virtual line of sight pointing down the path into the same gait model.
        public void WanderTo(float deltaTime,float tx,float ty,Rectangle bounds,float scale,bool moving) {
            float dt=Limit(deltaTime,.00001f,.075f);
            time=(time+dt)%3900; Pet.Time=(float)time;
            quiet+=Math.Max(0,deltaTime); idle=(float)quiet; clickAge+=dt;
            if(moving) Wake();
            if(!started) {
                turn=X>bounds.Left+bounds.Width*.5f?-1:1;
                Pet.Side=Pet.LookX=turn; Pet.FollowThrough(0); started=true;
            }
            if(moving && (tx-X)*turn<-1.25f*scale) {
                turn=-turn; turning=Pose.TurnDuration-turning;
            }
            FaceTarget(dt);
            int count=Math.Max(1,(int)Math.Ceiling(dt*240-.0001f));
            for(int i=0;i<count;i++) {
                float look=Limit((ty-Y)/scale,-18,18);
                var aim=new Point((int)Math.Round(X+turn*62*scale),(int)Math.Round(Y+(look-25)*scale));
                Travel(dt/count,tx,ty,scale,bounds,aim);
            }
            float left=Math.Min(85*scale,bounds.Width*.5f);
            float top=bounds.Height>=146*scale?130*scale:bounds.Height*.5f;
            float bottom=bounds.Height>=146*scale?16*scale:top;
            X=Limit(X,bounds.Left+left,bounds.Right-left);
            Y=Limit(Y,bounds.Top+top,bounds.Bottom-bottom);
            Reactions(dt);
            Greet(dt);
        }
        public void Step(float deltaTime,Point pt,Rectangle bounds,float scale,bool leftDown)
        {
            float dt=Limit(deltaTime,.00001f,.075f);
            time=(time+dt)%3900; Pet.Time=(float)time; quiet+=Math.Max(0,deltaTime); idle=(float)quiet; clickAge+=dt;
            contextAge+=dt;
            if(writing>.1f) { Wake(); keyHold=.32f; }
            else keyHold=Math.Max(0,keyHold-dt);
            if(keyHold>0 && (kind==3 || down)) keyHold=0;
            if(!started) {
                turn=pt.X<bounds.Left+150*scale?-1:1;
                X=pt.X-102*turn*scale; Y=pt.Y+25*scale;
                Pet.Side=Pet.LookX=turn; started=true; previous=lastSample=pt;
            }
            if(down && !leftDown) { down=false; Release(); }
            Toy(pt,bounds,dt,scale);
            float mx=(pt.X-previous.X)/scale, my=(pt.Y-previous.Y)/scale;
            float headY=Y-(63-8*Pet.Sit-12*Pet.Lie)*scale;
            bool touching=!Held && !down && Length((pt.X-X)/scale,(pt.Y-headY)/scale)<31;
            if(touching && !petting && petCooldown<=0 && idle<IdleTiming.Doze && Pet.Walk<.5f) { shy=1.65f;petCooldown=3; }
            petting=touching;
            // A sleeping pet must stay put even when jitter crosses the screen-edge turn line.
            // Keep the last target for steering until a movement really wakes her.
            float travel=Length(mx,my);
            if(idle>=IdleTiming.Sleep && travel<=3) { pt=lastSample; mx=0; }
            else if(travel>.4f) {
                Wake(); previous=pt;
                float d=Math.Abs(mx)>Math.Abs(my)?mx:my;
                if(Math.Abs(d)>5 && Math.Abs(d)>dt*300) {
                    if(flight*d<0 && calm>0 && ++reversals>=4 && shake<=0 && !Held) {
                        shake=1.38f; reversals=0;
                    }
                    flight=d; calm=.32f;
                }
            } else mx=0; // A sub-threshold offset is not new travel on every frame.
            calm-=dt; if(calm<=0) reversals=0;
            // Only pointer travel can request a reversal. The follow spring can
            // cross a stationary pointer while catching up and must not steer us.
            backwards=idle>.25f?0:Math.Max(0,backwards-mx*turn);
            float heading=turn;
            float margin=Math.Min(147*scale,bounds.Width*.45f);
            if(pt.X<bounds.Left+margin) heading=-1;
            else if(pt.X>bounds.Right-margin) heading=1;
            else if(backwards>=45) heading=-turn;
            bool turningNow=heading!=turn;
            if(turningNow) {
                // If the pointer reverses mid-turn, start at the current facing.
                turn=heading; backwards=0; turning=Pose.TurnDuration-turning;
                crossing=(pt.X-X)*turn<0 && bounds.Contains((int)X,(int)Y)?CrossingDuration:0;
                // Account for vertical lag. A rising pointer or the top edge
                // can make passing underneath shorter than jumping over it.
                float rise=Limit(-vy*.1f/scale,0,44);
                bool below=pt.Y<bounds.Top+136*scale || (rise>40 && pt.Y<bounds.Bottom-146*scale);
                crossOffset=below?132:-23-rise;
            }
            if(pt.X<bounds.Left+margin || pt.X>bounds.Right-margin) backwards=0;
            FaceTarget(dt);
            float separation=Held?55:70+30*Pet.Working+10*Pet.Pencil;
            float tx=Limit(pt.X-turn*separation*scale,bounds.Left+80*scale,bounds.Right-80*scale);
            float clearance=114+Math.Max(9*Pet.Glide,15*Math.Max(Pet.BusySpin,Pet.Startle));
            float ty=Limit(pt.Y+(Held?17:25)*scale,bounds.Top+clearance*scale,bounds.Bottom-9*scale);
            // A fast pointer can pass us before the arc has even started.
            // In that case just trail it, without a late jump or a pause.
            if(crossing>CrossingDuration-.09f && (pt.X-X)*turn>16*scale) crossing=0;
            bool onArc=crossing>0;
            if(onArc) {
                // Lift the feet before moving across the hotspot. Leave the
                // spring alone if the pointer has already passed the fish.
                float t=1-crossing/CrossingDuration;
                tx=X+(tx-X)*Ease((t-(crossOffset>0?.22f:.10f))/.50f);
                float offset=pt.Y+crossOffset*scale-ty;
                ty=Limit(ty+offset*Ease((1-t)*2),bounds.Top+clearance*scale,bounds.Bottom-9*scale);
                crossing=Math.Max(0,crossing-dt);
            }
            if(!bounds.Contains((int)X,(int)Y)) {
                X=Limit(X,bounds.Left+80*scale,bounds.Right-80*scale);
                Y=Limit(Y,bounds.Top+112*scale,bounds.Bottom-9*scale);
            }
            // Interpolate ordinary pointer samples at substeps, while absolute jumps
            // and monitor changes get a fresh target on the very first substep.
            int count=Math.Max(1,(int)Math.Ceiling(dt*240-.0001f));
            float sx=pt.X-lastSample.X,sy=pt.Y-lastSample.Y;
            float jump=Length(sx,sy)/(scale*(dt*1800+2));
            float history=turningNow || onArc?0:1-Ease((jump-.76f)/.69f);
            sx*=history;sy*=history;
            lastSample=pt;
            for(int i=0;i<count;i++) {
                float back=1-(i+1f)/count;
                Travel(dt/count,Limit(tx-back*sx,bounds.Left+80*scale,bounds.Right-80*scale),
                    Limit(ty-back*sy,bounds.Top+clearance*scale,bounds.Bottom-9*scale),scale,bounds,pt);
            }
            Reactions(dt);
            Greet(dt);
            Pet.Grip=Fade(Pet.Grip,Held?1:0,dt,17);
            // A dragged toy can cross the face before the body has finished turning.
            if(Held) {
                float aim=Limit((pt.X-X)/(48*scale),-1,1);
                Pet.ReachSide=Fade(Pet.ReachSide??Pet.BodySide,aim,dt,30);
            } else if(Pet.Grip<=.16f) Pet.ReachSide=null;
            meal=Math.Max(0,meal-dt); scowl=Math.Max(0,scowl-dt);
            helmet=Math.Max(0,helmet-dt); hug=Math.Max(0,hug-dt);
            Pet.Meal=Ease(meal*5)*Ease((1.78f-meal)*6);
            wink=Math.Max(0,wink-dt);
            Pet.WinkPhase=1-wink/1.32f;
            Pet.Wink=Ease(wink/.27f)*Ease((1.32f-wink)/.21f);
            Pet.Scowl=Ease(scowl*6)*Ease((1.18f-scowl)*7);
            Pet.Helmet=Ease(helmet*5)*Ease((1.58f-helmet)*6);
            Pet.Hug=Ease(hug*5)*Ease((1.6f-hug)*6);
            heart=Math.Max(0,heart-dt/.92f); Pet.Affection=Pulse(heart);
            shake=Math.Max(0,shake-dt); Pet.Dizzy=Ease(shake*2.5f);
            Pet.Hop=shake>0?Math.Abs((float)Math.Sin(shake*8))*Pet.Dizzy:0;
            roll=Math.Max(0,roll-dt);
            Pet.Roll=roll>0?spin*360*Ease(1-roll/.54f):0;
            if(roll==0 && slip>0) { roll=.54f; slip=0; }
        }
        void Greet(float dt) {
            if(Pet.Run>.5f && !Held) wave=1.55f;
            wave=Math.Max(0,wave-dt); stretch=Math.Max(0,stretch-dt);
            Pet.Stretch=Pulse(stretch/1.1f);
            Pet.Wave=Pulse(wave/1.55f)*(1-Pet.Walk)*(1-Pet.Stretch);
        }
        bool UpdateSpin(float dt,bool clear,bool loading) {
            if(!clear) {
                spinRemaining=0;
                returningFromSpin=Pet.SpinAngle!=0;
            } else if(loading) spinRemaining=.42f;
            spinRemaining=Math.Max(0,spinRemaining-dt);
            bool powered=spinRemaining>0;
            if(returningFromSpin) {
                // Drag and click reactions take the shorter arc home. The
                // transition lasts at most a quarter second, even from behind.
                float a=Pet.SpinAngle>180?Pet.SpinAngle-360:Pet.SpinAngle;
                a-=Limit(a,-720*dt,720*dt);
                Pet.SpinAngle=a<0?360+a:a;
                returningFromSpin=a!=0;
                spinSpeed=0;
            } else if(powered || Pet.SpinAngle>0) {
                // A disappearing wait cursor still completes the revolution.
                // Ramp into full speed and brake over the final 27 degrees.
                spinSpeed=Math.Min(360,spinSpeed+2400*dt);
                if(!powered) spinSpeed=Math.Min(spinSpeed,(float)Math.Sqrt(4800*(360-Pet.SpinAngle)));
                Pet.SpinAngle+=dt*spinSpeed;
                if(Pet.SpinAngle>=360) {
                    Pet.SpinAngle=powered?Pet.SpinAngle-360:0;
                    if(!powered) spinSpeed=0;
                }
            } else spinSpeed=0;
            bool spinning=powered || (Pet.SpinAngle>0 && !returningFromSpin);
            Pet.BusySpin=Limit(Pet.BusySpin+(spinning?1:-1)*dt*4.6f,0,1);
            return spinning;
        }
        void Reactions(float dt) {
            error=Math.Max(0,error-dt); panic=Math.Max(0,panic-dt);
            startled=Math.Max(0,startled-dt); shy=Math.Max(0,shy-dt); petCooldown=Math.Max(0,petCooldown-dt);
            spray=Math.Max(0,spray-dt);
            // A navigation click or focus change frequently starts a very short
            // wait cursor. Make room before the ordinary meal animation is done.
            bool loading=kind==3 && contextAge>=.04f;
            if(loading || keyHold>0 || error>0 || (kind==2 && clickAge>.22f)) meal=0;
            bool clear=!Held && roll<=0 && meal+helmet+scowl+wink+hug<=0 && shake<=0;
            Pet.Startle=Pulse(startled/.92f);
            Pet.Oops=Fade(Pet.Oops,error>0 && !Held?1:0,dt,16);
            Pet.Shrug=Fade(Pet.Shrug,error>.08f && error<1.05f && !Held?1:0,dt,15);
            Pet.Spray=Fade(Pet.Spray,spray>0 && !Held && error<=0?1:0,dt,20);
            Pet.Surrender=Fade(Pet.Surrender,panic>1.8f?1:0,dt,19);
            Pet.Peek=Fade(Pet.Peek,panic>0 && panic<=1.8f?1:0,dt,12);
            clear=clear && panic<=0 && error<=0 && startled<=0 && spray<=0;
            bool alert=idle<IdleTiming.LookAround;
            bool attention=clear && contextAge>.08f && alert;
            bool spinning=UpdateSpin(dt,clear,loading && (alert || contextAge<.8f));
            bool working=clear && !spinning && keyHold>0;
            workTime=working?(workTime+dt)%6.6f:0;
            Pet.Working=Fade(Pet.Working,working?1:0,dt,18);
            Pet.Counting=Fade(Pet.Counting,working && workTime>=2.7f?1:0,dt,15);
            bool bashful=clear && !working && !spinning && (shy>0 || (idle>1.7f && idle<2.85f && kind==0 && clickAge>2));
            Pet.Shy=Fade(Pet.Shy,bashful?1:0,dt,12);
            bool hint=attention && !working && !bashful && !spinning && idle<5;
            Pet.Curious=Fade(Pet.Curious,hint && kind==1?1:0,dt,12);
            Pet.Pencil=Fade(Pet.Pencil,hint && kind==2?1:0,dt,19);
            bool looking=!alert && idle<IdleTiming.Doze;
            bool asleep=idle>=IdleTiming.Sleep;
            bool dozing=idle>=IdleTiming.Doze && !asleep;
            Pet.Wonder=Fade(Pet.Wonder,looking?1:0,dt,7);
            Pet.Think=Fade(Pet.Think,clear && looking && idle>=18 && idle<22?1:0,dt,7);
            Pet.Bow=Fade(Pet.Bow,clear && looking && idle>=24 && idle<25.5f?1:0,dt,5);
            Pet.Doze=Fade(Pet.Doze,dozing?1:0,dt,7);
            Pet.Bubble=Fade(Pet.Bubble,dozing || panic>1.8f?1:0,dt,10);
            float seated=looking?0:Ease((idle-2.65f)/.55f);
            if(working) seated=1;
            if(spray>0 || spinning || bashful || (hint && (kind==1 || kind==2))) seated=0;
            Pet.Rest=Fade(Pet.Rest,idle>9?1:0,dt,6);
            Pet.Sit=Fade(Pet.Sit,seated,dt,14);
            Pet.Lie=Fade(Pet.Lie,asleep?1:0,dt,8);
            Pet.Sleep=Fade(Pet.Sleep,asleep?1:0,dt,12);
            float yawn=idle-(IdleTiming.Doze-2);
            Pet.Yawn=Fade(Pet.Yawn,Ease(yawn/.44f)*(1-Ease((yawn-1.25f)/.55f)),dt,18);
        }
    }
}
