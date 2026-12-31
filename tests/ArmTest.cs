using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor
{
    internal static class ArmTest
    {
        static int failures;
        static void Check(bool ok,string message) {
            if(!ok) { Console.Error.WriteLine("FAIL: "+message);failures++; }
        }
        static float Length(float x,float y) { return (float)Math.Sqrt(x*x+y*y); }

        // Every preview action is replayed at 60 fps with the same eased pose
        // the settings panel and desktop use. Hands may travel quickly, but a
        // whole-arm reaction must never teleport from one pose to another.
        static void PreviewEasing() {
            const float dt=1/60f,cap=300f*dt+.06f;
            using(var b=new Bitmap(190,189)) using(var g=Graphics.FromImage(b)) {
                g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                for(int id=0;id<Pose.Titles.Length;id++) {
                    Pose previous=null;
                    float lx=0,ly=0,rx=0,ry=0,peak=0;
                    double travel=0;
                    for(int frame=0;frame<=171;frame++) {
                        float elapsed=frame/60f;
                        var pose=Pose.Preview(previous,id,elapsed,elapsed,0);
                        g.Clear(Color.Transparent);
                        new WhalePet(g).Draw(pose,95,139,1);
                        Check(pose.ArmSet[0] && pose.ArmSet[1],"preview "+Pose.Titles[id]+" did not ease both hands");
                        if(previous!=null) {
                            float dl=Length(pose.ArmX[0]-lx,pose.ArmY[0]-ly);
                            float dr=Length(pose.ArmX[1]-rx,pose.ArmY[1]-ry);
                            peak=Math.Max(peak,Math.Max(dl,dr));
                            travel+=dl+dr;
                        }
                        lx=pose.ArmX[0];ly=pose.ArmY[0];rx=pose.ArmX[1];ry=pose.ArmY[1];
                        previous=pose;
                    }
                    Check(!float.IsNaN(peak) && !float.IsInfinity(peak),"preview "+Pose.Titles[id]+" produced an invalid hand position");
                    Check(peak<=cap,"preview "+Pose.Titles[id]+" hand jumped "+peak.ToString("F2")+" units in one frame");
                    Check(travel>5,"preview "+Pose.Titles[id]+" arms barely moved ("+travel.ToString("F1")+")");
                }
            }
        }

        static void Trigger(Motion motion,int scenario,Point at) {
            switch(scenario) {
                case 1: motion.Input(0x204,at,0,false); break;               // heart + wink
                case 2: motion.Input(0x204,at,0,true); break;                // scowl
                case 3: motion.Input(0x207,at,0,false); break;               // bowl helmet
                case 4: motion.Input(0x201,at,0,false); break;               // meal
                case 5:
                    for(int i=0;i<3;i++) {
                        motion.Input(0x201,at,0,false); motion.Input(0x202,at,0,false);
                    }
                    break;                                                    // hug tail
                case 6: motion.Failure(); break;                             // oops sign
                case 7: motion.Context(2,1,false); break;                    // working
            }
        }

        // Drive the real follow-mode simulation through each reaction that
        // used to replace the resting arms in a single frame.
        static void LiveReactions() {
            const float dt=1/60f,cap=300f*dt+.06f;
            string[] names={"比心眨眼","鼓脸","顶铁盆","使用道具","抱尾巴","委屈举叉","打字加油"};
            var bounds=new Rectangle(0,0,1920,1080);
            var at=new Point(600,500);
            for(int scenario=1;scenario<=7;scenario++) {
                var motion=new Motion();
                using(var b=new Bitmap(190,189)) using(var g=Graphics.FromImage(b)) {
                    g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    float lx=0,ly=0,rx=0,ry=0,peak=0;
                    for(int frame=0;frame<=150;frame++) {
                        if(frame==60) Trigger(motion,scenario,at);
                        if(frame==100 && scenario==4) motion.Input(0x202,at,0,false);
                        motion.Step(dt,at,bounds,1f,false);
                        g.Clear(Color.Transparent);
                        new WhalePet(g).Draw(motion.Pet,95,139,1);
                        Check(motion.Pet.ArmSet[0] && motion.Pet.ArmSet[1],names[scenario-1]+" did not ease both hands");
                        if(frame>0) {
                            peak=Math.Max(peak,Math.Max(Length(motion.Pet.ArmX[0]-lx,motion.Pet.ArmY[0]-ly),
                                Length(motion.Pet.ArmX[1]-rx,motion.Pet.ArmY[1]-ry)));
                        }
                        lx=motion.Pet.ArmX[0];ly=motion.Pet.ArmY[0];rx=motion.Pet.ArmX[1];ry=motion.Pet.ArmY[1];
                    }
                    Check(peak<=cap,names[scenario-1]+" hand jumped "+peak.ToString("F2")+" units in one frame");
                    Check(peak>0.8f,names[scenario-1]+" arms did not react");
                }
            }
        }

        // Dragging the prop pulls both sleeves toward it, but the arms are short.
        // Run real left-button drags to the left, to the right, and one that
        // crosses the whole body; neither hand may stretch beyond a natural
        // chibi arm length from its shoulder, at any point of the drag or the
        // release that follows.
        static void DragReach() {
            const float dt=1/60f,cap=300f*dt+.06f,maxReach=29.5f,shoulderX=11.15f,shoulderY=-43.1f;
            var bounds=new Rectangle(0,0,1920,1080);
            string[] names={"向左拖动道具","向右拖动道具","转身后向左拖动道具"};
            for(int scenario=0;scenario<3;scenario++) {
                var motion=new Motion();
                var pt=new Point(700,500);
                int dir=scenario==1?1:-1;
                if(scenario==2) {
                    // She is already walking right when the toy is dragged across to the left.
                    pt=new Point(1200,500); motion.Step(dt,pt,bounds,1f,false);
                    pt=new Point(1100,500); motion.Step(dt,pt,bounds,1f,false);
                    for(int i=0;i<40;i++) { pt=new Point(pt.X-4,pt.Y); motion.Step(dt,pt,bounds,1f,false); }
                } else for(int i=0;i<30;i++) motion.Step(dt,pt,bounds,1f,false);
                motion.Input(0x201,pt,0,false);
                float lx=0,ly=0,rx=0,ry=0,peak=0,stretch=0;
                int held=0;
                using(var b=new Bitmap(190,189)) using(var g=Graphics.FromImage(b)) {
                    g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    for(int frame=0;frame<110;frame++) {
                        if(frame==70) motion.Input(0x202,pt,0,false);
                        if(frame<70) { pt=new Point(pt.X+dir*4,pt.Y); motion.Step(dt,pt,bounds,1f,true); }
                        else motion.Step(dt,pt,bounds,1f,false);
                        g.Clear(Color.Transparent);
                        new WhalePet(g).Draw(motion.Pet,95,139,1);
                        Check(motion.Pet.ArmSet[0] && motion.Pet.ArmSet[1],names[scenario]+" did not ease both hands");
                        if(frame>0) {
                            peak=Math.Max(peak,Math.Max(Length(motion.Pet.ArmX[0]-lx,motion.Pet.ArmY[0]-ly),
                                Length(motion.Pet.ArmX[1]-rx,motion.Pet.ArmY[1]-ry)));
                        }
                        lx=motion.Pet.ArmX[0];ly=motion.Pet.ArmY[0];rx=motion.Pet.ArmX[1];ry=motion.Pet.ArmY[1];
                        if(motion.Held && motion.Pet.Grip>.95f) {
                            held++;
                            stretch=Math.Max(stretch,Length(lx+shoulderX,ly-shoulderY));
                            stretch=Math.Max(stretch,Length(rx-shoulderX,ry-shoulderY));
                        }
                    }
                }
                Check(held>=20,names[scenario]+" never settled into the drag pose");
                Check(peak<=cap,names[scenario]+" hand jumped "+peak.ToString("F2")+" units in one frame");
                Check(peak>0.8f,names[scenario]+" arms did not react to the drag");
                Check(stretch<=maxReach,names[scenario]+" stretched an arm to "+stretch.ToString("F1")+" units from the shoulder");
            }
        }

        public static int Main() {
            PreviewEasing();
            LiveReactions();
            DragReach();
            if(failures==0) Console.WriteLine("PASS: arms ease through all preview actions and live reactions without teleporting, and stay short while dragging.");
            return failures==0?0:1;
        }
    }
}
