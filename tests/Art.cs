using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
namespace DScursor {
internal class Art {
    static void DrawIcon() {
        int[] sizes={16,24,32,48,64,128,256};
        var frames=new List<byte[]>();
        foreach(int n in sizes) {
            using(var b=new Bitmap(n,n)) using(var g=Graphics.FromImage(b)) using(var m=new MemoryStream()) {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                // The face spans about -40..40 horizontally and -41..22 vertically.
                float scale=n/84f;
                new WhalePet(g).IconFace(n*.5f,n*.5f+9.5f*scale,scale);
                b.Save(m,ImageFormat.Png); frames.Add(m.ToArray());
                if(n==128) b.Save(@"build\icon.png",ImageFormat.Png);
            }
        }
        using(var writer=new BinaryWriter(File.Create(@"build\DScursor.ico"))) {
            writer.Write((short)0); writer.Write((short)1); writer.Write((short)sizes.Length);
            int start=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++) {
                writer.Write((byte)sizes[i]); writer.Write((byte)sizes[i]); writer.Write((short)0);
                writer.Write((short)1); writer.Write((short)32); writer.Write(frames[i].Length); writer.Write(start);
                start+=frames[i].Length;
            }
            foreach(byte[] data in frames) writer.Write(data);
        }
    }
    static void TurnFrames() {
        using(var b=new Bitmap(1200,386)) using(var g=Graphics.FromImage(b)) {
            g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.Clear(Ink.C(0xECF7FF));
            for(int n=0;n<12;n++) {
                float t=Pose.TurnStart-.02f+n*(Pose.TurnDuration+.14f)/11;
                var p=Pose.Preview(1,t,t,0);
                new WhalePet(g).Draw(p,n%6*200+100,n/6*193+165,1.26f);
            }
            b.Save(@"build\turn.png",ImageFormat.Png);
        }
    }
    static void SpinFrames() {
        const int width=204,height=206;
        using(var b=new Bitmap(width*4,height*3)) using(var g=Graphics.FromImage(b)) {
            g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.Clear(Ink.C(0xECF7FF));
            for(int n=0;n<12;n++) {
                var p=new Pose { Time=n/12f, Side=0, BusySpin=1, SpinAngle=30*n };
                new WhalePet(g).Draw(p,width*(n%4+.5f),height*(n/4)+177,1.3f);
            }
            b.Save(@"build\spin.png",ImageFormat.Png);
        }
    }
    static void Reactions() {
        int[] ids={25,16,26,27, 1,24,2,3,4,5, 6,7,8,9,14,21, 10,17,11,12,13,18, 0,15,19,20,22,23};
        using(var b=new Bitmap(1440,1275)) using(var g=Graphics.FromImage(b))
        using(var font=new Font("Microsoft YaHei UI",18,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var text=new SolidBrush(Ink.C(0x283B60))) using(var center=new StringFormat { Alignment=StringAlignment.Center }) {
            g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(Ink.C(0xF3F8FF));
            using(var band=new SolidBrush(Ink.C(0xE2F1FF))) for(int i=1;i<=3;i+=2) g.FillRectangle(band,0,255*i,1440,255);
            for(int i=0;i<ids.Length;i++) {
                int id=ids[i],x=i<4?180+i*360:120+240*((i-4)%6),y=i<4?0:255*(1+(i-4)/6);
                float t=id==1?Pose.TurnStart+Pose.TurnDuration*.88f:id==5?1.43f:id==20?.93f:id==8?.43f:id==9?.27f:id==10?2.24f:1.21f;
                var pose=Pose.Preview(id,t,t,0);
                new WhalePet(g).Draw(pose,x,y+205,id==5 || id==20?1.39f:1.5f);
                if(i<4) {
                    string[] hints={"鼠标右键","Shift + 右键","闲置 18 秒","闲置 24 秒"};
                    using(var big=new Font("Microsoft YaHei UI",21,FontStyle.Bold,GraphicsUnit.Pixel))
                        g.DrawString(Pose.Titles[id]+"  ·  "+hints[i],big,text,x,212,center);
                } else g.DrawString(Pose.Titles[id],font,text,x,y+218,center);
            }
            b.Save(@"build\reactions.png",ImageFormat.Png);
        }
    }
    static void CheckTurnContinuity() {
        // Compare nearly identical times across the old front/back mirror boundary.
        const int size=180;
        using(var before=new Bitmap(size,size)) using(var after=new Bitmap(size,size)) {
            foreach(float start in new[]{Pose.TurnStart,Pose.TurnStart+Pose.TurnInterval}) foreach(bool drag in new[]{false,true}) {
                foreach(var b in new[]{before,after}) using(var canvas=Graphics.FromImage(b)) {
                    canvas.SmoothingMode=SmoothingMode.AntiAlias;
                    canvas.Clear(Ink.C(0xECF7FF));
                    float t=start+Pose.TurnDuration*.5f+(b==before?-.00001f:.00001f);
                    Pose p=Pose.Preview(1,t,t,0);
                    if(drag) p.Grip=1;
                    new WhalePet(canvas).Draw(p,size/2,145,1);
                }
                int change=0;
                for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                    Color a=before.GetPixel(x,y), b=after.GetPixel(x,y);
                    change+=Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B);
                }
                double mean=change/(3.0*size*size);
                if(mean>.25) throw new InvalidOperationException("Turn snaps at center: "+mean);
            }
        }
        Console.WriteLine("PASS: no mirror jump in either direction, walking and dragging.");
    }
    static void CheckAnimations() {
        CheckTurnContinuity();
        using(var b=new Bitmap(190,189)) using(var g=Graphics.FromImage(b)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            var fish=new WhalePet(g);
            for(int i=0;i<Pose.Titles.Length;i++) for(int frame=0;frame<=32;frame++) {
                float t=Pose.Duration*frame/32;
                g.Clear(Color.Transparent);
                var pose=Pose.Preview(i,t,t,frame%ToyArt.Count);
                fish.Draw(pose,95,139,1);
                for(int j=0;j<b.Height;j++) {
                    if(b.GetPixel(j,0).A>0 || b.GetPixel(j,b.Height-1).A>0 ||
                       b.GetPixel(0,j).A>0 || b.GetPixel(b.Width-1,j).A>0)
                        throw new InvalidOperationException("Clipped preview "+Pose.Titles[i]+" at "+t);
                }
            }
        }
        Console.WriteLine("PASS: {0} animated previews, 33 frame samples per action.",Pose.Titles.Length);
    }
    static void FixReview() {
        using(var b=new Bitmap(960,350)) using(var g=Graphics.FromImage(b))
        using(var font=new Font("Microsoft YaHei UI",20,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var text=new SolidBrush(Ink.C(0x283B60)))
        using(var center=new StringFormat { Alignment=StringAlignment.Center }) {
            g.Clear(Ink.C(0xECF7FF));g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            var poses=new[]{
                new Pose { Time=1.21f,Side=0,Peek=1 },
                new Pose { Time=1.21f,Side=0,Sit=1,Doze=1,Bubble=1 },
                new Pose { Time=.85f,BusySpin=1,SpinAngle=145 }
            };
            string[] names={"袖子位于脸后，手掌扶盆","并膝侧收坐姿","转圈时尾巴随朝向移动"};
            for(int i=0;i<poses.Length;i++) {
                new WhalePet(g).Draw(poses[i],160+320*i,280,1.9f);
                g.DrawString(names[i],font,text,160+320*i,310,center);
            }
            b.Save(@"build\fixes.png",ImageFormat.Png);
        }
    }
    static void PoseSheet() {
        // Keep scale and shoe baselines constant, starting with the front reference pose.
        var poses=new[] {
            new Pose { Side=0 },
            new Pose { Time=.45f, Side=1, Curious=1, LookX=1 },
            new Pose { Time=.6f, Side=-1, Walk=1, Run=1, Glide=1, Stride=1.5f,
                       Wind=1, Trail=.95f, FinLift=.42f, LookX=-1 },
            new Pose { Time=.4f, Side=-1, Wave=1 },

            new Pose { Time=.38f, Side=.65f, Meal=1, Item=2 },
            new Pose { Time=.8f, Side=0, Sit=1, Working=1, Counting=1 },
            new Pose { Time=.72f, Side=-.7f, Scowl=1 },
            new Pose { Time=.66f, Side=0, Wink=1, WinkPhase=.54f },

            new Pose { Time=.5f, Side=1, Stretch=1 },
            new Pose { Time=.36f, Side=.5f, Hug=1 },
            new Pose { Time=.7f, Side=-.5f, Sit=1, Doze=1, Bubble=1 },
            new Pose { Time=2, Side=-1, Sit=1, Lie=1, Sleep=1 }
        };
        const int columns=4, width=360, height=312;
        using(var b=new Bitmap(columns*width,height*((poses.Length+columns-1)/columns)))
        using(var g=Graphics.FromImage(b))
        using(var sky=new LinearGradientBrush(new Rectangle(0,0,b.Width,b.Height),Ink.C(0xF8FBFF),Ink.C(0xDCF1FF),90f)) {
            g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.FillRectangle(sky,0,0,b.Width,b.Height);
            var fish=new WhalePet(g);
            for(int i=0;i<poses.Length;i++)
                fish.Draw(poses[i],(i%columns+.5f)*width,i/columns*height+268,2.1f);
            b.Save(@"build\poses.png",ImageFormat.Png);
        }
    }
    public static void Main(string[] args) {
        if(args.Length!=0) CheckAnimations();
        TurnFrames();
        SpinFrames();
        Reactions();
        DrawIcon();
        PoseSheet();
        FixReview();
    }
}
}
