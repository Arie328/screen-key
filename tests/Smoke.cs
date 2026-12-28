using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace ScreenKey
{
    static class Smoke
    {
        static void Check(bool result, string name)
        {
            if (!result)
                throw new Exception(name);
            Console.WriteLine("PASS " + name);
        }

        static void Click(Settings settings, string name)
        {
            var button = settings.Control<Button>(name);
            if (!button.IsEnabled)
                throw new Exception("Disabled action: " + name);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(System.Drawing.Point point);
        static void PumpInput()
        {
            for (int i = 0; i < 4; i++)
            {
                System.Threading.Thread.Sleep(12);
                Forms.Application.DoEvents();
            }
        }

        // Opt-in desktop integration test. Drive a held pointer only over our own window.
        static void Drag(Settings f, Slider slider, bool fromThumb)
        {
            var track = (System.Windows.Controls.Primitives.Track)slider.Template.FindName("PART_Track", slider);
            var original = Forms.Cursor.Position;
            Func<double, System.Drawing.Point> pointAt = fraction =>
            {
                var half = track.Thumb.ActualWidth / 2;
                var p = track.PointToScreen(new Point(half + (track.ActualWidth - 2 * half) * fraction, track.ActualHeight / 2));
                return new System.Drawing.Point((int)Math.Round(p.X), (int)Math.Round(p.Y));
            };
            var start = pointAt(fromThumb ? (slider.Value - slider.Minimum) / (slider.Maximum - slider.Minimum) : 0.18);
            var handle = new System.Windows.Interop.WindowInteropHelper(f).Handle;
            if (WindowFromPoint(start) != handle || Forms.Control.MouseButtons != Forms.MouseButtons.None)
                throw new Exception("Test slider is covered or the mouse is busy at " + start + " (expected window " + handle + ", found " + WindowFromPoint(start) + ").");
            Forms.Cursor.Position = start;
            PumpInput();
            mouse_event(2, 0, 0, 0, UIntPtr.Zero);
            try
            {
                PumpInput();
                foreach (var fraction in new[]
                {
                    0.37,
                    0.72,
                    0.51,
                    1.0,
                    0.0
                }

                )
                {
                    Forms.Cursor.Position = pointAt(fraction);
                    PumpInput();
                    var expected = slider.Minimum + (slider.Maximum - slider.Minimum) * fraction;
                    if (!slider.IsMouseCaptured || Math.Abs(expected - slider.Value) > 1)
                        throw new Exception("Drag failed on " + slider.Name + " at " + fraction + ": " + slider.Value + ", captured=" + slider.IsMouseCaptured + ", cursor=" + Forms.Cursor.Position + ", expected=" + pointAt(fraction));
                }
            }
            finally
            {
                mouse_event(4, 0, 0, 0, UIntPtr.Zero);
                PumpInput();
                Forms.Cursor.Position = original;
            }

            Check(!slider.IsMouseCaptured, slider.Name + (fromThumb ? " thumb" : " track") + " drag, reverse, endpoints and release");
        }

        static void Capture(Settings settings, string path)
        {
            settings.UpdateLayout();
            var root = (FrameworkElement)settings.Content;
            var image = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth), (int)Math.Ceiling(root.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            image.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using (var stream = File.Create(path))
                encoder.Save(stream);
        }

        static byte[] OverlayPng(Overlay overlay)
        {
            overlay.UpdateLayout();
            var visual = (FrameworkElement)overlay.Content;
            var image = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(visual.ActualWidth * 2)), Math.Max(1, (int)Math.Ceiling(visual.ActualHeight * 2)), 192, 192, PixelFormats.Pbgra32);
            image.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                return stream.ToArray();
            }
        }

        static IEnumerable<FrameworkElement> Tiles(DependencyObject obj)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
            {
                var c = VisualTreeHelper.GetChild(obj, i);
                var element = c as FrameworkElement;
                if (element != null && element.Tag is int && (int)element.Tag != 0)
                    yield return element;
                foreach (var tile in Tiles(c))
                    yield return tile;
            }
        }

        static byte[] MousePng(Overlay overlay)
        {
            overlay.UpdateLayout();
            var mouse = ((StackPanel)overlay.Content).Children.OfType<Canvas>().Single();
            var image = new RenderTargetBitmap((int)mouse.ActualWidth * 3, (int)mouse.ActualHeight * 3, 288, 288, PixelFormats.Pbgra32);
            var drawing = new DrawingVisual();
            var bounds = new Rect(0, 0, mouse.ActualWidth, mouse.ActualHeight);
            var brush = new VisualBrush(mouse)
            {
                Stretch = Stretch.Uniform
            };
            using (var context = drawing.RenderOpen())
                context.DrawRectangle(brush, null, bounds);
            image.Render(drawing);
            var pixels = new byte[image.PixelWidth * image.PixelHeight * 4];
            image.CopyPixels(pixels, image.PixelWidth * 4, 0);
            Check(pixels.Where((value, index) => index % 4 == 3).Any(alpha => alpha != 0), "mouse preview contains visible pixels");
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using (var output = new MemoryStream())
            {
                encoder.Save(output);
                return output.ToArray();
            }
        }

        static void CatMouseStates(Overlay overlay, Preferences prefs, HashSet<int> down, string previewPath)
        {
            int[] codes = { 1, 2, 4 };
            string[] names = { "idle", "left", "right", null, "middle", null, null, null };
            var states = new byte[8][];
            for (int mask = 0; mask < 8; mask++)
            {
                down.Clear();
                for (int slot = 0; slot < 3; slot++)
                    if ((mask & (1 << slot)) != 0)
                        down.Add(codes[slot]);
                overlay.Poll();
                states[mask] = OverlayPng(overlay);
                if (previewPath != null && names[mask] != null)
                    File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(previewPath), "cat-mouse-" + names[mask] + ".png"), MousePng(overlay));
            }

            Check(states.Select(Convert.ToBase64String).Distinct().Count() == 8, "mochi cat has eight distinct mouse combinations");
            for (int from = 0; from < 8; from++)
                for (int to = 0; to < 8; to++)
                {
                    foreach (int mask in new[] { from, to })
                    {
                        down.Clear();
                        for (int slot = 0; slot < 3; slot++)
                            if ((mask & (1 << slot)) != 0)
                                down.Add(codes[slot]);
                        overlay.Poll();
                    }

                    if (!states[to].SequenceEqual(OverlayPng(overlay)))
                        throw new Exception("Mochi cat mouse transition " + from + " -> " + to);
                }
            Check(true, "mochi cat all 64 press and release transitions");

            for (int mask = 0; mask < 8; mask++)
            {
                down.Clear();
                for (int slot = 0; slot < 3; slot++)
                    prefs.Buttons[slot] = (mask & (1 << slot)) != 0;
                overlay.Rebuild();
                var idle = OverlayPng(overlay);
                var mouseCodes = Tiles((DependencyObject)overlay.Content).Select(tile => (int)tile.Tag).Where(code => code < 8).OrderBy(code => code);
                var enabledCodes = codes.Where((code, slot) => prefs.Buttons[slot]).OrderBy(code => code);
                if (!mouseCodes.SequenceEqual(enabledCodes))
                    throw new Exception("Mochi cat enabled mouse buttons " + mask);
                for (int slot = 0; slot < 3; slot++)
                    if (!prefs.Buttons[slot])
                        down.Add(codes[slot]);
                overlay.Poll();
                if (!idle.SequenceEqual(OverlayPng(overlay)))
                    throw new Exception("Mochi cat disabled mouse button changed the face " + mask);
            }
            Check(true, "mochi cat respects every left, right and middle button selection");
            down.Clear();
            prefs.Buttons[0] = prefs.Buttons[1] = prefs.Buttons[2] = true;
            overlay.Rebuild();
        }

        [STAThread]
        static int Main(string[] args)
        {
            var p = Preferences.Default();
            var down = new HashSet<int>();
            var overlay = new Overlay(p, down.Contains);
            bool changed = false;
            string cache = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.xml");
            var f = new Settings(p, overlay, () => changed = true);
            try
            {
                overlay.Show();
                overlay.UpdateLayout();
                f.Show();
                Forms.Application.DoEvents();
                Check(KeyboardNotifications.ResolveKey(16, 0x2a, 0) == 160 && KeyboardNotifications.ResolveKey(16, 0x36, 0) == 161 && KeyboardNotifications.ResolveKey(17, 0x1d, 2) == 163 && KeyboardNotifications.ResolveKey(18, 0x38, 0) == 164 && KeyboardNotifications.ResolveKey(255, 0, 0) == 0, "raw keyboard left/right modifiers and invalid packet filtering");
                var keys = Tiles((DependencyObject)overlay.Content).ToArray();
                Check(keys.Length == 20, "17 keyboard tiles plus 3 mouse tiles");
                var w = (Border)keys.Single(k => (int)k.Tag == 87);
                var idle = w.Background;
                down.Add(87);
                overlay.Poll();
                Check(w.Background != idle, "press highlight");
                down.Clear();
                overlay.Poll();
                Check(w.Background == idle, "release highlight");
                if (args.Contains("--drag"))
                {
                    f.Topmost = true;
                    f.Activate();
                    PumpInput();
                    foreach (string name in new[]
                    {
                        "Alpha",
                        "Zoom"
                    }

                    )
                    {
                        Drag(f, f.Control<Slider>(name), true);
                        Drag(f, f.Control<Slider>(name), false);
                    }
                }
                else if (args.Length == 1)
                    Capture(f, args[0]);
                var themes = f.Control<Panel>("ThemeCards");
                ((RadioButton)themes.Children[3]).IsChecked = true;
                var peachParts = Tiles((DependencyObject)overlay.Content).ToDictionary(k => (int)k.Tag);
                down.Add(87);
                down.Add(1);
                overlay.Poll();
                var left = (System.Windows.Shapes.Path)peachParts[1];
                var right = (System.Windows.Shapes.Path)peachParts[2];
                Check(left.Fill != right.Fill && peachParts[87] is Canvas, "peach keycaps and independent mouse highlight");
                if (args.Length == 1 && args[0] != "--drag")
                {
                    overlay.UpdateLayout();
                    var visual = (FrameworkElement)overlay.Content;
                    var image = new RenderTargetBitmap((int)Math.Ceiling(visual.ActualWidth * 2), (int)Math.Ceiling(visual.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
                    image.Render(visual);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(image));
                    using (var output = File.Create(Path.Combine(Path.GetDirectoryName(args[0]), "theme-4.png")))
                        encoder.Save(output);
                }

                down.Clear();
                overlay.Poll();
                Check(left.Fill == right.Fill && peachParts.Count == 20, "peach released layout and key count");
                for (int themeIndex = 4; themeIndex < Preferences.Themes.Length; themeIndex++)
                {
                    ((RadioButton)themes.Children[themeIndex]).IsChecked = true;
                    var idleImage = OverlayPng(overlay);
                    Check(Tiles((DependencyObject)overlay.Content).Count() == 20, p.Theme + " mapped key count");
                    down.Add(87);
                    overlay.Poll();
                    var keyDownImage = OverlayPng(overlay);
                    Check(!idleImage.SequenceEqual(keyDownImage), p.Theme + " keyboard shape feedback");
                    down.Add(1);
                    overlay.Poll();
                    var bothDownImage = OverlayPng(overlay);
                    Check(!keyDownImage.SequenceEqual(bothDownImage), p.Theme + " independent left mouse feedback");
                    if (args.Length == 1 && args[0] != "--drag")
                    {
                        File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(args[0]), "theme-" + (themeIndex + 1) + ".png"), bothDownImage);
                        if (themeIndex == 4 || themeIndex == 7 || themeIndex == 11)
                            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(args[0]), "mouse-" + (themeIndex + 1) + ".png"), MousePng(overlay));
                    }

                    down.Clear();
                    overlay.Poll();
                    Check(idleImage.SequenceEqual(OverlayPng(overlay)), p.Theme + " release restores original pixels");
                    foreach (int button in new[]
                    {
                        2,
                        4
                    }

                    )
                    {
                        down.Add(button);
                        overlay.Poll();
                        Check(!idleImage.SequenceEqual(OverlayPng(overlay)), p.Theme + " mouse button " + button);
                        down.Clear();
                        overlay.Poll();
                    }

                    if (themeIndex == 4)
                        CatMouseStates(overlay, p, down, args.Length == 1 && args[0] != "--drag" ? args[0] : null);

                    p.Buttons[3] = p.Buttons[4] = true;
                    overlay.Rebuild();
                    Check(Tiles((DependencyObject)overlay.Content).Count() == 22, p.Theme + " optional mouse side buttons");
                    var sidesIdle = OverlayPng(overlay);
                    foreach (int side in new[]
                    {
                        5,
                        6
                    }

                    )
                    {
                        down.Add(side);
                        overlay.Poll();
                        Check(!sidesIdle.SequenceEqual(OverlayPng(overlay)), p.Theme + " independent side button " + side);
                        down.Clear();
                        overlay.Poll();
                    }

                    p.Buttons[3] = p.Buttons[4] = false;
                    p.Mouse = false;
                    overlay.Rebuild();
                    Check(Tiles((DependencyObject)overlay.Content).Count() == 17, p.Theme + " keyboard-only layout");
                    p.Mouse = true;
                    overlay.Rebuild();
                    var wBinding = p.Keys.Single(k => k.Code == 87);
                    string originalLabel = wBinding.Label;
                    wBinding.Label = "跳跃与互动";
                    overlay.Rebuild();
                    var text = Tiles((DependencyObject)overlay.Content).Single(e => (int)e.Tag == 87);
                    Check(text.DesiredSize.Width > 43, p.Theme + " custom Chinese label sizes the keycap");
                    wBinding.Label = originalLabel;
                }

                f.Control<Slider>("Alpha").Value = 47;
                f.Control<Slider>("Zoom").Value = 140;
                ((RadioButton)f.Control<Panel>("ThemeCards").Children[2]).IsChecked = true;
                Check(changed && overlay.Opacity == 0.47 && p.Scale == 140 && p.Theme == Preferences.Themes[2], "live appearance controls");
                Check(f.Control<System.Windows.Shapes.Rectangle>("Preview").Opacity == 0.47, "settings preview reflects opacity");
                f.Control<CheckBox>("Unlock").IsChecked = true;
                Check(overlay.Moving, "position unlock");
                f.Control<RadioButton>("KeysNav").IsChecked = true;
                Check(f.Control<StackPanel>("KeysPage").IsVisible, "keyboard navigation");
                f.Control<ComboBox>("TriggerKey").SelectedItem = Forms.Keys.F9;
                f.Control<TextBox>("KeyLabel").Text = "跳跃";
                f.Control<ComboBox>("KeyRow").SelectedItem = 2;
                Click(f, "AddKey");
                var chosen = p.Keys.Single(k => k.Code == 120);
                Check(chosen.Label == "跳跃", "add physical key with custom label");
                int index = p.Keys.IndexOf(chosen);
                Click(f, "Earlier");
                Check(p.Keys.IndexOf(chosen) < index, "reorder within row");
                f.Control<ComboBox>("KeyRow").SelectedItem = 3;
                Click(f, "UpdateKey");
                Check(chosen.Row == 3, "change row");
                Click(f, "RemoveKey");
                Check(p.Keys.All(k => k.Code != 120), "remove selected key");
                f.Control<RadioButton>("MouseNav").IsChecked = true;
                var mouse = f.Control<CheckBox>("MouseEnabled");
                mouse.IsChecked = false;
                Check(Tiles((DependencyObject)overlay.Content).Count() == 17, "hide whole mouse");
                mouse.IsChecked = true;
                ((CheckBox)f.Control<Panel>("MouseButtons").Children[3]).IsChecked = true;
                Check(Tiles((DependencyObject)overlay.Content).Count() == 21, "individual mouse button selection");
                p.Keys.Clear();
                p.Keys.Add(new Binding(Forms.Keys.Space, "跳跃", 2));
                p.Left = 80;
                p.Top = 120;
                p.Save(cache);
                p.Theme = "浅色描边";
                p.Scale = 135;
                p.Save(cache);
                var saved = Preferences.Load(cache);
                Check(saved.Theme == Preferences.Themes[1], "legacy theme migration");
                Check(saved.Scale == 135 && saved.Opacity == 47 && saved.Keys.Single().Label == "跳跃" && saved.Buttons[3] && saved.Left == 80 && saved.Top == 120, "atomic save, replace and reload settings");
                p.Keys.Clear();
                p.Mouse = false;
                overlay.Rebuild();
                Check(!Tiles((DependencyObject)overlay.Content).Any(), "empty layout remains editable");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.GetType().Name + " " + error.Message);
                Console.Error.WriteLine(error.StackTrace);
                return 1;
            }
            finally
            {
                f.Close();
                overlay.Close();
                if (File.Exists(cache))
                    File.Delete(cache);
                if (Directory.Exists(Path.GetDirectoryName(cache)))
                    Directory.Delete(Path.GetDirectoryName(cache));
            }
        }
    }
}
