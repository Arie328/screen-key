using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Forms.Integration;
using Keys = System.Windows.Forms.Keys;

namespace ScreenKey
{
    internal sealed class Settings : Window
    {
        readonly Preferences prefs;
        readonly Overlay overlay;
        readonly Action changed;
        readonly Grid root;
        readonly ListView keyList;
        readonly ComboBox trigger, row;
        readonly TextBox label;
        readonly string[] pages =
        {
            "Appearance",
            "Keys",
            "Mouse"
        };
        internal T Control<T>(string name)
            where T : FrameworkElement
        {
            return (T)root.FindName(name);
        }

        public Settings(Preferences prefs, Overlay overlay, Action changed)
        {
            this.prefs = prefs;
            this.overlay = overlay;
            this.changed = changed;
            Title = "键映 · 桌面键鼠设置";
            Width = Math.Min(840, SystemParameters.WorkArea.Width);
            Height = Math.Min(675, SystemParameters.WorkArea.Height);
            MinWidth = Math.Min(635, Width);
            MinHeight = Math.Min(400, Height);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var assembly = typeof(Settings).Assembly;
            using (var markup = assembly.GetManifestResourceStream("Settings.xaml"))
                root = (Grid)XamlReader.Load(markup);
            Content = root;
            using (var appIcon = System.Drawing.Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath))
            {
                Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(appIcon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                Control<Image>("BrandIcon").Source = Icon;
            }
            ElementHost.EnableModelessKeyboardInterop(this);
            foreach (string page in pages)
            {
                var nav = Control<RadioButton>(page + "Nav");
                nav.Checked += (s, e) =>
                {
                    foreach (string other in pages)
                        Control<StackPanel>(other + "Page").Visibility = page == other ? Visibility.Visible : Visibility.Collapsed;
                    Control<TextBlock>("TitleText").Text = (string)nav.Content;
                    var viewer = Control<ScrollViewer>("PageScroll");
                    viewer.ScrollToTop();
                };
            }

            Control<RadioButton>("AppearanceNav").IsChecked = true;
            for (int i = 0; i < Preferences.Themes.Length; i++)
            {
                var name = Preferences.Themes[i];
                var image = new BitmapImage();
                using (var stream = assembly.GetManifestResourceStream("Theme" + (i + 1) + ".png"))
                {
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = stream;
                    image.EndInit();
                    image.Freeze();
                }

                var card = new RadioButton
                {
                    Content = name,
                    Tag = image,
                    Style = (Style)root.FindResource("Theme"),
                    IsChecked = prefs.Theme == name
                };
                card.Checked += (s, e) =>
                {
                    prefs.Theme = name;
                    ApplyChanges();
                };
                Control<Panel>("ThemeCards").Children.Add(card);
            }

            SetupSlider("Alpha", prefs.Opacity, v => prefs.Opacity = v);
            SetupSlider("Zoom", prefs.Scale, v => prefs.Scale = v);
            var unlock = Control<CheckBox>("Unlock");
            unlock.Checked += (s, e) => overlay.SetMoving(true);
            unlock.Unchecked += (s, e) => overlay.SetMoving(false);
            Closed += (s, e) => overlay.SetMoving(false);
            OnClick("ResetPosition", () =>
            {
                prefs.Left = prefs.Top = double.NaN;
                ApplyChanges();
            });
            keyList = Control<ListView>("KeyList");
            trigger = Control<ComboBox>("TriggerKey");
            row = Control<ComboBox>("KeyRow");
            label = Control<TextBox>("KeyLabel");
            trigger.ItemsSource = Enum.GetValues(typeof(Keys)).Cast<Keys>().Distinct().Where(k => (int)k >= 8 && (int)k <= 254).OrderBy(k => k.ToString()).ToArray();
            trigger.SelectedItem = Keys.Space;
            row.ItemsSource = Enumerable.Range(1, 8);
            row.SelectedIndex = 0;
            keyList.SelectionChanged += (s, e) =>
            {
                var k = keyList.SelectedItem as Binding;
                if (k != null)
                {
                    trigger.SelectedItem = (Keys)k.Code;
                    row.SelectedItem = k.Row;
                    label.Text = k.Label;
                }

                Control<TextBlock>("KeyError").Text = "";
                UpdateActions();
            };
            OnClick("AddKey", () => ApplyKey(false));
            OnClick("UpdateKey", () => ApplyKey(true));
            OnClick("RemoveKey", () =>
            {
                prefs.Keys.Remove((Binding)keyList.SelectedItem);
                RefreshList(null);
                ApplyChanges();
            });
            OnClick("Earlier", () => Move(-1));
            OnClick("Later", () => Move(1));
            RefreshList(null);
            var group = Control<StackPanel>("MouseButtons");
            var show = Control<CheckBox>("MouseEnabled");
            show.IsChecked = prefs.Mouse;
            group.IsEnabled = prefs.Mouse;
            RoutedEventHandler toggle = (s, e) =>
            {
                prefs.Mouse = show.IsChecked == true;
                group.IsEnabled = prefs.Mouse;
                ApplyChanges();
            };
            show.Checked += toggle;
            show.Unchecked += toggle;
            string[] names =
            {
                "左键",
                "右键",
                "中键（按下滚轮）",
                "后退侧键 · M4",
                "前进侧键 · M5"
            };
            for (int i = 0; i < names.Length; i++)
            {
                int n = i;
                var item = new CheckBox
                {
                    Content = names[n],
                    IsChecked = prefs.Buttons[n],
                    Style = (Style)root.FindResource("Toggle"),
                    Margin = new Thickness(0, 9, 0, 9)
                };
                RoutedEventHandler update = (s, e) =>
                {
                    prefs.Buttons[n] = item.IsChecked == true;
                    ApplyChanges();
                };
                item.Checked += update;
                item.Unchecked += update;
                group.Children.Add(item);
            }

            UpdatePreview();
        }

        void OnClick(string name, Action action)
        {
            Control<Button>(name).Click += (s, e) => action();
        }

        void SetupSlider(string name, int value, Action<int> set)
        {
            var slider = Control<Slider>(name);
            var readout = Control<TextBlock>(name + "Value");
            Track track = null;
            double grabOffset = 0;
            Action<MouseEventArgs> scrub = pointer =>
            {
                double position = track.ValueFromPoint(pointer.GetPosition(track));
                slider.Value = Math.Round(position - grabOffset);
            };
            slider.PreviewMouseLeftButtonDown += (s, e) =>
            {
                track = slider.Template.FindName("PART_Track", slider) as Track;
                if (track == null || !slider.CaptureMouse()) return;
                slider.Focus();
                var thumb = track.Thumb;
                var onThumb = new Rect(thumb.RenderSize).Contains(e.GetPosition(thumb));
                grabOffset = onThumb ? track.ValueFromPoint(e.GetPosition(track)) - slider.Value : 0;
                scrub(e);
                e.Handled = true;
            };
            slider.PreviewMouseMove += (s, e) =>
            {
                if (!slider.IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed) return;
                scrub(e);
                e.Handled = true;
            };
            slider.PreviewMouseLeftButtonUp += (s, e) =>
            {
                if (!slider.IsMouseCaptured) return;
                scrub(e);
                slider.ReleaseMouseCapture();
                e.Handled = true;
            };
            slider.Value = value;
            readout.Text = value + "%";
            slider.ValueChanged += (s, e) =>
            {
                int v = (int)Math.Round(e.NewValue);
                set(v);
                readout.Text = v + "%";
                overlay.ApplyAppearance();
                changed();
                UpdatePreview();
            };
        }

        void ApplyChanges()
        {
            overlay.Rebuild();
            changed();
            UpdatePreview();
        }

        void UpdatePreview()
        {
            var preview = Control<Rectangle>("Preview");
            var visual = (FrameworkElement)overlay.Content;
            visual.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var brush = preview.Fill as VisualBrush;
            if (brush == null || brush.Visual != visual)
                preview.Fill = new VisualBrush(visual) { Stretch = Stretch.Uniform };
            preview.Opacity = prefs.Opacity / 100.0;
            preview.Width = visual.DesiredSize.Width * 0.76;
            preview.Height = visual.DesiredSize.Height * 0.76;
            Control<TextBlock>("EmptyPreview").Visibility = prefs.Keys.Count == 0 && !(prefs.Mouse && prefs.Buttons.Any(b => b)) ? Visibility.Visible : Visibility.Collapsed;
        }

        void RefreshList(Binding selected)
        {
            keyList.ItemsSource = prefs.Keys.OrderBy(k => k.Row).ToArray();
            keyList.SelectedItem = selected;
            if (selected != null)
                keyList.ScrollIntoView(selected);
            UpdateActions();
        }

        void UpdateActions()
        {
            var k = keyList.SelectedItem as Binding;
            var siblings = prefs.Keys.Where(x => k != null && x.Row == k.Row).ToList();
            int at = siblings.IndexOf(k);
            Control<Button>("Earlier").IsEnabled = at > 0;
            Control<Button>("Later").IsEnabled = at >= 0 && at + 1 < siblings.Count;
            Control<Button>("RemoveKey").IsEnabled = Control<Button>("UpdateKey").IsEnabled = k != null;
        }

        void ApplyKey(bool editing)
        {
            var selected = keyList.SelectedItem as Binding;
            if (trigger.SelectedItem == null || (editing && selected == null))
                return;
            int code = (int)(Keys)trigger.SelectedItem;
            if (prefs.Keys.Any(k => k.Code == code && (!editing || k != selected)))
            {
                Control<TextBlock>("KeyError").Text = "这个触发键已在面板中。请选择已有键位进行更新。";
                return;
            }

            var kNew = editing ? selected : new Binding();
            kNew.Code = code;
            kNew.Row = (int)row.SelectedItem;
            kNew.Label = string.IsNullOrWhiteSpace(label.Text) ? Preferences.KeyName(code) : label.Text.Trim();
            if (!editing)
                prefs.Keys.Add(kNew);
            RefreshList(kNew);
            ApplyChanges();
        }

        void Move(int step)
        {
            var selected = (Binding)keyList.SelectedItem;
            var siblings = prefs.Keys.Where(k => k.Row == selected.Row).ToList();
            int next = siblings.IndexOf(selected) + step;
            if (next < 0 || next >= siblings.Count)
                return;
            int a = prefs.Keys.IndexOf(selected), b = prefs.Keys.IndexOf(siblings[next]);
            prefs.Keys[a] = prefs.Keys[b];
            prefs.Keys[b] = selected;
            RefreshList(selected);
            ApplyChanges();
        }
    }
}
