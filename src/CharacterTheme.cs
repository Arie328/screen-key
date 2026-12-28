using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ScreenKey
{
    internal sealed class CharacterTheme
    {
        internal static readonly string[] Names =
        {
            "奶油猫爪",
            "蜂蜜小铺",
            "云朵晴天",
            "荷塘蛙蛙"
        };
        readonly int style;
        readonly Dictionary<int, Action<bool>> highlights;
        readonly Brush rim, ink, face, pressed, shadow;
        static readonly Brush Cream = ColorBrush("#FFF4DC"), Pink = ColorBrush("#EDA8AE"), Mint = ColorBrush("#A9D4B5");
        internal CharacterTheme(int style, Dictionary<int, Action<bool>> highlights)
        {
            this.style = style;
            this.highlights = highlights;
            string[][] colors =
            {
                new[]
                {
                    "#8D655B",
                    "#67483F",
                    "#FFE8D0",
                    "#F7B6BC",
                    "#BF8D79"
                },
                new[]
                {
                    "#98643B",
                    "#66462D",
                    "#FFDF8E",
                    "#FFB957",
                    "#C39147"
                },
                new[]
                {
                    "#7784AA",
                    "#4C587C",
                    "#EDF0FF",
                    "#FAD5B7",
                    "#ADB5D4"
                },
                new[]
                {
                    "#4C8068",
                    "#335F50",
                    "#C9E6A9",
                    "#FAE49C",
                    "#79A887"
                }
            };
            var c = colors[style];
            rim = ColorBrush(c[0]);
            ink = ColorBrush(c[1]);
            face = Gradient(c[2], c[2], c[4]);
            pressed = Gradient("#FFF3CF", c[3], c[3]);
            shadow = ColorBrush(c[4]);
        }

        static Brush ColorBrush(string value)
        {
            var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(value);
            brush.Freeze();
            return brush;
        }

        static Brush Gradient(string top, string middle, string bottom)
        {
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(.5, 0),
                EndPoint = new Point(.5, 1)
            };
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(top), 0));
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(middle), .66));
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(bottom), 1));
            brush.Freeze();
            return brush;
        }

        static T Place<T>(Canvas canvas, T visual, double x = 0, double y = 0)
            where T : UIElement
        {
            Canvas.SetLeft(visual, x);
            Canvas.SetTop(visual, y);
            canvas.Children.Add(visual);
            return visual;
        }

        static Path Draw(Canvas canvas, string shape, Brush fill, Brush stroke = null, double weight = 1.5)
        {
            var path = new Path
            {
                Data = Geometry.Parse(shape),
                Fill = fill,
                Stroke = stroke,
                StrokeThickness = weight,
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            canvas.Children.Add(path);
            return path;
        }

        static Ellipse Dot(Canvas canvas, double x, double y, double w, double h, Brush fill)
        {
            return Place(canvas, new Ellipse { Width = w, Height = h, Fill = fill }, x, y);
        }

        static void Glint(Canvas canvas, double x, double y, Brush color)
        {
            Place(canvas, new Path { Data = Geometry.Parse("M0,-4 Q.5,-.5 4,0 Q.5,.5 0,4 Q-.5,.5 -4,0 Q-.5,-.5 0,-4Z"), Fill = color }, x, y);
        }

        static void Heart(Canvas canvas, double x, double y, Brush color)
        {
            Place(canvas, new Path { Data = Geometry.Parse("M0,4 C-8,-.5 -3,-5 0,-2 C3,-5 8,-.5 0,4Z"), Fill = color }, x, y);
        }

        static void Bee(Canvas canvas, double x, double y, Brush outline)
        {
            var bee = new Canvas();
            Place(canvas, bee, x, y);
            Dot(bee, -5, -7, 7, 7, Cream);
            Dot(bee, 1, -7, 7, 7, Cream);
            Dot(bee, -5, -2, 12, 8, ColorBrush("#F4BE5F"));
            Draw(bee, "M-1,-1 L-1,5 M3,-1 L3,5", null, outline, 1.3);
            Dot(bee, 6, 0, 2, 2, outline);
        }

        internal FrameworkElement Keycap(Binding key)
        {
            string value = String.IsNullOrWhiteSpace(key.Label) ? Preferences.KeyName(key.Code) : key.Label;
            var label = new TextBlock
            {
                Text = value == Preferences.KeyName(key.Code) ? value.ToUpperInvariant() : value,
                FontFamily = new FontFamily("Trebuchet MS, Microsoft YaHei UI"),
                FontWeight = FontWeights.Bold,
                FontSize = value.Length > 2 ? 12 : 16,
                Foreground = ink,
                TextAlignment = TextAlignment.Center
            };
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            bool space = key.Code == 32;
            double width = Math.Max(space ? 142 : 43, label.DesiredSize.Width + (space ? 44 : 18));
            double height = style == 0 ? 36 : 31;
            double topInset = style == 3 ? 5 : 0;
            var canvas = new Canvas
            {
                Width = width,
                Height = height + topInset + 3,
                Margin = new Thickness(2),
                Tag = key.Code
            };
            var lid = new Canvas
            {
                Width = width,
                Height = height
            };
            string geometry;
            switch (style)
            {
                case 0:
                    geometry = string.Format(System.Globalization.CultureInfo.InvariantCulture, "M4,16 C-1,10 2,3 8,4 C12,-2 19,0 21,5 C{0},0 {1},1 {2},7 C{3},4 {4},10 {5},17 L{5},25 Q{5},36 {6},36 L12,36 Q1,36 2,26Z", width * .60, width * .78, width - 9, width + 1, width + 3, width - 2, width - 13);
                    break;
                case 1:
                    geometry = string.Format(System.Globalization.CultureInfo.InvariantCulture, "M8,0 H{0} L{1},15.5 L{0},31 H8 L0,15.5Z", width - 8, width);
                    break;
                case 2:
                    geometry = string.Format(System.Globalization.CultureInfo.InvariantCulture, "M5,13 C-1,7 7,1 13,6 C17,-2 28,-1 31,5 Q{0},-1 {1},8 Q{2},6 {2},17 Q{2},30 {3},30 H10 Q-1,30 2,21 Q-2,17 5,13Z", width - 11, width - 6, width, width - 9);
                    break;
                default:
                    geometry = string.Format(System.Globalization.CultureInfo.InvariantCulture, "M{0},1 C{1},-2 {2},5 {2},14 C{2},25 {3},31 {0},31 C10,31 0,25 0,15 Q0,2 {0},1Z", width * .5, width - 2, width, width - 1);
                    break;
            }

            var baseShape = Draw(canvas, geometry, shadow, rim);
            Canvas.SetTop(baseShape, topInset + 2);
            Place(canvas, lid, 0, topInset);
            var cap = Draw(lid, geometry, face, rim);
            if (style == 0)
            {
                foreach (double x in new[]
                {
                    7.0,
                    width * .33,
                    width * .61,
                    width - 12
                }

                )
                    Dot(lid, x, 6, 5, 6, Pink);
            }
            else if (style == 1)
            {
                Draw(lid, "M8,5 L14,3", null, Cream, 2.4);
                if (space)
                {
                    Bee(lid, 15, 15, ink);
                    Heart(lid, width - 16, 15, ink);
                }
            }
            else if (style == 2)
            {
                Draw(lid, "M8,11 Q10,6 14,9", null, Cream, 2);
                if (space)
                {
                    Glint(lid, 14, 16, ColorBrush("#B6A8D9"));
                    Heart(lid, width - 15, 16, Pink);
                }
            }
            else
            {
                Draw(lid, string.Format(System.Globalization.CultureInfo.InvariantCulture, "M{0},1 L{1},8 L{2},3", width * .72, width * .54, width * .47), null, rim, 1);
                if (space)
                {
                    Flower(lid, 15, 16);
                    Flower(lid, width - 15, 16);
                }
            }

            label.Width = width;
            Place(lid, label, 0, ((style == 0 ? height + 8 : height) - label.DesiredSize.Height) / 2);
            var effect = new Canvas();
            Place(lid, effect);
            effect.Visibility = Visibility.Hidden;
            switch (style)
            {
                case 0:
                    Heart(effect, width - 3, 2, Pink);
                    break;
                case 1:
                    Draw(effect, string.Format(System.Globalization.CultureInfo.InvariantCulture, "M{0},21 Q{1},21 {1},27 L{1},33 Q{1},38 {2},38 Q{3},38 {3},33 V29", width - 8, width - 3, width - 6, width - 9), pressed, rim, 1);
                    break;
                case 2:
                    Glint(effect, width - 2, 3, ColorBrush("#F3CE78"));
                    break;
                case 3:
                    Draw(effect, "M5,5 Q3,-4 0,-5 Q6,-6 8,2 Q10,-6 15,-5 Q14,2 8,4", Mint, rim, 1);
                    break;
            }

            highlights[key.Code] = down =>
            {
                cap.Fill = down ? pressed : face;
                Canvas.SetTop(lid, topInset + (down ? 2 : 0));
                effect.Visibility = down ? Visibility.Visible : Visibility.Hidden;
            };
            return canvas;
        }

        void Flower(Canvas canvas, double x, double y)
        {
            foreach (var p in new[]
            {
                new Point(-3, -2),
                new Point(2, -3),
                new Point(3, 2),
                new Point(-2, 3)
            }

            )
                Dot(canvas, x + p.X - 2, y + p.Y - 2, 5, 5, Cream);
            Dot(canvas, x - 1.5, y - 1.5, 4, 4, ColorBrush("#E8BA69"));
        }

        Path Button(Canvas canvas, int code, string data, Brush idle = null)
        {
            var normal = idle ?? face;
            var path = Draw(canvas, data, normal, rim, 1.8);
            path.Tag = code;
            highlights[code] = down => path.Fill = down ? pressed : normal;
            return path;
        }

        void RegisterButton(Canvas canvas, bool[] enabled, int slot, int code, string data, Brush idle = null)
        {
            if (enabled[slot])
                Button(canvas, code, data, idle);
        }

        internal Canvas Mouse(bool[] enabled)
        {
            var canvas = new Canvas
            {
                Width = 104,
                Height = 147,
                Margin = new Thickness(11, 8, 1, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            switch (style)
            {
                case 0:
                    Cat(canvas, enabled);
                    break;
                case 1:
                    Honey(canvas, enabled);
                    break;
                case 2:
                    Cloud(canvas, enabled);
                    break;
                case 3:
                    Frog(canvas, enabled);
                    break;
            }

            RegisterButton(canvas, enabled, 3, 5, "M5,79 Q2,80 3,84 L5,93 Q7,97 10,92 L9,83 Q9,79 5,79Z", Mint);
            RegisterButton(canvas, enabled, 4, 6, "M7,98 Q4,99 6,103 L8,111 Q11,115 13,110 L11,102 Q11,98 7,98Z", Mint);
            return canvas;
        }

        void Cat(Canvas c, bool[] enabled)
        {
            Draw(c, "M14,69 Q7,92 15,119 Q20,138 50,138 Q82,138 89,119 Q97,96 88,69Z", face, rim, 1.8);
            RegisterButton(c, enabled, 0, 1, "M12,66 L13,23 Q12,12 19,16 L36,29 Q44,24 47,29 V62 Q36,60 34,70 Q22,74 12,66Z");
            RegisterButton(c, enabled, 1, 2, "M53,29 Q58,24 65,29 L81,16 Q89,13 88,24 L90,66 Q80,74 68,70 Q64,61 53,62Z");
            Draw(c, "M19,24 L20,39 L30,32Z M80,24 L70,33 L81,39Z", Pink);
            RegisterButton(c, enabled, 2, 4, "M49,39 Q55,39 55,46 V56 Q55,62 50,62 Q45,62 45,56 V46 Q45,39 49,39Z", Pink);
            Draw(c, "M25,77 Q30,73 35,77 M64,77 Q69,73 74,77", null, ink, 2);
            Draw(c, "M45,81 Q50,85 55,81 M50,85 Q46,91 42,86 M50,85 Q54,91 58,86", null, ink, 1.5);
            Draw(c, "M17,82 L9,80 M17,86 L8,87 M83,82 L92,80 M83,86 L93,87", null, rim, 1);
            foreach (var p in new[]
            {
                new Point(32, 103),
                new Point(45, 98),
                new Point(59, 101),
                new Point(68, 110)
            }

            )
                Dot(c, p.X, p.Y, 9, 10, Pink);
            Draw(c, "M35,126 Q31,117 39,114 Q43,106 49,113 Q57,107 60,116 Q67,119 62,126 Q50,135 35,126Z", Pink, rim, .9);
            var love = new Canvas();
            Place(c, love);
            Heart(love, 11, 12, Pink);
            Heart(love, 92, 11, Pink);
            love.Visibility = Visibility.Hidden;
            WrapFeedback(1, love);
        }

        void Honey(Canvas c, bool[] enabled)
        {
            Draw(c, "M17,62 L15,105 Q15,134 48,137 Q85,135 86,107 L83,62Z", Gradient("#FFF1C4", "#F9C96F", "#DC9B4A"), rim, 1.8);
            Draw(c, "M18,23 Q49,12 81,23 L83,36 Q51,43 17,36Z", Mint, rim, 1.5);
            Draw(c, "M23,26 Q49,20 76,26 M23,31 Q49,26 76,31", null, ColorBrush("#649C81"), 1.2);
            RegisterButton(c, enabled, 0, 1, "M20,42 Q31,41 45,43 V61 Q36,60 33,68 Q28,74 23,67 L17,62Z");
            RegisterButton(c, enabled, 1, 2, "M54,43 Q69,41 81,43 L84,63 Q79,75 72,68 Q67,60 54,61Z");
            RegisterButton(c, enabled, 2, 4, "M49,46 Q54,46 54,52 V58 Q54,64 49,64 Q44,64 44,58 V52 Q44,46 49,46Z", Cream);
            Draw(c, "M17,66 Q23,63 26,70 V86 Q27,93 33,88 L34,75 Q37,69 41,75 L42,82 Q45,89 49,82 L50,72 Q54,65 58,74 L59,90 Q64,98 68,89 L68,73 Q76,69 83,66", pressed, rim, 1.2);
            Draw(c, "M29,98 Q49,93 70,98 L70,121 Q48,128 28,120Z", Cream, rim, 1.1);
            Bee(c, 49, 108, ink);
            var bee = new Canvas();
            Place(c, bee);
            Bee(bee, 87, 10, ink);
            Glint(bee, 13, 49, Cream);
            bee.Visibility = Visibility.Hidden;
            WrapFeedback(1, bee);
        }

        void Cloud(Canvas c, bool[] enabled)
        {
            Draw(c, "M19,99 Q46,72 78,102 L77,127 Q47,104 23,128Z", Pink, rim, 1);
            Draw(c, "M26,105 Q47,88 72,108 L71,116 Q47,99 28,118Z", ColorBrush("#F7DC9A"));
            Draw(c, "M31,113 Q48,100 67,115 L64,121 Q48,109 34,123Z", Mint);
            RegisterButton(c, enabled, 0, 1, "M10,68 Q-1,58 10,46 Q10,31 24,32 Q29,18 43,26 L45,41 V72 Q31,77 24,70 Q16,77 10,68Z");
            RegisterButton(c, enabled, 1, 2, "M53,27 Q68,19 75,35 Q89,30 94,45 Q106,51 97,64 Q101,79 85,79 L64,78 Q57,75 54,71 V42Z");
            RegisterButton(c, enabled, 2, 4, "M50,44 Q55,44 55,51 V63 Q55,69 50,69 Q45,69 45,63 V51 Q45,44 50,44Z", Pink);
            Draw(c, "M14,80 Q31,73 47,80 Q66,74 88,81 Q100,96 88,107 Q77,116 64,109 Q46,120 33,109 Q17,116 9,105 Q2,92 14,80Z", face, rim, 1.8);
            Dot(c, 32, 91, 4, 5, ink);
            Dot(c, 65, 91, 4, 5, ink);
            Draw(c, "M45,98 Q49,102 54,98", null, ink, 1.6);
            Dot(c, 22, 98, 9, 3, Pink);
            Dot(c, 71, 98, 9, 3, Pink);
            var burst = new Canvas();
            Place(c, burst);
            Glint(burst, 14, 22, ColorBrush("#E8BE69"));
            Glint(burst, 87, 13, Pink);
            Draw(burst, "M46,118 L40,129 H46 L42,142 L57,125 H50 L54,118Z", pressed, rim, 1);
            burst.Visibility = Visibility.Hidden;
            WrapFeedback(1, burst);
        }

        void Frog(Canvas c, bool[] enabled)
        {
            Draw(c, "M11,124 Q32,113 53,119 L68,115 L62,124 Q91,118 97,132 Q66,145 19,139 Q6,138 11,124Z", Mint, rim, 1);
            Draw(c, "M18,69 Q8,92 20,115 Q28,130 51,130 Q76,131 85,113 Q97,91 83,70Z", face, rim, 1.8);
            RegisterButton(c, enabled, 0, 1, "M12,63 Q4,42 18,28 Q13,12 28,10 Q44,8 43,27 Q49,36 45,58 L35,67 Q21,74 12,63Z");
            RegisterButton(c, enabled, 1, 2, "M55,28 Q54,10 70,10 Q86,12 81,28 Q96,40 88,63 Q78,74 65,67 L55,58Z");
            Dot(c, 24, 14, 13, 15, Cream);
            Dot(c, 65, 14, 13, 15, Cream);
            Dot(c, 28, 18, 5, 8, ink);
            Dot(c, 69, 18, 5, 8, ink);
            RegisterButton(c, enabled, 2, 4, "M49,42 Q54,42 54,50 V56 Q54,63 49,63 Q44,63 44,56 V50 Q44,42 49,42Z", Mint);
            Dot(c, 24, 79, 13, 5, Pink);
            Dot(c, 66, 79, 13, 5, Pink);
            Draw(c, "M32,78 Q49,94 68,78", null, ink, 1.8);
            Draw(c, "M30,116 Q22,108 18,116 Q18,123 32,125 M69,116 Q76,107 82,115 Q86,123 70,125", face, rim, 1.2);
            Flower(c, 16, 129);
            var sprout = new Canvas();
            Place(c, sprout);
            Draw(sprout, "M49,13 L47,2 Q37,4 38,-3 Q47,-6 49,2 Q52,-6 60,-4 Q63,3 50,4Z", Mint, rim, 1);
            Heart(sprout, 89, 19, Pink);
            sprout.Visibility = Visibility.Hidden;
            WrapFeedback(1, sprout);
        }

        void WrapFeedback(int code, Canvas effect)
        {
            Action<bool> update;
            if (!highlights.TryGetValue(code, out update))
                return;
            highlights[code] = down =>
            {
                update(down);
                effect.Visibility = down ? Visibility.Visible : Visibility.Hidden;
            };
        }
    }
}
