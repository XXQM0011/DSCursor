using System;

namespace DScursor
{
    // All three thresholds are seconds since the last input.
    internal static class IdleTiming
    {
        public const int LookAround=15, Doze=30, Sleep=45;
    }

    internal sealed class Pose
    {
        public float Time,Stride,Walk,Run,Side=1,LookY,Sit,Lie,Sleep,Grip,Roll,Dizzy,Affection,Hop;
        public int Item;
        public float? ReachSide;
        public float Wind,FinLift,Pitch,Brake,LookX,Trail,Glide;
        public const float Cycle=6.2831853f;
        public float Rest,SpinAngle,Counting,Shrug,Spray;
        public float Meal,Scowl,Wink,WinkPhase,Helmet,Hug,Yawn,Stretch,Wave;
        public float Peek,Curious,Pencil,Working,Surrender,Shy,Oops,BusySpin,Doze,Startle,Wonder,Turn,Bubble,Think,Bow;
        public static readonly string[] Titles={
            "使用道具","转身回望","好奇探头","举笔速记","打字加油","忙碌转圈","捂脸偷笑",
            "连点求饶","铁盆偷看","委屈举叉",IdleTiming.LookAround+" 秒 · 张望",
            IdleTiming.Doze+" 秒 · 打盹",IdleTiming.Sleep+" 秒 · 趴睡",
            "睡梦惊醒","抱尾巴","顶铁盆","鼓脸","打哈欠","伸懒腰","挥手","翻跟头",
            "鲸鱼喷水","拨小算盘","无奈摊手","踏浪小跑","比心眨眼","托腮思考","提裙鞠躬"};
        public const float Duration=2.85f,TurnDuration=.48f;
        public const float TurnStart=.32f,TurnInterval=1.30f;
        public float PreviewOffset;
        // Smoothed hand targets. The pose instance lives across frames, so the
        // arms can ease into a gesture and settle back instead of jumping when
        // one reaction replaces another.
        internal readonly float[] ArmX=new float[2],ArmY=new float[2],ArmVX=new float[2],ArmVY=new float[2],ArmTime=new float[2];
        internal readonly bool[] ArmSet=new bool[2];
        internal void CarryArms(Pose previous) {
            for(int i=0;i<2;i++) {
                ArmX[i]=previous.ArmX[i];ArmY[i]=previous.ArmY[i];
                ArmVX[i]=previous.ArmVX[i];ArmVY[i]=previous.ArmVY[i];
                ArmTime[i]=previous.ArmTime[i];ArmSet[i]=previous.ArmSet[i];
            }
        }
        float head,body,tail,lastSide;
        bool facingSet;
        public float HeadSide { get { return facingSet?head:Side; } }
        public float BodySide { get { return facingSet?body:Side; } }
        public float TailSide { get { return facingSet?tail:Side; } }

        // Integrate a linearly moving target, so even short reversals keep their momentum.
        float Follow(float current,float dt,float rate) {
            if(lastSide==Side && Math.Abs(current-Side)<.0001f) return Side;
            float h=dt*rate;
            float response=h<.001f?h*(1-.5f*h):1-(float)Math.Exp(-h);
            return current+(lastSide-current)*response+(Side-lastSide)*(1-response/h);
        }
        public void FollowThrough(float dt) {
            if(!facingSet) {
                head=body=tail=lastSide=Side;
                facingSet=true;
            } else if(dt>0 && (Side!=lastSide || head!=Side || body!=Side || tail!=Side)) {
                head=Follow(head,dt,36);
                body=Follow(body,dt,21);
                tail=Follow(tail,dt,12);
                lastSide=Side;
            }
        }
        internal static void PreviewTurn(Pose p,float elapsed,float blend) {
            // Replay the same follow-through as the desktop even when seeking in the preview.
            int frames=Math.Max(1,(int)Math.Ceiling(elapsed*120));
            for(int i=0;i<=frames;i++) {
                float t=elapsed*i/frames;
                float progress=Ink.Smooth((t-TurnStart)/TurnDuration)-Ink.Smooth((t-TurnStart-TurnInterval)/TurnDuration);
                p.Side=1-2*progress;
                p.FollowThrough(elapsed/frames);
            }
            p.Turn=(float)Math.Sin((1-p.Side)*.5*Math.PI);
            // Transfer weight as the body catches the gaze at each end of the path.
            double arc=Math.PI*(elapsed-TurnStart-.5f*TurnDuration-.04f)/TurnInterval;
            p.PreviewOffset=(27*(float)Math.Cos(arc)-17)*blend;
            p.Walk=(.92f-.57f*p.Turn)*blend;
            p.Stride=(float)(4*Math.PI*(elapsed-.10f)/TurnInterval);
            p.Wind=(float)Math.Sin(arc-.34)*.46f*blend;
            p.FinLift=.35f*p.Turn;
        }
        // The settings preview paints a fresh pose every frame. Carry the eased
        // hands over from the previous paint so the preview moves like the desktop.
        public static Pose Preview(Pose previous,int index,float elapsed,float time,int item) {
            var p=Preview(index,elapsed,time,item);
            if(previous!=null) p.CarryArms(previous);
            return p;
        }
        public static Pose Preview(int index,float elapsed,float time,int item) {
            var p=new Pose { Time=time, Item=item, Sit=.82f };
            if(elapsed<0 || elapsed>=Duration) return p;
            float k=Ink.Smooth(elapsed/.27f)*Ink.Smooth((Duration-elapsed)/.31f);
            p.Sit*=1-k;
            switch(index) {
                case 0: p.Meal=k; break;
                case 1: PreviewTurn(p,elapsed,k);break;
                case 2: p.Curious=k;break;
                case 3: p.Pencil=k;break;
                case 4: p.Working=k;p.Sit+=k;break;
                case 5: p.BusySpin=k;p.SpinAngle=720*Ink.Smooth(elapsed/Duration)%360;break;
                case 6: p.Shy=k;break;
                case 7: p.Surrender=p.Bubble=k;break;
                case 8: p.Peek=k;break;
                case 9: p.Oops=k;break;
                case 10: p.Wonder=k;break;
                case 11: p.Doze=p.Bubble=k;p.Sit+=k;break;
                case 12: p.Lie=p.Sleep=k;p.Sit+=k;break;
                case 13:
                    p.Lie=p.Sleep=k*Ink.Smooth((1.02f-elapsed)/.25f);
                    p.Sit+=p.Lie;p.Startle=Ink.Smooth((elapsed-.83f)/.24f)*Ink.Smooth((1.92f-elapsed)/.56f);
                    p.Stretch=Ink.Smooth((elapsed-1.73f)/.34f)*k;break;
                case 14: p.Hug=k;break;
                case 15: p.Helmet=k;break;
                case 16: p.Scowl=k;break;
                case 17: p.Yawn=k;p.Sit+=k;break;
                case 18: p.Stretch=k;break;
                case 19: p.Wave=k;break;
                case 20: p.Roll=720*Ink.Smooth(elapsed/Duration)%360;break;
                case 21: p.Spray=k;break;
                case 22: p.Working=p.Counting=k;p.Sit+=k;break;
                case 23: p.Oops=p.Shrug=k;break;
                case 26: p.Think=k;break;
                case 27: p.Bow=k*Ink.Smooth(elapsed/.91f)*Ink.Smooth((Duration-elapsed)/1.1f);break;
                case 25:
                    p.Wink=k; p.WinkPhase=elapsed/Duration; break;
                case 24:
                    PreviewTurn(p,elapsed,k);
                    float sprint=Ink.Smooth((elapsed-.56f)/.44f)*Ink.Smooth((1.88f-elapsed)/.46f);
                    p.Run=p.Glide=sprint;
                    p.Walk=k*(.48f+.52f*sprint);
                    p.Wind=-(.38f+.56f*sprint)*p.BodySide*k;
                    p.PreviewOffset*=1.88f;
                    p.Stride=elapsed*13.8f;
                    p.FinLift+=.42f*sprint;
                    p.Wave=k*Ink.Smooth((elapsed-2.03f)/.39f);break;
            }
            return p;
        }
    }
}
