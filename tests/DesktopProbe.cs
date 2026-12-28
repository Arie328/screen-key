using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace ScreenKey
{
    // Run separately in an interactive desktop. Uses temporary preferences only.
    internal static class DesktopProbe
    {
        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(System.Drawing.Point p);
        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")]
        static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        static void Wait(int ms)
        {
            var frame = new System.Windows.Threading.DispatcherFrame();
            using (var end = new Forms.Timer
            {
                Interval = ms
            }

            )
            {
                end.Tick += (s, e) => frame.Continue = false;
                end.Start();
                System.Windows.Threading.Dispatcher.PushFrame(frame);
            }
        }

        static void Require(bool value, string message)
        {
            if (!value)
                throw new Exception(message);
            Console.WriteLine("PASS " + message);
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetProcessTimes(IntPtr process, out long creation, out long exit, out long kernel, out long user);
        static long CpuTime(Process process)
        {
            long creation, exit, kernel, user;
            if (!GetProcessTimes(process.Handle, out creation, out exit, out kernel, out user))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            return kernel + user;
        }

        static void SampleTime(string mode, int ms)
        {
            var p = Process.GetCurrentProcess();
            var cpu = CpuTime(p);
            var clock = Stopwatch.StartNew();
            Wait(ms);
            clock.Stop();
            p.Refresh();
            var elapsed = (CpuTime(p) - cpu) / 10000.0;
            Console.WriteLine("{0}: {1:F1}s, CPU {2:F0}ms ({3:F3}% of one logical CPU), working set {4:F1} MiB", mode, clock.Elapsed.TotalSeconds, elapsed, 100 * elapsed / clock.Elapsed.TotalMilliseconds, p.WorkingSet64 / 1048576d);
        }

        [STAThread]
        static int Main()
        {
            try
            {
                return Run();
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e.Message);
                return 1;
            }
        }

        static int Run()
        {
            using (var current = Process.GetCurrentProcess())
            {
                long before = CpuTime(current);
                var calibration = Stopwatch.StartNew();
                while (calibration.ElapsedMilliseconds < 250)
                    System.Threading.Thread.SpinWait(1000);
                double used = (CpuTime(current) - before) / 10000.0;
                Console.WriteLine("CPU counter calibration: busy-loop 250ms, measured {0:F1}ms", used);
                Require(used >= 15, "CPU accounting advances under load");
            }

            var prefs = Preferences.Default();
            prefs.Left = 72;
            prefs.Top = 95;
            prefs.Keys.Single(k => k.Code == (int)Forms.Keys.W).Code = (int)Forms.Keys.F24;
            using (var other = new Forms.Form
            {
                Text = "键映 · 前台窗口验证",
                StartPosition = Forms.FormStartPosition.Manual,
                Location = new System.Drawing.Point(0, 0),
                Size = new System.Drawing.Size(680, 460)
            }

            )
            {
                other.Show();
                other.Activate();
                Wait(400);
                var foregroundBefore = GetForegroundWindow();
                var overlay = new Overlay(prefs);
                overlay.Show();
                overlay.UpdateLayout();
                Wait(300);
                try
                {
                    var hwnd = new WindowInteropHelper(overlay).Handle;
                    int ex = GetWindowLong(hwnd, -20);
                    Require((ex & 0x08000028) == 0x08000028, "topmost, transparent to mouse and no activation");
                    var stack = (StackPanel)((StackPanel)overlay.Content).Children[0];
                    var tile = stack.Children.OfType<StackPanel>().SelectMany(row => row.Children.OfType<Border>()).Single(b => (int)b.Tag == (int)Forms.Keys.F24);
                    var point = tile.PointToScreen(new Point(tile.ActualWidth / 2, tile.ActualHeight / 2));
                    var hit = WindowFromPoint(new System.Drawing.Point((int)point.X, (int)point.Y));
                    Require(hit == other.Handle && GetForegroundWindow() == foregroundBefore, "pointer/focus validation: hit=" + hit + ", target=" + other.Handle + ", before=" + foregroundBefore + ", after=" + GetForegroundWindow() + ", overlay=" + hwnd);
                    var idle = tile.Background;
                    keybd_event((byte)Forms.Keys.F24, 0, 0, UIntPtr.Zero);
                    try
                    {
                        Wait(400);
                        Require(idle != tile.Background, "background key down");
                    }
                    finally
                    {
                        keybd_event((byte)Forms.Keys.F24, 0, 2, UIntPtr.Zero);
                    }

                    Wait(400);
                    Require(idle == tile.Background, "background key release");
                    other.Hide();
                    Wait(1000);
                    SampleTime("Visible idle", 12000);
                    overlay.Hide();
                    Wait(400);
                    SampleTime("Hidden", 12000);
                    overlay.Show();
                    Wait(300);
                    Require(overlay.IsVisible, "overlay resumes");
                }
                finally
                {
                    overlay.Close();
                }

                // Replay state changes locally, without sending input to the user's foreground application.
                prefs.Theme = PeachTheme.Name;
                bool pressed = false;
                var replay = new Overlay(prefs, k => pressed && (k == (int)Forms.Keys.F24 || k == 1));
                using (var input = new Forms.Timer
                {
                    Interval = 50
                }

                )
                {
                    replay.Show();
                    Wait(500);
                    int changes = 0;
                    input.Tick += (s, e) =>
                    {
                        pressed = !pressed;
                        replay.Poll();
                        changes++;
                    };
                    input.Start();
                    SampleTime("Peach, continuous keyboard and mouse (local replay)", 12000);
                    input.Stop();
                    replay.Close();
                    Console.WriteLine("Replayed state changes: " + changes);
                }
            }

            return 0;
        }
    }
}
