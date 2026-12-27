using System;
using System.Drawing;
using System.Windows.Forms;

namespace DScursor
{
    internal sealed partial class Companion
    {
        Placement placement;
        Roaming route;
        Point? freeOrigin;
        Point home;
        double checkAreaAt;

        string ModeTitle {
            get { return prefs.Following?"跟随光标":prefs.Mode==Preferences.Fixed?"定点停留":"自由活动"; }
        }
        Point Feet() {
            return new Point((int)Math.Round(motion.X),(int)Math.Round(motion.Y));
        }
        void ChangeMode(int mode) {
            if(mode==Preferences.Fixed) {
                // Selecting the current pin a second time is how it can be moved.
                bool wasPaused=paused, reopen=panel.Visible;
                click.Stop();
                if(!paused) SetPaused(true);
                if(reopen) panel.Hide();
                var picker=new Placement(prefs);
                placement=picker;
                picker.FormClosed+=delegate {
                    placement=null;
                    if(closed) return;
                    if(picker.Selected.HasValue) {
                        prefs.Anchor=picker.Selected.Value;
                        prefs.Mode=Preferences.Fixed;
                        SetPaused(false);
                        Save();
                    } else {
                        if(!wasPaused) SetPaused(false);
                        if(reopen) OpenPanel();
                    }
                    panel.Invalidate();
                };
                picker.Show();
                return;
            }
            if(mode==prefs.Mode && !paused) return;
            if(mode==Preferences.Free && motion!=null) freeOrigin=Feet();
            if(!paused) SetPaused(true);
            prefs.Mode=mode;
            if(mode==Preferences.Free) panel.Hide();
            SetPaused(false);
            Save(); panel.Invalidate();
        }
        void SetDetachedArea(bool force=true) {
            Point raw=prefs.Mode==Preferences.Free ? freeOrigin??prefs.Anchor??Cursor.Position
                                                    : prefs.Anchor??Cursor.Position;
            Rectangle next=Screen.FromPoint(raw).WorkingArea;
            float nextDpi=MouseFeed.ScaleAt(raw);
            checkAreaAt=clock.Elapsed.TotalSeconds+1;
            if(!force && next==display && nextDpi==dpi) return;
            display=next; dpi=nextDpi;
            home=Placement.ClampPoint(raw,display,dpi*prefs.Scale);
            if(prefs.Mode==Preferences.Fixed) {
                motion.X=home.X; motion.Y=home.Y;
            } else {
                Point foot=Placement.ClampPoint(Feet(),display,dpi*prefs.Scale);
                motion.X=foot.X; motion.Y=foot.Y;
            }
        }
        void StartDetached() {
            // Leave the user's follow-mode preference intact, even after relaunch.
            pointer.Disable(); ring=0;
            motion=new Motion();
            if(prefs.Mode==Preferences.Free) {
                freeOrigin=freeOrigin??prefs.Anchor??Cursor.Position;
                motion.X=freeOrigin.Value.X; motion.Y=freeOrigin.Value.Y;
                route=new Roaming();
            } else {
                if(!prefs.Anchor.HasValue) prefs.Anchor=Cursor.Position;
                route=null;
            }
            SetDetachedArea();
            StepDetached(1/60f,clock.Elapsed.TotalSeconds);
            last=report=clock.Elapsed.TotalSeconds; frames=0; longest=0;
            tray.Text="DScursor · "+ModeTitle+" · 单击设置 · 双击暂停";
        }
        void StepDetached(float dt,double now) {
            if(now>=checkAreaAt) SetDetachedArea(false);
            float scale=dpi*prefs.Scale;
            if(route==null) motion.WanderTo(dt,home.X,home.Y,display,scale,false);
            else route.Step(motion,dt,display,scale);
            // The pet may be over our settings while the cursor is elsewhere.
            // Only hide it if it would obscure the controls.
            busy=inMenu || (panel.Visible && panel.ContainsFocus && panel.Bounds.IntersectsWith(
                Rectangle.Ceiling(new RectangleF(motion.X-85*scale,motion.Y-130*scale,170*scale,146*scale))));
            PaintLayers();
        }
    }
}
