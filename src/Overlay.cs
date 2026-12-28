using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace ScreenKey
{
    internal class Overlay : Window
    {
        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr h, int index, int value);
        readonly Preferences prefs;
        readonly Func<int, bool> isDown;
        readonly Dictionary<int, Action<bool>> highlights = new Dictionary<int, Action<bool>>();
        readonly HashSet<int> lit = new HashSet<int>();
        readonly Forms.Timer timer = new Forms.Timer
        {
            Interval = 16
        };
        KeyboardNotifications keyboard;
        readonly bool nativeInput;
        long lastKeyboardSample;
        int[] keyboardCodes = new int[0], mouseCodes = new int[0];
        Brush face, outline, ink, accent, activeInk;
        public bool Moving { get; private set; }

        public Action PositionSaved;
        public Overlay(Preferences prefs) : this(prefs, key => (GetAsyncKeyState(key) & 0x8000) != 0, true)
        {
        }

        internal Overlay(Preferences prefs, Func<int, bool> isDown, bool nativeInput = false)
        {
            this.isDown = isDown;
            this.nativeInput = nativeInput;
            this.prefs = prefs;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            SourceInitialized += (s, e) =>
            {
                InputMode();
                if (nativeInput)
                    keyboard = new KeyboardNotifications((HwndSource)PresentationSource.FromVisual(this), KeyboardChanged, () => Sample(keyboardCodes));
                ConfigureInput();
            };
            MouseLeftButtonDown += (s, e) =>
            {
                if (!Moving)
                    return;
                DragMove();
                prefs.Left = Left;
                prefs.Top = Top;
                if (PositionSaved != null)
                    PositionSaved();
            };
            timer.Tick += (s, e) =>
            {
                Sample(mouseCodes);
                long now = System.Diagnostics.Stopwatch.GetTimestamp();
                if (keyboard == null || !keyboard.Active || now - lastKeyboardSample >= System.Diagnostics.Stopwatch.Frequency / 4)
                {
                    Sample(keyboardCodes);
                    lastKeyboardSample = now;
                }
            };
            IsVisibleChanged += (s, e) =>
            {
                ConfigureInput();
                if (IsVisible)
                    Poll();
            };
            Closed += (s, e) =>
            {
                timer.Dispose();
                if (keyboard != null)
                    keyboard.Dispose();
            };
            Rebuild();
        }

        void InputMode()
        {
            var h = new WindowInteropHelper(this).Handle;
            if (h == IntPtr.Zero)
                return;
            int ex = GetWindowLong(h, -20) | 0x80;
            SetWindowLong(h, -20, Moving ? ex & ~(0x20 | 0x08000000) : ex | 0x20 | 0x08000000);
        }

        public void SetMoving(bool value)
        {
            Moving = value;
            InputMode();
        }

        static Brush ColorBrush(string color)
        {
            var b = (SolidColorBrush)new BrushConverter().ConvertFromString(color);
            b.Freeze();
            return b;
        }

        bool Racing
        {
            get
            {
                return prefs.Theme == Preferences.Themes[0];
            }
        }

        bool Cream
        {
            get
            {
                return prefs.Theme == Preferences.Themes[1];
            }
        }

        Border Keycap(Binding key)
        {
            string name = String.IsNullOrWhiteSpace(key.Label) ? Preferences.KeyName(key.Code) : key.Label;
            var label = new TextBlock
            {
                Text = Racing ? name.ToUpperInvariant() : name,
                FontFamily = new FontFamily(Racing ? "Bahnschrift SemiCondensed, Impact, Microsoft YaHei UI" : (Cream ? "Segoe UI, Microsoft YaHei UI" : "Consolas, Microsoft YaHei UI")),
                FontSize = Racing ? 15 : 13,
                FontWeight = Cream ? FontWeights.SemiBold : FontWeights.Bold,
                Foreground = ink,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var tile = new Border
            {
                Tag = key.Code,
                Child = label,
                Height = 30,
                Width = Math.Max(key.Code == 32 ? 108 : 34, label.DesiredSize.Width + 14),
                Margin = new Thickness(1.5),
                CornerRadius = new CornerRadius(Racing ? 2 : Cream ? 7 : 4),
                Background = face,
                BorderBrush = outline,
                BorderThickness = Cream ? new Thickness(1, 1, 1, 4) : new Thickness(1.45),
                RenderTransform = Racing ? new SkewTransform(-12, 0) : Transform.Identity,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };
            highlights[key.Code] = down =>
            {
                tile.Background = down ? accent : face;
                label.Foreground = down ? activeInk : ink;
            };
            return tile;
        }

        System.Windows.Shapes.Path MousePart(Canvas canvas, string data, int code)
        {
            var part = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(data),
                Fill = face,
                Stroke = outline,
                StrokeThickness = Cream ? 2.25 : 1.65,
                StrokeLineJoin = PenLineJoin.Round,
                Tag = code
            };
            canvas.Children.Add(part);
            if (code != 0)
                highlights[code] = down => part.Fill = down ? accent : face;
            return part;
        }

        Canvas MouseDrawing()
        {
            var c = new Canvas
            {
                Width = 86,
                Height = 126,
                Margin = new Thickness(9, 2, 2, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            MousePart(c, "M 12,56 Q 6,56 7,62 L 14,104 Q 16,121 34,122 L 56,122 Q 72,121 75,106 L 83,62 Q 84,56 78,56 Z", 0);
            if (prefs.Buttons[0])
                MousePart(c, "M 12,51 Q 6,51 7,46 L 13,16 Q 15,4 28,4 L 40,4 Q 43,4 43,8 L 43,22 Q 34,24 34,33 L 34,49 Q 34,51 31,51 Z", 1);
            if (prefs.Buttons[1])
                MousePart(c, "M 58,51 Q 55,51 55,48 L 55,33 Q 55,24 47,22 L 47,8 Q 47,4 50,4 L 62,4 Q 74,4 77,16 L 83,46 Q 84,51 79,51 Z", 2);
            if (prefs.Buttons[2])
                MousePart(c, "M 45,26 Q 51,26 51,33 L 51,45 Q 51,51 45,51 Q 39,51 39,45 L 39,33 Q 39,26 45,26 Z", 4);
            if (prefs.Buttons[3])
                MousePart(c, "M 3,62 L 7,63 L 10,75 L 5,74 Z", 5);
            if (prefs.Buttons[4])
                MousePart(c, "M 5,79 L 10,80 L 13,92 L 8,91 Z", 6);
            return c;
        }

        public void Rebuild()
        {
            face = ColorBrush(Racing ? "#A51A2026" : Cream ? "#FFF2DE" : "#EE18162C");
            outline = ColorBrush(Racing ? "#F5F5EC" : Cream ? "#94775D" : "#68E9DE");
            ink = ColorBrush(Racing ? "#FFFFFF" : Cream ? "#4C392D" : "#BEFCF6");
            accent = ColorBrush(Racing ? "#EBCE51" : Cream ? "#EF997C" : "#DE97FF");
            activeInk = ColorBrush("#28202C");
            var peach = prefs.Theme == PeachTheme.Name ? new PeachTheme(highlights) : null;
            int characterIndex = Array.IndexOf(CharacterTheme.Names, prefs.Theme);
            var character = characterIndex < 0 ? null : new CharacterTheme(characterIndex, highlights);
            highlights.Clear();
            lit.Clear();
            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };
            var keyboard = new StackPanel
            {
                Margin = new Thickness(Racing && prefs.Keys.Count > 0 ? 4 : 0, 0, 2, 0)
            };
            panel.Children.Add(keyboard);
            foreach (var row in prefs.Keys.GroupBy(k => k.Row).OrderBy(g => g.Key))
            {
                var line = new StackPanel
                {
                    Orientation = Orientation.Horizontal
                };
                keyboard.Children.Add(line);
                foreach (var key in row)
                    line.Children.Add(character != null ? character.Keycap(key) : peach == null ? Keycap(key) : peach.Keycap(key));
            }

            if (prefs.Mouse && prefs.Buttons.Any(b => b))
                panel.Children.Add(character != null ? character.Mouse(prefs.Buttons) : peach == null ? MouseDrawing() : peach.Mouse(prefs.Buttons));
            keyboardCodes = highlights.Keys.Where(code => code >= 8).ToArray();
            mouseCodes = highlights.Keys.Where(code => code < 8).ToArray();
            ConfigureInput();
            Content = panel;
            ApplyAppearance();
            Poll();
        }

        internal void ApplyAppearance()
        {
            var panel = (FrameworkElement)Content;
            var scale = prefs.Scale / 100.0;
            var transform = panel.LayoutTransform as ScaleTransform;
            if (transform == null || transform.ScaleX != scale)
            {
                panel.LayoutTransform = new ScaleTransform(scale, scale);
                Place();
            }

            Opacity = prefs.Opacity / 100.0;
        }

        void Place()
        {
            var area = SystemParameters.WorkArea;
            var panel = (FrameworkElement)Content;
            panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double w = panel.DesiredSize.Width, h = panel.DesiredSize.Height;
            double x = prefs.Left, y = prefs.Top;
            if (double.IsNaN(x) || double.IsNaN(y) || double.IsInfinity(x) || double.IsInfinity(y) || x + w < SystemParameters.VirtualScreenLeft + 12 || y + h < SystemParameters.VirtualScreenTop + 12 || x > SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 12 || y > SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 12)
            {
                x = Math.Max(area.Left, area.Right - w - 20);
                y = Math.Max(area.Top, area.Bottom - h - 20);
            }

            Left = x;
            Top = y;
        }

        void ConfigureInput()
        {
            if (keyboard != null)
                keyboard.SetActive(IsVisible && keyboardCodes.Length != 0);
            bool fastSampling = mouseCodes.Length != 0 || (keyboardCodes.Length != 0 && (keyboard == null || !keyboard.Active));
            timer.Interval = fastSampling ? 16 : 250;
            timer.Enabled = nativeInput && IsVisible && (mouseCodes.Length != 0 || keyboardCodes.Length != 0);
        }

        void KeyboardChanged(int key, bool down)
        {
            if (!IsVisible)
                return;
            SetPressed(key, down);
            // Generic modifier bindings mean either side of the physical modifier key.
            if (key >= 160 && key <= 165)
            {
                int generic = 16 + (key - 160) / 2;
                int left = 160 + 2 * (generic - 16);
                SetPressed(generic, down || isDown(key == left ? left + 1 : left));
            }
        }

        void SetPressed(int code, bool down)
        {
            Action<bool> update;
            if (highlights.TryGetValue(code, out update) && (down ? lit.Add(code) : lit.Remove(code)))
                update(down);
        }

        internal void Poll()
        {
            Sample(keyboardCodes);
            Sample(mouseCodes);
        }

        void Sample(int[] codes)
        {
            foreach (int code in codes)
            {
                SetPressed(code, isDown(code));
            }
        }
    }
}
