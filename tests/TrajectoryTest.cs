using System;
using System.Drawing;
using System.Globalization;

namespace DScursor
{
    // Pure simulation. All rates see the same pointer path in physical pixels.
    internal static class TrajectoryTest
    {
        const int Reference = 240, Seconds = 6;
        const double Tau = 2 * Math.PI;
        static readonly Rectangle Screen = new Rectangle(0, 0, 1920, 1080);

        static Point PointerAt(double time)
        {
            double walk = Math.Min(time, 2);
            double turn = Math.Max(0, Math.Min(time - 2, 1));
            double sprint = Math.Max(0, Math.Min(time - 3, 1));
            return new Point((int)Math.Round(1400 + 96*walk - 120*turn - 900*sprint),
                             (int)Math.Round(460 + 30*walk - 60*turn + 135*sprint));
        }

        struct Sample
        {
            public double X, Y, Phase;
        }

        static double Length(double x, double y) { return Math.Sqrt(x*x + y*y); }

        // Bounds reject NaN and infinity too. Spring positions can overshoot a unit target.
        static bool Valid(Motion m)
        {
            Pose p = m.Pet;
            return ((RectangleF)Screen).Contains(m.X, m.Y) && Math.Abs(p.Side) <= 1 &&
                   Math.Abs(p.HeadSide) <= 1 && Math.Abs(p.BodySide) <= 1 && Math.Abs(p.TailSide) <= 1 &&
                   Math.Abs(p.LookX) <= 1 && Math.Abs(p.LookY) <= 1 && Math.Abs(p.Pitch) <= 1 &&
                   Math.Abs(p.Wind) < 2 && Math.Abs(p.Trail) < 2 && Math.Abs(p.FinLift) < 3 && Math.Abs(p.Brake) < 2 &&
                   p.Turn >= 0 && p.Turn <= 1 && p.Stride >= 0 && p.Stride < Tau &&
                   p.Walk >= 0 && p.Walk <= 1 && p.Run >= 0 && p.Run <= 1 && p.Glide >= 0 && p.Glide <= 1;
        }

        static void Check(bool ok, string message, int rate, double time)
        {
            if (!ok) throw new Exception(String.Format(CultureInfo.InvariantCulture,
                "{0} Hz at {1:F3} s: {2}", rate, time, message));
        }

        static void Run(int rate, Sample[] reference)
        {
            var m = new Motion();
            Pose p = m.Pet;
            float dt = 1f / rate;
            // Allow initial placement to finish before measuring velocity or phase.
            for (int i = 0; i < rate; ++i) m.Step(dt, PointerAt(0), Screen, 1, false);
            if (rate == Reference) reference[0] = new Sample { X=m.X, Y=m.Y, Phase=p.Stride };
            double vx = 0, vy = 0, phase = p.Stride, peakCadence = 0, peakYaw = 0, peakAccel = 0;
            double positionSq = 0, positionPeak = 0, phasePeak = 0, drift = 0;
            double walkSq = 0, runSq = 0;
            int walks = 0, runs = 0;
            for (int i = 1; i <= Seconds*rate; ++i) {
                double t = (double)i / rate;
                double x = m.X, y = m.Y, side = p.Side, stride = p.Stride;
                double head = p.HeadSide, body = p.BodySide, tail = p.TailSide;
                m.Step(dt, PointerAt(t), Screen, 1, false);
                Check(Valid(m), "non-finite or out-of-range motion", rate, t);

                double oldVx = vx, oldVy = vy;
                vx = (m.X - x)*rate; vy = (m.Y - y)*rate;
                peakAccel = Math.Max(peakAccel, Length(vx-oldVx, vy-oldVy)*rate);
                double yaw = Math.Max(Math.Max(Math.Abs(p.Side-side), Math.Abs(p.HeadSide-head)),
                                     Math.Max(Math.Abs(p.BodySide-body), Math.Abs(p.TailSide-tail)));
                peakYaw = Math.Max(peakYaw, rate*yaw);
                // A backwards step or phase reset becomes an implausibly fast forward step.
                double advance = p.Stride - stride;
                if (advance < 0) advance += Tau;
                phase += advance;
                peakCadence = Math.Max(peakCadence, advance*rate);

                if (t > 1 && t <= 2) {
                    Check(p.Walk > .8 && p.Run < .1 && advance > 0, "interrupted walk", rate, t);
                    walkSq += (vx-96)*(vx-96) + (vy-30)*(vy-30);
                    ++walks;
                } else if (t > 3.5 && t <= 4) {
                    Check(p.Side < -.99 && p.Run > .8 && p.Glide > .8 && advance > 0,
                          "interrupted sprint after turn", rate, t);
                    runSq += (vx+900)*(vx+900) + (vy-135)*(vy-135);
                    ++runs;
                } else if (t > 5) {
                    drift += Length(vx, vy)/rate;
                    Check(p.Walk < .01 && p.Run < .01 && p.Glide < .01 && advance < .01*dt,
                          "gait did not settle", rate, t);
                }

                // Interpolate unwrapped phase and position at each frame, including 144 Hz.
                if (rate == Reference) {
                    reference[i] = new Sample { X=m.X, Y=m.Y, Phase=phase };
                    continue;
                }
                int index = i*Reference / rate;
                double f = (double)(i*Reference % rate) / rate;
                Sample a = reference[index], b = reference[Math.Min(index+1, Seconds*Reference)];
                double error = Length(m.X - (a.X + (b.X-a.X)*f), m.Y - (a.Y + (b.Y-a.Y)*f));
                positionSq += error*error;
                positionPeak = Math.Max(positionPeak, error);
                phasePeak = Math.Max(phasePeak, Math.Abs(phase - (a.Phase + (b.Phase-a.Phase)*f)));
            }

            double rms = Math.Sqrt(positionSq/(Seconds*rate));
            double walkError = Math.Sqrt(walkSq/walks), runError = Math.Sqrt(runSq/runs);
            Console.WriteLine(String.Format(CultureInfo.InvariantCulture,
                "{0,3} Hz | path RMS/peak {1:F2}/{2:F2} px | phase peak error {3:F2} rad | " +
                "max stride {4:F2} rad/s, yaw {5:F2}/s, accel {6:F0} px/s^2 | " +
                "walk/run velocity RMS error {7:F2}/{8:F2} px/s | rest drift {9:F3} px",
                rate, rms, positionPeak, phasePeak, peakCadence, peakYaw, peakAccel, walkError, runError, drift));
            Check(peakCadence <= 15.61 && phase > 3*Tau, "stride discontinuity or insufficient cycles", rate, Seconds);
            Check(peakYaw <= 8.4 && peakAccel < 12000, "abrupt turn or velocity change", rate, Seconds);
            Check(walkError < 4 && runError < 6, "unstable tracking at constant speed", rate, Seconds);
            Check(rms < 3 && positionPeak < 15 && phasePeak < .3, "diverged from 240 Hz", rate, Seconds);
            Point end = PointerAt(Seconds);
            Check(drift < .25 && Length(m.X-end.X-70, m.Y-end.Y-25) < 2 && !m.Busy,
                  "did not stop beside pointer", rate, Seconds);
        }

        public static int Main()
        {
            var reference = new Sample[Seconds*Reference + 1];
            bool passed = true;
            foreach (int rate in new[] { Reference, 30, 60, 120, 144 }) {
                try { Run(rate, reference); }
                catch (Exception ex) {
                    Console.Error.WriteLine(ex.Message);
                    if (rate == Reference) return 1; // Other runs require a complete reference trace.
                    passed = false;
                }
            }
            return passed ? 0 : 1;
        }
    }
}
