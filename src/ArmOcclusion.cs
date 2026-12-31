using System.Drawing.Drawing2D;

namespace DScursor
{
    internal sealed partial class WhalePet
    {
        GraphicsPath headCover;
        void ReleaseHeadCover() {
            if(headCover==null) return;
            headCover.Dispose(); headCover=null;
        }
        void BindHeadCover() {
            ReleaseHeadCover();
            // The fringe and chin cover the sleeves. Cuffs and fingertips keep
            // their foreground layer for the shy, thinking and waving gestures.
            using(var face=M(-24,-6).C(-25,-21,-19,-31,0,-31)
                .C(19,-31,25,-21,24,-6).C(24,10,14,17,0,17)
                .C(-14,17,-24,10,-24,-6).Z())
                headCover=(GraphicsPath)face.Path.Clone();
            using(var device=g.Transform) headCover.Transform(device);
        }
        void ExcludeHead() {
            if(headCover==null) return;
            using(var cover=(GraphicsPath)headCover.Clone()) using(var inverse=g.Transform) {
                inverse.Invert(); cover.Transform(inverse);
                g.SetClip(cover,CombineMode.Exclude);
            }
        }
    }
}
