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
            var f = new Settings(p, overlay, () =>
            {
                changed = true;
                overlay.Rebuild();
            });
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
                    Capture(f, args[0]);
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
