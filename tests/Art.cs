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
                new WhalePet(g,0).IconFace(n*.5f,n*.575f,n/98f);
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
                new WhalePet(g,0).Draw(p,n%6*200+100,n/6*193+165,1.26f);
            }
            b.Save(@"build\turn.png",ImageFormat.Png);
        }
    }
    static void Reactions() {
        int[] ids={25,16, 1,24,2,3,4,5, 6,7,8,9,14,21, 10,17,11,12,13,18, 0,15,19,20,22,23};
        using(var b=new Bitmap(1440,1275)) using(var g=Graphics.FromImage(b))
        using(var font=new Font("Microsoft YaHei UI",18,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var text=new SolidBrush(Ink.C(0x283B60))) using(var center=new StringFormat { Alignment=StringAlignment.Center }) {
            g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(Ink.C(0xF3F8FF));
            using(var band=new SolidBrush(Ink.C(0xE2F1FF))) for(int i=1;i<=3;i+=2) g.FillRectangle(band,0,255*i,1440,255);
            for(int i=0;i<ids.Length;i++) {
                int id=ids[i],x=i<2?170+i*720:120+240*((i-2)%6),y=i<2?0:255*(1+(i-2)/6);
                float t=id==1?Pose.TurnStart+Pose.TurnDuration*.88f:id==5?1.25f:id==20?.93f:id==8?.43f:id==9?.27f:id==10?2.24f:1.21f;
                var pose=Pose.Preview(id,t,t,0);
                new WhalePet(g,0).Draw(pose,x,y+205,id==5 || id==20?1.39f:1.5f);
                if(i<2) {
                    using(var big=new Font("Microsoft YaHei UI",32,FontStyle.Bold,GraphicsUnit.Pixel))
                    using(var pink=new SolidBrush(Ink.C(i==0?0xC73D73:0x226899)))
                        g.DrawString(Pose.Titles[id],big,pink,x+160,77);
                    g.DrawString(i==0?"单击鼠标右键":"按住 Shift 再单击右键",font,text,x+162,137);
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
                    new WhalePet(canvas,0).Draw(p,size/2,145,1);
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
            var fish=new WhalePet(g,0);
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
    public static void Main(string[] args) {
        if(args.Length!=0) CheckAnimations();
        TurnFrames();
        Reactions();
        DrawIcon();
        using(var b=new Bitmap(1250,696)) using(var g=Graphics.FromImage(b)) {
            g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.Clear(Ink.C(0xF2F9FF)); g.FillRectangle(Brushes.DarkSlateGray,0,464,1250,232);
            for(int i=0;i<3;i++) {
                var fish=new WhalePet(g,i); float h=209+232*i;
                fish.Draw(new Pose{Time=i==0?.1f:.38f,Side=1,Sit=1,Item=i},146,h,1.74f);
                if(i==0) fish.Draw(new Pose{Time=.6f,Side=-1,Walk=1,Run=1,Glide=.9f,Stride=1.5f,Wind=1,Trail=.95f,LookX=-1},356,h,1.59f);
                if(i==1) fish.Draw(new Pose{Time=.5f,Side=-1,Stretch=1},356,h,1.60f);
                if(i==2) fish.Draw(new Pose{Time=.4f,Side=-1,Wave=1},356,h,1.66f);
                fish.Draw(new Pose{Time=1,Side=1,Scowl=i==0?1:0,Helmet=i==1?1:0,Hug=i==2?1:0},620,h,1.65f);
                if(i==0) fish.Draw(new Pose{Time=2,Side=-1,Sit=1,Lie=1,Sleep=1},847,h,1.64f);
                if(i==1) fish.Draw(new Pose{Time=.56f,Side=-1,Sit=1,Yawn=1},847,h,1.64f);
                if(i==2) fish.Draw(new Pose{Time=.1f,Side=-1,Grip=1},847,h,1.64f);
                if(i==2) ToyArt.Draw(g,2,757,h-26,59,0);
                fish.Draw(new Pose{Time=.53f,Side=.9f,Meal=1,Item=i+3},1100,h,1.51f);
            }
            b.Save(@"build\poses.png",ImageFormat.Png);
        }
    }
}
}
