using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DScursor
{
    // Paths and brush helpers shared by the animated rig and the settings artwork.
    internal sealed class Shape : IDisposable
    {
        internal readonly GraphicsPath Path = new GraphicsPath();
        float x, y;
        public Shape(float x, float y) { this.x=x; this.y=y; }
        public Shape L(float u, float v) { Path.AddLine(x,y,u,v); x=u; y=v; return this; }
        public Shape C(float ax,float ay,float bx,float by,float u,float v)
        { Path.AddBezier(x,y,ax,ay,bx,by,u,v); x=u; y=v; return this; }
        public Shape Z() { Path.CloseFigure(); return this; }
        public void Dispose() { Path.Dispose(); }
    }

    internal class Ink
    {
        protected readonly Graphics g;
        protected float opacity=1;
        protected Color Visible(Color color) { return opacity>=.999f?color:Color.FromArgb((int)(color.A*opacity),color); }
        public Ink(Graphics canvas) { g=canvas; }
        public static Color C(int hex) { return Color.FromArgb(unchecked((int)0xff000000)|hex); }
        public static Color A(int alpha,int hex) { return Color.FromArgb(Math.Max(0,Math.Min(255,alpha)),C(hex)); }
        protected static Shape M(float x,float y) { return new Shape(x,y); }
        protected static Pen RoundPen(Color color,float w)
        {
            var p=new Pen(color,w); p.StartCap=p.EndCap=LineCap.Round; p.LineJoin=LineJoin.Round; return p;
        }
        protected void Fill(Shape s,Color color,Color edge=default(Color),float width=0)
        {
            using(s) using(var b=new SolidBrush(Visible(color))) {
                g.FillPath(b,s.Path);
                if(width>0) using(var p=RoundPen(Visible(edge),width)) g.DrawPath(p,s.Path);
            }
        }
        protected void Grad(Shape s,Color top,Color bottom,Color edge=default(Color),float width=0)
        {
            using(s) {
                RectangleF rect=s.Path.GetBounds(); rect.Inflate(1,1);
                using(var b=new LinearGradientBrush(rect,Visible(top),Visible(bottom),90f)) g.FillPath(b,s.Path);
                if(width>0) using(var p=RoundPen(Visible(edge),width)) g.DrawPath(p,s.Path);
            }
        }
        protected void Line(Shape s,Color color,float width)
        { using(s) using(var p=RoundPen(Visible(color),width)) g.DrawPath(p,s.Path); }
        protected void Oval(float x,float y,float rx,float ry,Color color,Color edge=default(Color),float width=0)
        {
            using(var b=new SolidBrush(Visible(color))) g.FillEllipse(b,x-rx,y-ry,rx*2,ry*2);
            if(width>0) using(var p=RoundPen(edge,width)) g.DrawEllipse(p,x-rx,y-ry,rx*2,ry*2);
        }
        protected static Shape Box(float x,float y,float w,float h,float r)
        {
            float a=r*.448f;
            return M(x+r,y).L(x+w-r,y).C(x+w-a,y,x+w,y+a,x+w,y+r).L(x+w,y+h-r)
                .C(x+w,y+h-a,x+w-a,y+h,x+w-r,y+h).L(x+r,y+h).C(x+a,y+h,x,y+h-a,x,y+h-r)
                .L(x,y+r).C(x,y+a,x+a,y,x+r,y).Z();
        }
        protected static float Sin(double x) { return (float)Math.Sin(x); }
        protected static float Cos(double x) { return (float)Math.Cos(x); }
        protected static float Mix(float a,float b,float t) { return a+(b-a)*t; }
        protected static float Clamp(float a,float l,float h) { return Math.Min(h,Math.Max(l,a)); }
        internal static float Smooth(float x)
        { x=Clamp(x,0,1); return x*x*(3-2*x); }
    }
}
