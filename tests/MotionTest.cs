using System;
using System.Collections.Generic;
using System.Drawing;

namespace DScursor
{
    // Drive the simulation with synthetic coordinates, without installing a mouse hook.
    internal class MotionTest
    {
        const int Left=0x201, Up=0x202, Right=0x204, Middle=0x207, Wheel=0x20a, Horizontal=0x20e;
        const int Arrow=0, Hand=1, Text=2, Wait=3;
        static readonly Rectangle MainScreen = new Rectangle(0, 0, 1920, 1080);
        static readonly Rectangle Second = new Rectangle(-2560, -720, 2560, 1440);
        static readonly Point Center = new Point(960, 540);
        static int fps;
        static float Dt { get { return 1f / fps; } }

        static void Check(bool result, string message)
        {
            if (!result) throw new Exception(message + " at " + fps + " fps");
        }

        static void Advance(Motion m, float seconds, Point p, bool held = false)
        {
            for (int i = 0; i < (int)Math.Round(seconds * fps); i++)
                m.Step(Dt, p, MainScreen, 1, held);
        }

        static void Follow()
        {
            var m = new Motion();
            Advance(m, 1, Center);
            float initial = m.X;
            for (int i = 1; i <= fps; ++i)
                m.Step(Dt, new Point(Center.X + i * 90 / fps, Center.Y), MainScreen, 1, false);
            Check(m.Pet.Walk > .8f && m.Pet.Run < .1f && m.X - initial > 70, "slow walk");
            Point far = new Point(1770, 630);
            Advance(m, .3f, far);
            Check(m.Pet.Run > .8f && m.X < far.X - 200, "sprint with lag");
            Advance(m, .72f, far);
            Check(m.Pet.Wave>.1f, "wave after catching up");
            Advance(m, .78f, far);
            Check(m.Pet.Walk < .01f && m.Pet.Run < .01f && !m.Busy, "comes to rest");
            Check(Math.Abs(far.X - m.X - 70) < 2 && Math.Abs(m.Y - far.Y - 25) < 2, "rest offset");
            Advance(m, 2, Center);
            Check(m.Pet.Side < -.95f && m.X > Center.X + 55, "turn and keep hotspot clear");
        }

        static void Turning()
        {
            var m = new Motion();
            Advance(m, 1, Center);
            foreach (int direction in new[] { -1, 1 }) {
                Point target = new Point(Center.X + direction * 160, Center.Y);
                bool midway = false;
                for (int i = 0; i < fps / 2; i++) {
                    float before = m.Pet.Side;
                    m.Step(Dt, target, MainScreen, 1, false);
                    Check((m.Pet.Side - before) * direction >= -.001f, "turn without reversing");
                    Check((target.X - m.X) * direction > 55, "do not chase the old side across a stopped pointer");
                    float elapsed = (i + 1) * Dt;
                    if (elapsed < .46f) Check(m.Pet.Turn > 0, "do not snap to the end of a turn");
                    if (elapsed >= .50f) Check(m.Pet.Turn == 0, "complete the turn on time");
                    if (Math.Abs(m.Pet.Side) < .35f && m.Pet.Turn > .8f) {
                        midway = true;
                        Check((m.Pet.Side - m.Pet.HeadSide) * direction > 0 &&
                              (m.Pet.HeadSide - m.Pet.BodySide) * direction > 0 &&
                              (m.Pet.BodySide - m.Pet.TailSide) * direction > 0,
                              "eyes lead the head, body and tail");
                    }
                }
                Check(midway, "show a middle pose during a turn");
                Check(m.Pet.Side * direction > .99f && m.Pet.Turn < .01f, "finish turn");
            }
        }

        static void TurnStability()
        {
            var m = new Motion();
            Advance(m, 1, Center);
            for (int i = 0; i < 2 * fps; ++i) {
                Point p = new Point(Center.X + (i % 3 - 1) * 11, Center.Y + i % 2);
                m.Step(Dt, p, MainScreen, 1, false);
                Check(m.Pet.Side == 1 && m.Pet.Turn == 0, "ignore small direction changes");
            }
            // At 250% a one-pixel change falls inside the movement dead zone.
            m = new Motion();
            m.Step(Dt, Center, MainScreen, 2.5f, false);
            for (int i = 0; i < 2 * fps; ++i) {
                m.Step(Dt, new Point(Center.X - 1, Center.Y), MainScreen, 2.5f, false);
                Check(m.Pet.Side == 1, "a stopped pointer never accumulates reverse travel");
            }
            m = new Motion();
            Advance(m, 1, Center);
            Point left = new Point(Center.X - 160, Center.Y);
            Advance(m, .14f, left);
            Check(m.Pet.Side < .86f, "begin a turn before the second reversal");
            for (int i = 0; i < fps; ++i) {
                float side = m.Pet.Side, turn = m.Pet.Turn;
                m.Step(Dt, Center, MainScreen, 1, false);
                Check(m.Pet.Side >= side && m.Pet.Side - side < 8.4f * Dt &&
                      Math.Abs(m.Pet.Turn - turn) < 13.2f * Dt, "reverse smoothly from the current pose");
                if ((i + 1) * Dt > .2f) Check(m.Pet.Side == 1, "return without an extra turn at rest");
            }
        }

        static void TurnPath()
        {
            foreach (int y in new[] { Center.Y, 100 }) {
                var stoppedFish = new Motion();
                Advance(stoppedFish, 1, new Point(Center.X, y));
                Point stopped = new Point(Center.X - 50, y);
                for (int i = 0; i < fps; ++i) {
                    stoppedFish.Step(Dt, stopped, MainScreen, 1, false);
                    if (Math.Abs(stopped.X - stoppedFish.X) < 10)
                        Check(y == 100 ? stoppedFish.Y > y + 100 : stoppedFish.Y < y - 4,
                              "clear the hotspot when changing sides");
                }
                Check(stoppedFish.Pet.Side == -1 && Math.Abs(stoppedFish.X - stopped.X - 70) < 2 &&
                      Math.Abs(stoppedFish.Y - y - 25) < 2, "land on the new side after a short stop");
            }
            var m = new Motion();
            // A fast horizontal swipe passes the fish before she has to step over the pointer.
            Advance(m, 1, Center);
            for (int i = 1; i <= fps; ++i) {
                int drag = Math.Min(170, (int)Math.Round(i * Dt * 960));
                m.Step(Dt, new Point(Center.X - drag, Center.Y), MainScreen, 1, false);
                Check(Math.Abs(m.Y - Center.Y - 25) < 27, "no late hop after a fast swipe");
            }
            m = new Motion();
            Point p = new Point(Center.X + 115, Center.Y);
            Advance(m, 1, p);
            int turns = 0, direction = 1;
            for (int i = 1; i <= fps * 6; ++i) {
                double angle = Math.PI * i / fps;
                p = new Point(Center.X + (int)Math.Round(115 * Math.Cos(angle)),
                              Center.Y + (int)Math.Round(115 * Math.Sin(angle)));
                float old = m.Pet.Side;
                m.Step(Dt, p, MainScreen, 1, false);
                Check(Math.Abs(m.Pet.Side - old) <= 8.4f * Dt, "continuous turn while circling");
                if (Math.Abs(p.X - m.X) < 10)
                    Check(m.Y < p.Y || m.Y > p.Y + 100, "keep the hotspot clear while circling");
                if (m.Pet.Side * direction < 0) { ++turns; direction = -direction; }
            }
            Check(turns == 6, "two turns per complete circle");
            Advance(m, 1, p);
            Check(m.Pet.Side == 1 && m.Pet.Turn == 0, "no extra reversal after circling");
        }

        static void Idle()
        {
            var m = new Motion();
            // Sample either side of each deadline, then let the animation settle.
            int frame = 0;
            Action<float> until = seconds => {
                int target = (int)Math.Round(seconds * fps);
                for (; frame < target; ++frame) m.Step(Dt, Center, MainScreen, 1, false);
            };
            until(3.8f);
            Check(m.Pet.Sit > .95f && m.Pet.Rest == 0 && m.Pet.Lie == 0, "sit down and eat");
            until(15 - Dt);
            Check(m.Pet.Sit > .95f && m.Pet.Rest > .95f && m.Pet.Wonder == 0 && m.Pet.Lie == 0, "before 15 seconds");
            until(15 + Dt);
            Check(m.Pet.Wonder > 0, "start looking around at 15 seconds");
            until(16);
            Check(m.Pet.Wonder > .95f && m.Pet.Sit < .05f && m.Pet.Doze == 0, "look around standing up");
            until(18 - Dt);
            Check(m.Pet.Think == 0 && m.Pet.Bow == 0, "no early gesture");
            until(19);
            Check(m.Pet.Think > .98f && m.Pet.Bow == 0 && m.Pet.Sit < .05f, "think with hand on chin");
            until(23);
            Check(m.Pet.Think < .01f && m.Pet.Bow == 0, "release hand before bow");
            until(25);
            Check(m.Pet.Bow > .98f && m.Pet.Think < .01f, "curtsy while standing");
            until(27);
            Check(m.Pet.Bow < .01f && m.Pet.Wonder > .95f, "resume looking after bow");
            until(29);
            Check(m.Pet.Yawn > .85f && m.Pet.Wonder > .95f && m.Pet.Doze == 0, "yawn before dozing");
            until(30 - Dt);
            Check(m.Pet.Doze == 0 && m.Pet.Bubble == 0, "before 30 seconds");
            until(30 + Dt);
            Check(m.Pet.Doze > 0 && m.Pet.Bubble > 0, "start dozing with bubbles at 30 seconds");
            until(31);
            Check(m.Pet.Doze > .95f && m.Pet.Bubble > .95f && m.Pet.Sit > .95f &&
                m.Pet.Wonder < .05f && m.Pet.Yawn < .05f && !m.Sleeping, "doze upright");
            until(45 - Dt);
            Check(m.Pet.Doze > .95f && m.Pet.Lie == 0 && m.Pet.Sleep == 0, "before 45 seconds");
            until(45 + Dt);
            Check(m.Pet.Lie > 0 && m.Pet.Sleep > 0, "start lying down at 45 seconds");
            until(46);
            Check(m.Sleeping && !m.Busy && m.Pet.Lie > .95f && m.Pet.Bubble < .05f &&
                m.Pet.Doze < .05f, "sleep without bubbles");
            Advance(m, .3f, new Point(Center.X + 1, Center.Y));
            Check(m.Sleeping && m.Pet.Startle == 0, "ignore tiny movements while asleep");
            Point moved = new Point(Center.X + 20, Center.Y);
            Advance(m, .4f, moved);
            Check(!m.Sleeping && m.Pet.Startle > .9f && m.Pet.Stretch == 0, "startled awake by motion");
            Advance(m, .8f, moved);
            Check(m.Pet.Sleep < .01f && m.Pet.Lie < .01f && m.Pet.Sit < .01f &&
                m.Pet.Startle == 0, "recover after waking");
        }

        static void InterruptGestures()
        {
            foreach (int when in new[] {19, 25}) {
                var m = new Motion();
                Advance(m, when, Center);
                Advance(m, 1, new Point(Center.X+115,Center.Y));
                Check(m.Pet.Think < .01f && m.Pet.Bow < .01f && m.Pet.Wonder < .01f,
                    "mouse movement cancels idle gestures");
            }
        }

        static void SleepEdge()
        {
            var m = new Motion();
            const float zoom = 2.5f;
            m.Step(Dt, new Point(380, 540), MainScreen, zoom, false);
            for (int i=0; i<46*fps; i++) m.Step(Dt, new Point(368, 540), MainScreen, zoom, false);
            float x=m.X, side=m.Pet.Side;
            for (int i=0; i<fps; i++) m.Step(Dt, new Point(367, 540), MainScreen, zoom, false);
            Check(m.Sleeping && side==m.Pet.Side && Math.Abs(x-m.X)<.15f, "edge jitter cannot move a sleeping fish");
            for (int i=0; i<fps; i++) m.Step(Dt, new Point(350, 540), MainScreen, zoom, false);
            Check(!m.Sleeping && m.Pet.Side<-.95f && m.X>Center.X/2, "intentional motion wakes and turns at edge");
        }

        static void SampleThreshold()
        {
            float old=0;
            int mid=(int)Math.Round(Dt*1800+2);
            for (int d=mid-3; d<=mid+3; d++) {
                var m = new Motion();
                Advance(m,1,Center);
                float start=m.X;
                m.Step(Dt,new Point(Center.X+d, Center.Y),MainScreen,1,false);
                float delta=m.X-start;
                if(d>mid-3) Check(Math.Abs(delta-old)<.98f,"smooth transition from ordinary samples to long jumps");
                old=delta;
            }
        }

        static void Wake()
        {
            var m = new Motion();
            Advance(m, 31, Center);
            Point moved = new Point(Center.X + 20, Center.Y);
            Advance(m, .48f, moved);
            Check(m.Pet.Stretch > .8f && m.Pet.Startle == 0 && m.Pet.Doze < .05f, "stretch after a nap");
            Advance(m, 14, moved);
            Check(m.Pet.Wonder < .01f && m.Pet.Doze < .01f && !m.Sleeping, "motion resets the idle timer");
            Advance(m, 1.4f, moved);
            Check(m.Pet.Wonder > .95f && m.Pet.Doze < .01f, "look around again after 15 seconds of rest");
            Advance(m, 30, moved);
            Check(m.Sleeping, "sleep again after a nap");
            m.Input(Right, moved, 0);
            Advance(m, .35f, moved);
            Check(!m.Sleeping && m.Pet.Startle > .9f && m.Pet.Wink > .8f && m.Pet.Scowl == 0,
                  "wake and wink on right click");
        }

        static void Petting()
        {
            var m = new Motion();
            Advance(m, .8f, Center);
            Check(m.Pet.Shy == 0, "ordinary short pause");
            Point head = new Point((int)Math.Round(m.X), (int)Math.Round(m.Y) - 63);
            Advance(m, .38f, head);
            Check(m.Pet.Shy > .95f, "touch the head before the idle reaction");
            Advance(m, 3.4f, head);
            Check(m.Pet.Shy < .01f && m.Pet.Sit > .95f, "petting ends");
            var hover = new Motion();
            Advance(hover, 2.5f, Center);
            Check(hover.Pet.Shy > .95f && hover.Pet.Sit < .05f, "pause to blush");
            Advance(hover, 1.2f, Center);
            Check(hover.Pet.Shy < .01f && hover.Pet.Sit > .95f, "pause reaction yields to sitting");
        }

        static void Reactions()
        {
            foreach (int button in new[] { Left, Right, Middle })
            {
                var m = new Motion();
                Advance(m,.7f,Center);
                m.Input(button, Center, 0);
                if (button == Left) m.Input(Up, Center, 0);
                Advance(m, .25f, Center);
                Check((m.Pet.Meal > .9f) == (button == Left) && (m.Pet.Wink > .9f) == (button == Right) &&
                      (m.Pet.Helmet > .9f) == (button == Middle) && m.Pet.Scowl == 0, "button reaction " + button);
                Advance(m, 1.7f, Center);
                Check(m.Pet.Meal + m.Pet.Helmet + m.Pet.Wink + m.Pet.Scowl == 0 && !m.Held && !m.Busy, "reaction ends");
            }
            var fast = new Motion();
            for (int i = 0; i < 3; ++i) { fast.Input(Right, Center, 0); Advance(fast, .1f, Center); }
            Advance(fast, .2f, Center);
            Check(fast.Pet.Affection > .9f && fast.Pet.Hug>.9f && fast.Pet.Wink == 0, "hug and heart replace wink");
            Advance(fast, 1, Center);
            Check(fast.Pet.Affection == 0, "heart fades");
        }

        static void RightClickTiming()
        {
            var m = new Motion();
            Advance(m, 1, Center);
            m.Input(Right, Center, 0);
            for (int i = 1; i <= Math.Ceiling(1.4 * fps); ++i) {
                m.Step(Dt, Center, MainScreen, 1, false);
                double t = (double)i / fps;
                Check(m.Pet.Wink >= 0 && m.Pet.Wink <= 1 && m.Pet.Scowl == 0, "wink without scowl");
                if (t >= .22 && t <= 1) Check(m.Pet.Wink > .9f, "hold heart and wink");
                if (t > 1 && t < 1.32 - Dt) Check(m.Pet.Wink > 0, "finish the wink before fading out");
                if (t > 1.32 + .001) Check(m.Pet.Wink == 0, "wink ends at 1.32 seconds");
            }
            m.Input(Right, Center, 0, true);
            Advance(m, .25f, Center);
            Check(m.Pet.Scowl > .95f && m.Pet.Wink == 0, "Shift+right click scowls");
            Advance(m, 1, Center);
            Check(m.Pet.Scowl == 0 && m.Pet.Wink == 0 && !m.Busy, "scowl ends");
        }

        static void RightClickPriority()
        {
            foreach (bool shift in new[] { false, true }) {
                var m = new Motion();
                m.Input(Right, Center, 0, !shift);
                Advance(m, .25f, Center);
                m.Input(Right, Center, 0, shift);
                Advance(m, .25f, Center);
                Check(shift ? m.Pet.Scowl > .9f && m.Pet.Wink == 0 : m.Pet.Wink > .9f && m.Pet.Scowl == 0,
                      "changing Shift replaces the previous right-click pose");
                for (int n = 3; n <= 6; ++n) {
                    m.Input(Right, Center, 0, shift);
                    Advance(m, .25f, Center);
                    Check(m.Pet.Wink == 0 && m.Pet.Scowl == 0, "repeated clicks suppress both right-click poses");
                    if (n == 3) Check(m.Pet.Hug > .9f && m.Pet.Affection > .9f, "mixed right clicks count toward a hug");
                    if (n == 5) Check(m.Pet.Spray > .95f && m.Pet.Hug == 0, "right-click burst spouts");
                    if (n == 6) Check(m.Pet.Surrender > .95f && m.Pet.Affection == 0, "right-click burst surrenders");
                }
            }
        }

        static void Props()
        {
            for (int i = 0; i < ToyArt.Count; ++i) {
                var m = new Motion();
                m.Pet.Item = i;
                Advance(m, 1, Center);
                m.Input(Left, Center, 0);
                Advance(m, .25f, Center, true);
                Check(m.Pet.Meal>.95f && m.Pet.Item==i, "use prop " + i);
                Point p = new Point(Center.X + 50, Center.Y);
                Advance(m, .25f, p, true);
                Check(m.Held && m.Pet.Meal==0, "pursue prop " + i);
                m.Input(Up, p, 0);
                Advance(m, 3.5f, p);
                Check(!m.Held && m.Opacity==0 && m.Pet.Sit>.95f && m.Pet.Item==i, "settle with prop " + i);
            }
        }

        static void Burst()
        {
            var m = new Motion();
            for (int i = 1; i <= 6; ++i) {
                m.Input(Left, Center, 0);
                m.Input(Up, Center, 0);
                Advance(m, .12f, Center);
                if (i==5) Check(m.Pet.Spray>.95f && m.Pet.Hug==0, "spray at five clicks");
                if (i < 6) Check(m.Pet.Surrender == 0, "fewer than six clicks");
            }
            Advance(m, .25f, Center);
            Check(m.Pet.Surrender > .95f && m.Pet.Bubble > .95f && m.Pet.Peek == 0 &&
                m.Pet.Hug + m.Pet.Affection + m.Pet.Meal == 0, "six clicks override the hug");
            Advance(m, 1.55f, Center);
            Check(m.Pet.Peek > .95f && m.Pet.Surrender < .01f && m.Pet.Bubble < .05f, "peek after surrender");
            Advance(m, 1.8f, Center);
            Check(m.Pet.Peek < .01f && m.Pet.Surrender < .01f, "surrender ends");
            m.Input(Right, Center, 0);
            Advance(m, .25f, Center);
            Check(m.Pet.Wink > .95f && m.Pet.Scowl == 0 && m.Pet.Surrender < .01f, "ordinary clicks work again");
        }

        static void InterruptSpin()
        {
            // Interrupt from either side and while facing away. Include the
            // very first input sample as well as any wrap through zero.
            foreach (float t in new[] { .32f, .54f, .79f }) {
                var m = new Motion();
                m.Context(Wait, 0, false);
                Advance(m, t, Center);
                Check(m.Pet.SpinAngle > 30, "spin started before drag");
                m.Input(Left, Center, 0);
                Point target = new Point(Center.X + 80, Center.Y);
                for (int i = 0; i < (int)Math.Ceiling(.6f * fps); ++i) {
                    float before = m.Pet.SpinAngle;
                    m.Step(Dt, target, MainScreen, 1, true);
                    float d = Math.Abs(m.Pet.SpinAngle - before);
                    Check(Math.Min(d, 360 - d) <= 725 * Dt, "drag snaps the spin to the front");
                }
                Check(m.Held && m.Pet.SpinAngle == 0 && m.Pet.BusySpin < .01f, "drag takes over a spin");
            }
        }

        static void CursorHints()
        {
            var m = new Motion();
            m.Context(Hand, 0, false);
            m.Step(Dt, Center, MainScreen, 1, false);
            Check(m.Pet.Curious == 0, "ignore a one-frame hand cursor");
            Advance(m, .5f, Center);
            Check(m.Pet.Curious > .95f && m.Pet.Pencil == 0, "hand cursor");
            m.Context(Text, 0, false);
            Advance(m, .6f, Center);
            Check(m.Pet.Pencil > .95f && m.Pet.Curious < .01f, "text cursor");
            m.Context(Wait, 0, false);
            Advance(m, .6f, Center);
            Check(m.Pet.BusySpin > .95f && m.Pet.SpinAngle > 0 && m.Pet.Pencil < .01f, "busy cursor");
            m.Context(Arrow, 0, false);
            for (int i = 0; i < fps * 2; ++i) {
                float angle = m.Pet.SpinAngle;
                m.Step(Dt, Center, MainScreen, 1, false);
                float travel = m.Pet.SpinAngle - angle;
                if (travel < 0) travel += 360;
                Check(travel <= 550 * Dt, "no jump at the end of a spin");
                if (i < fps / 4) Check(m.Pet.BusySpin > .95f && travel > 0, "coast after loading");
            }
            Check(m.Pet.BusySpin < .01f && m.Pet.SpinAngle == 0, "spin finishes upright");
            m.Context(Text, 0, false);
            Advance(m, 3, Center);
            Check(m.Pet.Pencil < .01f && m.Pet.Sit > .95f, "stationary text cursor permits rest");
        }

        static void TypingAndErrors()
        {
            var m = new Motion();
            m.Context(Text, 1, false);
            Advance(m, 61, Center);
            Check(m.Pet.Working > .95f && m.Pet.Sit > .95f && m.Pet.Wonder == 0 && m.Pet.Doze == 0 &&
                m.Pet.Sleep == 0 && m.Pet.Pencil == 0, "typing keeps her awake, sitting and cheering");
            m.Context(Text, 1, true);
            Advance(m, .6f, Center);
            Check(m.Pet.Oops > .95f && m.Pet.Working < .01f, "error overrides typing");
            for (int i = 0; i < fps * 3; ++i) {
                m.Context(Text, 1, true);
                m.Step(Dt, Center, MainScreen, 1, false);
            }
            Check(m.Pet.Oops < .01f && m.Pet.Working > .95f, "same error does not restart every frame");
            m.Context(Text, 0, false);
            Advance(m, .6f, Center);
            Check(m.Pet.Working < .01f && m.Pet.Pencil > .95f, "typing stops");
            m.Context(Arrow, 0, true);
            Advance(m, .5f, Center);
            Check(m.Pet.Oops > .95f && m.Pet.Pencil < .01f, "new error retriggers the reaction");
        }

        static void PriorityAfterClick()
        {
            var m = new Motion();
            Advance(m,.65f,Center);
            m.Input(Left,Center,0); m.Input(Up,Center,0);
            Advance(m,.14f,Center);
            m.Context(Wait,0,false);
            Advance(m,.14f,Center);
            m.Context(Arrow,0,false);
            Advance(m,.20f,Center);
            Check(m.Pet.SpinAngle > 0 && m.Pet.BusySpin>.88f && m.Pet.Meal==0,"short page load overrides meal");
            Advance(m,1,Center);
            m.Context(Text,0,false);
            m.Input(Left,Center,0);m.Input(Up,Center,0);
            Advance(m,.5f,Center);
            Check(m.Pet.Pencil>.94f && m.Pet.Meal==0,"text focus overrides meal");
            m.Context(Text,1,false);
            Advance(m,.4f,Center);
            m.Context(Text,0,false);
            Advance(m,.2f,Center);
            Check(m.Pet.Working>.90f,"typing tolerates short gaps");
            m.Context(Text,1,false);
            Advance(m,2.8f,Center);
            Check(m.Pet.Counting>.97f && m.Pet.Sit>.95f && Math.Abs(m.X-Center.X)>94,"typing abacus and separation");
            m.Failure();
            Advance(m,.6f,Center);
            Check(m.Pet.Oops>.98f && m.Pet.Counting<.05f && m.Pet.Shrug==0,"error sign before shrug");
            Advance(m,1,Center);
            Check(m.Pet.Shrug>.95f && m.Pet.Oops>.95f,"second error reaction");
            Advance(m,1.2f,Center);
            Check(m.Pet.Shrug<.01f && m.Pet.Oops<.01f,"shrug ends");
        }

        static void DragPriority()
        {
            var drag = new Motion();
            Advance(drag, .6f, Center);
            drag.Input(Left, Center, 0);
            Advance(drag, .25f, new Point(Center.X + 80, Center.Y), true);
            var away = new Point(Center.X - 140, Center.Y);
            Advance(drag, .09f, away, true);
            Check(drag.Pet.ReachSide < -.6f && drag.Pet.BodySide > 0, "hands follow the toy before the body");
            drag.Input(Up, away, 0);
            Advance(drag, .25f, away);
            Check(!drag.Pet.ReachSide.HasValue, "release turn reach");
            foreach (int kind in new[] { Arrow, Hand, Text, Wait }) {
                var m = new Motion();
                m.Context(kind, kind == Arrow ? 1 : 0, false);
                Advance(m, .6f, Center);
                m.Input(Left, Center, 0);
                Point p = new Point(Center.X + 80, Center.Y);
                Advance(m, .1f, p, true);
                m.Context(kind, 1, true);
                m.Input(Wheel, p, 120);
                Advance(m, .6f, p, true);
                Pose a = m.Pet;
                Check(m.Held && a.Grip > .95f && m.ToyX == p.X && m.ToyY == p.Y &&
                    a.Surrender + a.Peek + a.Bubble + a.Working + a.Pencil + a.Curious +
                    a.BusySpin + a.SpinAngle + a.Shy + a.Oops + Math.Abs(a.Roll) < .05f, "drag priority " + kind);
                m.Input(Up, p, 0);
                Advance(m, .4f, p);
                Check(!m.Held && a.Oops > .95f, "error can display after release");
            }
        }

        static void DragButtons()
        {
            var m = new Motion();
            Advance(m, .6f, Center);
            // Start dragging on the sixth press, when a click would normally raise the flag.
            for (int n = 0; n < 5; ++n) {
                m.Input(Left, Center, 0); m.Input(Up, Center, 0);
                Advance(m, .1f, Center);
            }
            m.Input(Left, Center, 0);
            Advance(m, .2f, Center, true);
            Check(m.Pet.Surrender > .9f, "sixth press before drag");
            Point p = new Point(Center.X + 80, Center.Y);
            Advance(m, .6f, p, true);
            Check(m.Held && m.Pet.Grip > .95f && m.Pet.Surrender + m.Pet.Peek + m.Pet.Bubble < .02f,
                "drag cancels surrender");
            m.Input(Middle, p, 0);
            Advance(m, .3f, p, true);
            Check(m.Held && m.Pet.Helmet == 0, "middle button during drag");
            foreach (bool shift in new[] { false, true }) {
                m.Input(Right, p, 0, shift);
                Advance(m, .3f, p, true);
                Check(m.Held && m.Pet.Wink + m.Pet.Scowl + m.Pet.Hug == 0, "right button during drag, Shift=" + shift);
            }
            m.Input(Up, p, 0);
            Check(!m.Held, "mouse-up releases after mixed buttons");
        }

        static void SpacedClicks()
        {
            var m = new Motion();
            for (int n = 0; n < 2; ++n)
            {
                m.Input(Right, Center, 0);
                for (int i = 0; i < fps; ++i)
                    m.Step(Dt, new Point(960 + i, 540), MainScreen, 1, false);
            }
            m.Input(Right, Center, 0);
            Advance(m, .3f, Center);
            Check(m.Pet.Wink > .9f && m.Pet.Hug == 0 && m.Pet.Affection == 0,
                  "moving between distant clicks must not count as a triple click");
        }

        static void Rolls()
        {
            foreach (int id in new[] { Wheel, Horizontal })
            foreach (int delta in new[] { -120, 0, 120 })
            {
                var m = new Motion();
                m.Input(id, Center, delta);
                Advance(m, .25f, Center);
                Check(Math.Sign(m.Pet.Roll) == Math.Sign(delta), "wheel direction");
                Advance(m, .5f, Center);
                Check(m.Pet.Roll == 0, "roll finishes");
            }
            var queued = new Motion();
            queued.Input(Wheel, Center, 120);
            Advance(queued, .3f, Center);
            queued.Input(Wheel, Center, 120);
            queued.Input(Left, Center, 0);
            Advance(queued, .15f, new Point(980, 540), true);
            Check(queued.Held && queued.Pet.Roll == 0, "drag cancels queued roll");
        }

        static void ThrowToy()
        {
            var m = new Motion();
            m.Input(Left, Center, 0);
            Advance(m, .2f, new Point(961, 540), true);
            Check(!m.Held && m.Opacity == 0, "click jitter");
            Point cursor = Center;
            for (int i = 1; i <= fps; ++i)
            {
                cursor = new Point(Center.X + i * 400 / fps, Center.Y);
                m.Step(Dt, cursor, MainScreen, 1, true);
            }
            Check(m.Held && m.Opacity == 1 && m.ToyX == cursor.X && m.ToyY == cursor.Y &&
                  m.Pet.Grip > .95f && m.Angle != 0, "drag tracks pointer");
            m.Input(Up, cursor, 0);
            Advance(m, .2f, cursor);
            Check(!m.Held && m.ToyX > cursor.X + 20 && m.Opacity > .9f, "release momentum");
            Advance(m, .5f, cursor);
            Check(m.Opacity > 0 && m.Opacity < 1 && m.Pet.Grip < .01f, "fade");
            Advance(m, .7f, cursor);
            Check(m.Opacity == 0 && !m.Busy, "toy disappears");
            m.Input(Left, Center, 0);
            Advance(m, .2f, cursor, true);
            Advance(m, .1f, cursor);
            Check(!m.Held, "recover missing mouse-up");
        }

        static void MonitorChange()
        {
            var m = new Motion();
            m.Input(Left, Center, 0);
            Point release = new Point(-1200, -300);
            m.Step(Dt, release, Second, 2, true);
            Check(m.Held && m.ToyX == release.X && m.ToyY == release.Y, "drag across displays");
            m.Input(Up, release, 0);
            m.Step(Dt, release, Second, 2, false);
            Advance(m, .1f, Center);
            Check(m.Opacity > 0 && Second.Contains((int)m.ToyX, (int)m.ToyY), "released toy stays on its display");
        }

        static void ShakeAndEdges()
        {
            var m = new Motion();
            for (int i = 0; i < 8; ++i)
                Advance(m, .07f, new Point((i % 2 == 0) ? 840 : 1080, 540));
            Check(m.Pet.Dizzy > .8f, "rapid reversals");
            Advance(m, 2, Center);
            Check(m.Pet.Dizzy == 0 && m.Pet.Hop == 0, "dizziness clears");
            foreach (Rectangle screen in new[] { Second, MainScreen })
            foreach (float scale in new[] { .75f, 1, 1.5f, 2.5f })
            foreach (int x in new[] { screen.Left, screen.Right-1 })
            foreach (int y in new[] { screen.Top, screen.Bottom-1 })
            {
                for (int i = 0; i < fps * 2; ++i)
                {
                    m.Step(i == 0 ? 1 : Dt, new Point(x,y), screen, scale, false);
                    Check(m.X >= screen.Left && m.X < screen.Right && m.Y >= screen.Top && m.Y < screen.Bottom,
                          "stay on active display");
                }
                Check((x - m.X) * m.Pet.Side > 45 * scale, "face pointer at screen edge");
            }
        }

        public static int Main()
        {
            var failures = new List<string>();
            var checks = new Action[] { Follow, Turning, TurnStability, TurnPath, Idle, InterruptGestures, SleepEdge, SampleThreshold, Wake, Petting, Reactions,
                RightClickTiming, RightClickPriority, Props, Burst, SpacedClicks,
                CursorHints, InterruptSpin, TypingAndErrors, PriorityAfterClick, DragPriority, DragButtons, Rolls, ThrowToy, MonitorChange, ShakeAndEdges };
            int[] rates = { 15, 30, 60, 120, 144, 240, 480 };
            foreach (int rate in rates)
            {
                fps = rate;
                foreach (Action check in checks)
                    try { check(); } catch (Exception ex) { failures.Add(check.Method.Name + " - " + ex.Message); }
            }
            if (failures.Count > 0) {
                Console.Error.WriteLine(String.Join(Environment.NewLine, failures));
                return 1;
            }
            Console.WriteLine("PASS: {0} motion scenarios at {1} frame rates.", checks.Length, rates.Length);
            return 0;
        }
    }
}
