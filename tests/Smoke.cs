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

        static IEnumerable<Forms.Control> Descend(Forms.Control c)
        {
            return c.Controls.Cast<Forms.Control>().SelectMany(child => new[] { child }.Concat(Descend(child)));
        }

        static void Click(Forms.Form f, string name)
        {
            Descend(f).OfType<Forms.Button>().Single(b => b.Text == name).PerformClick();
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

        [STAThread]
        static int Main(string[] args)
        {
            var p = Preferences.Default();
            var down = new HashSet<int>();
            var overlay = new Overlay(p, down.Contains);
            bool changed = false;
            string cache = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.xml");
            using (var f = new Settings(p, overlay, () =>
            {
                changed = true;
                overlay.Rebuild();
            }))
                try
                {
                    overlay.Show();
                    overlay.UpdateLayout();
                    f.Show();
                    Forms.Application.DoEvents();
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
                    if (args.Length == 1)
                        foreach (string theme in Preferences.Themes)
                        {
                            p.Theme = theme;
                            overlay.Rebuild();
                            down.Add(87);
                            down.Add(1);
                            overlay.Poll();
                            overlay.UpdateLayout();
                            var canvas = (FrameworkElement)overlay.Content;
                            var bmp = new RenderTargetBitmap((int)Math.Ceiling(canvas.ActualWidth), (int)Math.Ceiling(canvas.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                            bmp.Render(canvas);
                            var enc = new PngBitmapEncoder();
                            enc.Frames.Add(BitmapFrame.Create(bmp));
                            using (var file = File.Create(Path.Combine(Path.GetDirectoryName(args[0]), "theme-" + (Array.IndexOf(Preferences.Themes, theme) + 1) + ".png")))
                                enc.Save(file);
                            down.Clear();
                        }

                    var controls = Descend(f).ToList();
                    var sliders = controls.OfType<Forms.TrackBar>().ToArray();
                    sliders.Single(t => t.Minimum == 15).Value = 47;
                    sliders.Single(t => t.Minimum == 50).Value = 140;
                    controls.OfType<Forms.ComboBox>().Single(c => c.Items.Contains(Preferences.Themes[0])).SelectedIndex = 2;
                    Check(changed && overlay.Opacity == 0.47 && ((ScaleTransform)((FrameworkElement)overlay.Content).LayoutTransform).ScaleX == 1.4 && p.Theme == Preferences.Themes[2], "live appearance controls");
                    var tabs = controls.OfType<Forms.TabControl>().Single();
                    tabs.SelectedIndex = 1;
                    Forms.Application.DoEvents();
                    var key = controls.OfType<Forms.ComboBox>().Single(c => c.Items.Count > 3);
                    key.SelectedItem = key.Items.Cast<object>().Single(c => c.ToString() == "F9");
                    controls.OfType<Forms.TextBox>().Single(t => t.MaxLength == 12).Text = "跳跃";
                    controls.OfType<Forms.NumericUpDown>().Single().Value = 2;
                    Click(f, "新增");
                    Check(p.Keys.Single(k => k.Code == 120).Label == "跳跃", "add physical key with custom label");
                    var list = controls.OfType<Forms.ListBox>().Single();
                    var chosen = (Binding)list.SelectedItem;
                    int index = p.Keys.IndexOf(chosen);
                    Click(f, "同一行左移");
                    Check(p.Keys.IndexOf(chosen) < index, "reorder within row");
                    controls.OfType<Forms.NumericUpDown>().Single().Value = 3;
                    Click(f, "更新所选");
                    Check(chosen.Row == 3, "change row");
                    Click(f, "删除");
                    Check(p.Keys.All(k => k.Code != 120), "remove selected key");
                    tabs.SelectedIndex = 2;
                    var mouse = controls.OfType<Forms.CheckBox>().Single(c => c.Text == "显示鼠标");
                    mouse.Checked = false;
                    Check(Tiles((DependencyObject)overlay.Content).Count() == 17, "hide whole mouse");
                    mouse.Checked = true;
                    controls.OfType<Forms.CheckBox>().Single(c => c.Text == "侧键 M4").Checked = true;
                    Check(Tiles((DependencyObject)overlay.Content).Count() == 21, "individual mouse button selection");
                    p.Keys.Clear();
                    p.Keys.Add(new Binding(Forms.Keys.Space, "跳跃", 2));
                    p.Left = 80;
                    p.Top = 120;
                    p.Save(cache);
                    p.Scale = 135;
                    p.Save(cache);
                    var saved = Preferences.Load(cache);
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
