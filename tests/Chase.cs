using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace DScursor
{
    // Offline replay. The only input to the desktop simulation is a sequence of points.
    internal sealed class Chase : Ink
    {
        const int Width = 432, Height = 176, Units = 5;
        // Both 60 and 50 fps sample the same trajectory on exact simulation ticks.
        const int Ticks = 300, End = 2250, Warmup = 242;
        readonly Motion motion = new Motion();
        // The camera frames the middle of the desktop, away from its side edges.
        readonly Rectangle desktop = new Rectangle(-130*Units, 0, (Width+260)*Units, Height*Units);
        readonly WhalePet fish;
        readonly Seaside beach;
        Point cursor;
        const int WanderTicks=14*Ticks;
        readonly Rectangle work=new Rectangle(0,0,Width*Units,Height*Units);
        readonly Roaming roaming=new Roaming(20);

        Chase(Graphics canvas) : base(canvas)
        {
            fish = new WhalePet(g, 0);
            beach = new Seaside(g);
        }

        static float Ease(float t, float start, float end)
        {
            return Smooth((t - start) / (end - start));
        }

        static Point PathAt(float t)
        {
            float walk = Ease(t, 0, 1.78f);
            float dash = .45f*Ease(t, 2.02f, 2.77f) + .55f*Ease(t, 2.46f, 2.93f);
            float coast = Ease(t, 2.24f, 4.69f);
            float home = .36f*Ease(t, 5.04f, 5.65f) + .64f*Ease(t, 5.44f, 5.85f);
            float x = 288 + 98*walk - 230*dash - 116*coast + 248*home;
            // Dip below the shoes at each reversal, leaving the expression visible.
            float y = 124 - 5*Sin(Math.PI*walk) + 6*Sin(Math.PI*coast)
                + 20*Sin(Math.PI*Ease(t, 2.07f, 2.90f)) + 20*Sin(Math.PI*Ease(t, 5.06f, 5.93f));
            return new Point((int)Math.Round(x*Units), (int)Math.Round(y*Units));
        }

        void Draw(int tick, Bitmap landscape, bool free)
        {
            // One full tide per loop. The pet keeps the simulation's own clock.
            if(free) {
                beach.Draw(tick/(float)Ticks,landscape);
                fish.Draw(motion.Pet,motion.X/Units,motion.Y/Units,.8f);
                return;
            }
            beach.Draw(5.2f*tick/End, landscape);
            fish.Draw(motion.Pet, motion.X/Units, motion.Y/Units, 1);
            float x = cursor.X/(float)Units, y = cursor.Y/(float)Units;
            Oval(x, y, 6.9f, 6.9f, A(205, 0x46171A));
            Oval(x, y, 5.8f, 5.8f, Color.White);
            Oval(x, y, 4.4f, 4.4f, C(0xF53537));
            Oval(x-1.6f, y-1.8f, 1.1f, 1.1f, Color.White);
        }

        void Render(Bitmap image, int scale, int fps, Stream output,bool free)
        {
            var area = new Rectangle(0, 0, image.Width, image.Height);
            var pixels = new byte[area.Width * area.Height * 4];
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            bool walked = false, outbound = false, inbound = false, braked = false, waved = false;
            int direction = 1, turns = 0;
            bool sat=false, resumed=false;
            if(free) { motion.X=80*Units; motion.Y=147*Units; }
            using (var landscape = Seaside.Landscape(scale)) {
                // Settle the follow spring and align the idle tail swing across the cut.
                for (int tick = free?0:-Warmup; tick < (free?WanderTicks:End); tick++) {
                    if(free) roaming.Step(motion,1f/Ticks,work,.8f*Units);
                    else {
                        cursor = PathAt(tick / (float)Ticks);
                        motion.Step(1f/Ticks, cursor, desktop, Units, false);
                    }
                    if (tick < 0 || tick % (Ticks / fps) != 0) continue;
                    Pose p = motion.Pet;
                    if (p.Side*direction < -.9f) { turns++; direction = -direction; }
                    walked |= turns == 0 && p.Walk > .85f && p.Run < .1f;
                    outbound |= turns == 1 && p.Run > .6f;
                    inbound |= turns == 2 && p.Run > .6f;
                    braked |= inbound && p.Brake > .4f;
                    waved |= braked && p.Wave > .65f && p.Walk < .1f;
                    float dx = (cursor.X-motion.X)/Units, dy = (cursor.Y-motion.Y)/Units + 63;
                    sat|=p.Sit>.94f;
                    resumed|=sat && p.Walk>.9f;
                    if (!free && dx*dx + dy*dy < 44*44) throw new InvalidOperationException("Cursor near face at tick " + tick);
                    Draw(tick, landscape,free);
                    var data = image.LockBits(area, ImageLockMode.ReadOnly, image.PixelFormat);
                    try { Marshal.Copy(data.Scan0, pixels, 0, pixels.Length); }
                    finally { image.UnlockBits(data); }
                    output.Write(pixels, 0, pixels.Length);
                }
            }
            if(free) {
                if(!walked || turns<2 || !sat || !resumed) throw new InvalidOperationException("Missing free walk, rest or restart.");
            } else if (!walked || !outbound || !inbound || !waved || turns != 2)
                throw new InvalidOperationException("Expected a walk, two turns, two sprints, braking and a wave.");
        }

        public static void Main(string[] args)
        {
            int fps = int.Parse(args[1]);
            bool free=args.Length>3 && args[3]=="free";
            int scale = fps == 60 ? 4 : 2;
            using (var image = new Bitmap(Width*scale, Height*scale, PixelFormat.Format32bppPArgb))
            using (var canvas = Graphics.FromImage(image)) {
                // Stream pixels directly into FFmpeg so no intermediate frame files are needed.
                string input = "-hide_banner -loglevel error -y -f rawvideo -pixel_format bgra -video_size "
                    + image.Width + "x" + image.Height + " -framerate " + fps + " -i pipe:0 -an ";
                var info = new ProcessStartInfo(args[0], input + args[2]) {
                    UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true
                };
                using (var encoder = Process.Start(info)) {
                    using (var stream = encoder.StandardInput.BaseStream)
                        new Chase(canvas).Render(image, scale, fps, stream,free);
                    encoder.WaitForExit();
                    if (encoder.ExitCode != 0) throw new InvalidOperationException("FFmpeg encoding failed.");
                }
            }
            Console.WriteLine("{0} frames at {1} fps", (free?WanderTicks:End)*fps/Ticks, fps);
        }
    }
}
