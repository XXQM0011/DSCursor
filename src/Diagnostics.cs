using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DScursor
{
    // Self-test runs without installing mouse hooks or replacing system cursors.
    internal static class Diagnostics
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int id, IntPtr w, IntPtr l);

        static void Require(bool ok, string step) {
            if (!ok) throw new InvalidOperationException(step);
        }
        static void CheckWindow(IntPtr h) {
            // No activation, layered, tool window, transparent, topmost.
            const int styles = 0x080800A8;
            Require(IsWindowVisible(h) && (GetWindowLong(h, -20) & styles) == styles, "overlay styles");
            Require(SendMessage(h, 0x84, IntPtr.Zero, IntPtr.Zero) == new IntPtr(-1), "hit test");
            Require(SendMessage(h, 0x21, IntPtr.Zero, IntPtr.Zero) == new IntPtr(3), "mouse activation");
        }
        static string CheckLayers() {
            IntPtr h1, h2;
            int x = SystemInformation.VirtualScreen.Left - 700;
            var timer = new Stopwatch();
            const int frames = 180;
            double[] cost = new double[frames];
            using (var pet = new Layer()) using (var toy = new Layer()) {
                h1 = pet.WindowHandle; h2 = toy.WindowHandle;
                var pose = new Pose { Walk = 1, Run = 1, Glide = 1, Wind = -1, FinLift = .45f, Trail = -.9f, LookX = 1 };
                for (int i = 0; i <= frames; i++) {
                    long start = Stopwatch.GetTimestamp();
                    pose.Time = i / 60f; pose.Stride = pose.Time * 14.6f;
                    new WhalePet(pet.Begin(206, 206)).Draw(pose, 103, 160, 1);
                    ToyArt.Draw(toy.Begin(86, 86), i % ToyArt.Count, 43, 43, 46, i * 6);
                    pet.Present(x + i, 0, 255); toy.Present(x + i + 250, 44, 197);
                    if (i != 0) {
                        cost[i-1] = (Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
                        continue;
                    }
                    CheckWindow(h1); CheckWindow(h2);
                    pet.Hide();
                    Require(!IsWindowVisible(h1) && IsWindowVisible(h2), "separate visibility");
                    timer.Start();
                }
                timer.Stop();
                CheckWindow(h1);
            }
            Require(!IsWindow(h1) && !IsWindow(h2), "release layer windows");
            Array.Sort(cost);
            return string.Format("{0} offscreen fish + toy frames, mean {1:F2} ms, p95 {2:F2} ms, max {3:F2} ms",
                frames, timer.Elapsed.TotalMilliseconds/frames, cost[frames*95/100-1], cost[frames-1]);
        }
        static void CheckPreferences(string output) {
            string file = Path.Combine(output, Guid.NewGuid().ToString("N") + ".txt");
            string current = file + ".current";
            try {
                var pref = new Preferences { Size = 0, Toy = 4, Mode = Preferences.Fixed, Anchor = new Point(-1600,275), Laser = false, Economy = true };
                Require(pref.Save(file), "save preferences");
                pref.Toy = 5;
                Require(pref.Save(file), "replace preferences");
                var read = Preferences.Read(file);
                Require(read.Size == 0 && read.Toy == 5 && read.Mode==Preferences.Fixed && read.Anchor==new Point(-1600,275) && !read.Laser && read.Economy,
                    "read preferences");
                File.AppendAllText(file, "coat=2" + Environment.NewLine);
                var migrated = Preferences.Read(current, file);
                Require(migrated.Mode == Preferences.Fixed && migrated.Anchor == read.Anchor && !migrated.Laser && migrated.Economy &&
                    migrated.Size == read.Size && migrated.Toy == read.Toy, "import previous preferences");
                migrated.Mode = Preferences.Free;
                Require(migrated.Save(current) && Preferences.Read(current, file).Mode == Preferences.Free &&
                    Preferences.Read(file).Mode == Preferences.Fixed, "prefer current settings and preserve previous settings");
                Require(!File.ReadAllText(current).Contains("coat="), "omit obsolete setting on save");
            }
            finally {
                File.Delete(file); File.Delete(file + ".new");
                File.Delete(current); File.Delete(current + ".new");
            }
        }
        public static int Run(string output) {
            string log = null;
            try {
                Directory.CreateDirectory(output);
                log = Path.Combine(output, "test.log");
                using (var image = new Bitmap(PanelArt.Width*3/2, PanelArt.Height*3/2)) {
                    using (var g = Graphics.FromImage(image)) {
                        g.ScaleTransform(1.5f, 1.5f);
                        new PanelArt(g, new Preferences(), false, -1, -1)
                            .Draw(new Pose { Time = .38f, Sit = .83f, Side = 1 }, 0, 0);
                    }
                    image.Save(Path.Combine(output, "settings.png"), ImageFormat.Png);
                }
                CheckPreferences(output);
                string result = CheckLayers();
                File.WriteAllText(log, "PASS  settings.png, preferences, migration, click-through, hide/show, cleanup\r\n" + result);
                return 0;
            }
            catch (Exception e) {
                try { if (log != null) File.WriteAllText(log, "FAIL  " + e); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                return 1;
            }
        }
    }
}
