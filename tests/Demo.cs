using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace DScursor
{
    // Replay simulated local coordinates. No system hooks, input or cursor changes.
    internal sealed class Demo : Ink
    {
        const int Width = 432, Height = 176, Ticks = 100, FrameStep = Ticks / 20;
        const int Coin = 990, Onigiri = 1175, Gestures = 1355, Plush = 2610, End = 3210;
        const int TurnFrames = 130; // 2.6 s of motion at 50 Hz, replayed at 25 fps.
        const int SpinFrames = 100; // One complete revolution at half speed.
        const float Size = 1.14f;
        readonly Motion motion = new Motion();
        readonly Rectangle frame = new Rectangle(0, 0, Width, Height);
        readonly WhalePet fish;
        Point cursor;
        int click = -Ticks;
        bool pressed;

        Demo(Graphics canvas) : base(canvas) { fish = new WhalePet(g); }

        static float Ease(float time, float start, float duration)
        {
            return Smooth((time - start) / duration);
        }

        static float Gesture(float time, float start, float end, float fade = .17f)
        {
            return Ease(time, start, fade) - Ease(time, end - fade, fade);
        }

        static Point PathAt(float t)
        {
            float right = Ease(t, .10f, .55f), left = Ease(t, .76f, .94f);
            float toss = Ease(t, 1.85f, .85f);
            // Cross the pet briskly so the bowl passes from one hand to the other on each turn.
            float dragLeft = .35f*left + .65f*Ease(t, 1.09f, .28f);
            float dragRight = .15f*toss + .85f*Ease(t, 2.19f, .22f);
            float x = 288 + 86*right - 292*dragLeft + 206*dragRight;
            float y = 126 + 9*right + 4*left - 13*toss;
            y -= 6*Sin(Math.PI*right) + 11*Sin(Math.PI*left) + 7*Sin(Math.PI*toss);
            float hover = Gesture(t, 13.55f, 14.90f, .38f);
            x += 12*hover;
            y -= 11*hover;
            return new Point((int)Math.Round(x), (int)Math.Round(y));
        }

        void Step(int tick)
        {
            cursor = PathAt(tick / (float)Ticks);
            if (tick == 75 || tick == 300 || tick == 800 || tick == 812 || tick == 824 ||
                tick == Coin || tick == Onigiri) {
                pressed = true;
                click = tick;
                motion.Input(0x201, cursor, 0);
            }
            if (tick == 245 || tick == 308 || tick == 806 || tick == 818 || tick == 830 ||
                tick == Coin + 8 || tick == Onigiri + 8) {
                pressed = false;
                motion.Input(0x202, cursor, 0);
            }
            if (tick == 490 || tick == 662) {
                motion.Input(tick == 490 ? 0x207 : 0x204, cursor, 0);
                click = tick;
            }
            motion.Step(1f / Ticks, cursor, frame, Size, pressed);
        }

        // Compress the desktop's long idle waits and simulate changing cursor contexts.
        // Leave the opening chase, turns and mouse reactions to the live motion model.
        static void Sequence(Pose p, int tick)
        {
            float t = tick / (float)Ticks;
            p.Time = t;
            p.Item = tick < Coin ? 0 : tick < Onigiri ? 4 : tick < Gestures ? 2 : tick < Plush ? 0 : 3;
            p.Curious = Gesture(t, 13.60f, 14.72f);
            p.Wonder = p.Think = Gesture(t, 14.68f, 15.55f);
            p.Pencil = Gesture(t, 15.50f, 16.76f);
            p.Working = Gesture(t, 16.70f, 19.50f);
            p.Counting = Gesture(t, 18.13f, 19.48f);
            p.BusySpin = Gesture(t, 19.52f, 20.80f);
            p.SpinAngle = (360f * Smooth(Clamp((t - 19.52f) / 1.28f, 0, 1))) % 360f;
            p.Oops = Gesture(t, 20.78f, 22.45f);
            p.Shrug = Gesture(t, 21.60f, 22.45f);
            p.Spray = Gesture(t, 22.48f, 23.38f);
            p.Sit = Gesture(t, 16.55f, 19.53f, .26f);
            t -= 3.10f;
            p.Surrender = Gesture(t, 20.28f, 21.18f);
            p.Peek = Gesture(t, 21.18f, 21.98f);
            p.Shy = Gesture(t, 21.95f, 23.05f);

            p.Sit += Gesture(t, 23.02f, 27.70f, .37f);
            if (tick >= Plush) p.Meal = Gesture(t, 23.02f, 23.98f, .22f);
            p.Yawn = Gesture(t, 23.82f, 24.72f, .34f);
            p.Doze = Gesture(t, 24.70f, 25.80f, .24f);
            p.Lie = Gesture(t, 25.72f, 27.57f, .48f);
            p.Sleep = Gesture(t, 26.10f, 27.23f, .23f);
            p.Bubble = Math.Max(p.Surrender, p.Doze);
            p.Startle = Gesture(t, 27.31f, 27.97f, .16f);
            p.Stretch = Gesture(t, 27.92f, 28.87f, .32f);
        }

        void Draw(int tick)
        {
            Pose p = motion.Pet;
            Sequence(p, tick);
            if (tick == 120 && !motion.Held || tick == 310 && p.Meal < .5f ||
                tick == 530 && p.Helmet < .8f || tick == 700 && p.Wink < .8f ||
                tick == 875 && p.Hug < .8f || tick == 1050 && (p.Item != 4 || p.Meal < .9f) ||
                tick == 1250 && (p.Item != 2 || p.Meal < .9f) || tick == 1400 && p.Curious < .9f ||
                tick == 1510 && p.Think < .9f || tick == 1600 && p.Pencil < .9f ||
                tick == 1750 && (p.Working < .9f || p.Sit < .9f) || tick == 1880 && p.Counting < .9f ||
                tick == 2010 && p.BusySpin < .9f || tick == 2200 && p.Shrug < .9f || tick == 2290 && p.Spray < .9f ||
                tick == 2110 && p.Oops < .9f || tick == 2380 && p.Surrender < .9f ||
                tick == 2470 && p.Peek < .9f || tick == 2560 && p.Shy < .9f ||
                tick == 2660 && (p.Item != 3 || p.Meal < .9f) || tick == 2740 && p.Yawn < .9f ||
                tick == 2830 && (p.Doze < .9f || p.Sit < .9f || p.Bubble < .9f) ||
                tick == 2980 && (p.Sleep < .9f || p.Lie < .9f) ||
                tick == 3070 && p.Startle < .9f || tick == 3150 && p.Stretch < .9f)
                throw new InvalidOperationException("Missing pose at tick " + tick);
            fish.Draw(p, motion.X, motion.Y, Size);
            if (motion.Opacity > 0) {
                float radius = 18.5f * Size * motion.Opacity;
                Oval(motion.ToyX, motion.ToyY + radius, radius*.73f, 2.3f, A((int)(44*motion.Opacity), 0x503022));
                ToyArt.Draw(g, 0, motion.ToyX, motion.ToyY, 2*radius, motion.Angle);
            }
            if (!motion.Held) {
                float x = cursor.X, y = cursor.Y;
                float ripple = (tick - click)/30f;
                if (ripple < 1) {
                    float r = 6 + 12*Smooth(ripple);
                    Oval(x, y, r, r, Color.Transparent, A((int)(220*(1-ripple)), 0xF53537), 2);
                }
                Oval(x, y, 6.9f, 6.9f, A(205, 0x46171A));
                Oval(x, y, 5.8f, 5.8f, Color.White);
                Oval(x, y, 4.4f, 4.4f, C(0xF53537));
                Oval(x-1.6f, y-1.8f, 1.1f, 1.1f, Color.White);
            }
        }

        void DrawTurn(int index)
        {
            // Use the settings panel choreography, without the sit-down at either end.
            double phase = 2 * Math.PI * index / TurnFrames;
            var p = new Pose { Time = .295f + (float)phase / 3.1f };
            Pose.PreviewTurn(p, .10f + index / 50f, 1);
            fish.Draw(p, Width / 2 + (p.PreviewOffset + 17) * 1.35f, 153, 1.27f);
        }

        void DrawSpin(int index)
        {
            float cycle = index / (float)SpinFrames;
            var p = new Pose { Time = Pose.Cycle * cycle / 3.1f, Side = 0, BusySpin = 1, SpinAngle = cycle * 360 };
            fish.Draw(p, Width / 2, 151, 1.12f);
        }

        public static void Main(string[] args)
        {
            // Supersample the vector paths before GIF quantization. Cache the still scenery.
            using (var scene = new Bitmap(Width*3, Height*3))
            using (var source = new Bitmap(scene.Width, scene.Height))
            using (var result = new Bitmap(scene.Width/2, scene.Height/2, PixelFormat.Format24bppRgb))
            using (Graphics canvas = Graphics.FromImage(source))
            using (Graphics output = Graphics.FromImage(result))
            using (var sampling = new ImageAttributes())
            {
                using (Graphics landscape = Graphics.FromImage(scene)) {
                    landscape.ScaleTransform(3, 3);
                    new Seaside(landscape).Draw();
                }
                canvas.SmoothingMode = SmoothingMode.AntiAlias;
                canvas.PixelOffsetMode = PixelOffsetMode.HighQuality;
                output.InterpolationMode = InterpolationMode.HighQualityBicubic;
                output.PixelOffsetMode = PixelOffsetMode.HighQuality;
                sampling.SetWrapMode(WrapMode.TileFlipXY);
                var demo = new Demo(canvas);
                bool turn = args.Length > 1 && args[1] == "turn";
                bool spin = args.Length > 1 && args[1] == "spin";
                int count = spin ? SpinFrames : turn ? TurnFrames : End / FrameStep;
                int tick = -Ticks;
                for (int index = 0; index < count; index++) {
                    if (!turn && !spin) {
                        while (tick <= index * FrameStep) demo.Step(tick++);
                    }
                    canvas.ResetTransform();
                    canvas.DrawImageUnscaled(scene, 0, 0);
                    canvas.ScaleTransform(3, 3);
                    if (turn) demo.DrawTurn(index);
                    else if (spin) demo.DrawSpin(index);
                    else demo.Draw(index * FrameStep);
                    output.DrawImage(source, new Rectangle(0, 0, result.Width, result.Height),
                        0, 0, source.Width, source.Height, GraphicsUnit.Pixel, sampling);
                    string file = Path.Combine(args[0], index.ToString("D3") + ".png");
                    result.Save(file, ImageFormat.Png);
                }
                Console.WriteLine(count);
            }
        }
    }
}
