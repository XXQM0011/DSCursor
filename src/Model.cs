using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace DScursor
{
    // Joint coordinates are in the artist's 1624 x 724 turnaround. The source
    // stays embedded so the same rig is available in the EXE and offline demos.
    internal sealed partial class WhalePet
    {
        const float Unit=1/6.45f;
        sealed class Part
        {
            readonly Bitmap normal,small;
            readonly RectangleF area;
            public Part(Bitmap sheet, Shape boundary, float x, float y, Action<Graphics> paint=null) {
                using(boundary) {
                    var region=Rectangle.Ceiling(boundary.Path.GetBounds());
                    region.Inflate(3,3);
                    normal=new Bitmap(region.Width,region.Height,PixelFormat.Format32bppPArgb);
                    area=new RectangleF((region.X-x)*Unit,(region.Y-y)*Unit,normal.Width*Unit,normal.Height*Unit);
                    using(var c=Graphics.FromImage(normal)) {
                        c.TranslateTransform(-region.X,-region.Y);
                        c.SetClip(boundary.Path);
                        c.DrawImageUnscaled(sheet,0,0);
                        if(paint!=null) {
                            c.SmoothingMode=SmoothingMode.AntiAlias;
                            paint(c);
                        }
                    }
                }
                // Prefilter once. Downsampling the full texture per frame causes
                // moving lace and the gold embroidery to shimmer at desktop size.
                small=new Bitmap((normal.Width+2)/3,(normal.Height+2)/3,PixelFormat.Format32bppPArgb);
                using(var c=Graphics.FromImage(small)) {
                    c.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    c.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    c.DrawImage(normal,new Rectangle(0,0,small.Width,small.Height));
                }
            }
            public void Draw(Graphics g,bool hi,float alpha) {
                if(alpha<=.001f) return;
                var image=hi?normal:small;
                if(alpha>=.999f) { g.DrawImage(image,area);return; }
                var m=new ColorMatrix { Matrix33=alpha };
                using(var attrs=new ImageAttributes()) {
                    attrs.SetColorMatrix(m);
                    PointF[] points={new PointF(area.Left,area.Top),new PointF(area.Right,area.Top),new PointF(area.Left,area.Bottom)};
                    g.DrawImage(image,points,new RectangleF(0,0,image.Width,image.Height),GraphicsUnit.Pixel,attrs);
                }
            }
        }
        sealed partial class Rig
        {
            public readonly Part face,tuft,eyeL,eyeR,shoe,cuff,hair,fluke,sideFoot;
            public Rig() {
                using(var stream=typeof(Rig).Assembly.GetManifestResourceStream("DScursor.whale.png"))
                using(var sheet=new Bitmap(stream)) {
                    if(sheet.Width!=1624 || sheet.Height!=724) throw new InvalidOperationException("Unexpected character sheet dimensions");
                    // The loop of hair overlaps the headband at its root.
                    tuft=new Part(sheet,M(120,3).L(270,3).L(260,58).L(249,73).L(248,61).L(232,50).L(171,49).L(163,83).L(145,87).L(120,87).Z(),251,62);
                    face=new Part(sheet,M(72,225).L(72,92).L(137,87).L(149,86).L(159,82).L(174,74).L(190,51)
                        .L(224,47).L(241,54).L(251,60).L(265,51).L(287,37).L(470,100).L(469,253)
                        .L(459,268).L(450,271).L(424,279).L(415,279).L(418,303).C(420,349,392,357,386,387).C(375,419,359,440,390,431)
                        .C(385,449,333,450,337,412).L(341,377).L(302,383).L(275,386).L(256,386)
                        .L(230,385).L(185,378).L(182,398).C(187,432,166,459,126,430)
                        .C(156,435,151,414,139,397).L(112,369).L(99,344).L(84,329).L(70,320)
                        .L(59,293).L(55,270).L(60,210).Z(),255,278,ClearFace);
                    eyeL=new Part(sheet,LeftEye(),197,317);
                    eyeR=new Part(sheet,RightEye(),314,317);
                    // Use the unobstructed wave on the back for both trailing locks.
                    hair=new Part(sheet,M(1365,260).L(1485,282).C(1495,291,1510,309,1516,323).L(1533,333).L(1556,339)
                        .L(1564,338).L(1619,373).L(1617,556).L(1543,566).L(1529,563).L(1521,559)
                        .L(1511,552).L(1502,539).C(1490,571,1448,591,1413,571).C(1394,587,1370,584,1365,582).Z(),1365,277);
                    // Legs are cut below the flounce. The stockings extend under it at run time.
                    shoe=new Part(sheet,M(182,641).L(203,644).L(222,647).L(247,645).L(251,701).L(178,701).Z(),217,682);
                    cuff=new Part(sheet,M(728,505).L(790,505).L(795,541).L(781,554).L(760,557).L(740,553).L(731,541).Z(),762,541);
                    fluke=new Part(sheet,M(383,544).L(403,529).C(400,506,415,497,438,476).C(448,477,457,504,457,532)
                        .C(469,533,490,553,506,544).C(497,584,455,602,417,575).L(397,568).Z(),410,559);
                    sideFoot=new Part(sheet,M(731,642).L(750,645).L(774,644).L(799,637).L(800,706).L(707,706).L(709,655).L(731,654).Z(),761,682);
                    BuildViews(sheet);
                }
            }
            static Shape LeftEye() {
                return M(145,305).L(161,295).L(174,281).L(204,275).L(214,295).L(223,310).L(221,345)
                    .L(178,346).L(161,326).L(156,310).Z();
            }
            static Shape RightEye() {
                return M(280,303).L(293,276).L(323,276).L(344,291).L(366,301).L(354,311)
                    .L(348,328).L(334,346).L(290,346).Z();
            }
            static void ClearFace(Graphics c) {
                // Underpainting hidden by the moving lashes on the open-eye pose.
                using(var skin=new LinearGradientBrush(new Point(0,271),new Point(0,351),C(0xFFF4ED),C(0xFFECE6)))
                using(var left=LeftEye()) using(var right=RightEye()) {
                    c.FillPath(skin,left.Path); c.FillPath(skin,right.Path);
                }
                using(var fringe=new SolidBrush(C(0x414E8B)))
                using(var left=M(141,305).L(163,291).L(153,309).L(159,327).Z())
                using(var right=M(344,289).L(369,300).L(348,330).L(356,308).Z()) {
                    c.FillPath(fringe,left.Path);c.FillPath(fringe,right.Path);
                }
                using(var b=new SolidBrush(C(0xFDEFE9))) c.FillEllipse(b,247,357,16,10);
            }
        }
        static readonly Rig Model=new Rig();
        bool high;
        void PartAt(Part part,float x=0,float y=0,float angle=0,float sx=1,float sy=1,float alpha=1) {
            if(alpha<=.001f || Math.Abs(sx)<.001f || Math.Abs(sy)<.001f) return;
            var s=g.Save();g.TranslateTransform(x,y);
            if(angle!=0) g.RotateTransform(angle);
            if(sx!=1 || sy!=1) g.ScaleTransform(sx,sy);
            part.Draw(g,high,alpha*opacity);
            g.Restore(s);
        }
        void BeginModel() {
            using(var m=g.Transform) {
                var e=m.Elements;
                high=e[0]*e[0]+e[1]*e[1]>6.25f;
            }
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.InterpolationMode=InterpolationMode.Bilinear;
        }
    }
}
