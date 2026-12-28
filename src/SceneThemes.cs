using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ScreenKey
{
    internal sealed partial class CharacterTheme
    {
        static string Shape(string format, params object[] values)
        {
            return string.Format(CultureInfo.InvariantCulture, format, values);
        }

        FrameworkElement SceneKeycap(Binding key)
        {
            string value = String.IsNullOrWhiteSpace(key.Label) ? Preferences.KeyName(key.Code) : key.Label;
            var label = new TextBlock
            {
                Text = value == Preferences.KeyName(key.Code) ? value.ToUpperInvariant() : value,
                FontFamily = new FontFamily(style == 5 ? "Consolas, Microsoft YaHei UI" : style == 6 ? "Georgia, Microsoft YaHei UI" : "Trebuchet MS, Microsoft YaHei UI"),
                FontSize = value.Length > 2 ? 12 : 16,
                FontWeight = FontWeights.Bold,
                Foreground = ink,
                TextAlignment = TextAlignment.Center
            };
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double width = Math.Max(key.Code == 32 ? 142 : 43, label.DesiredSize.Width + 18);
            var canvas = new Canvas
            {
                Width = width,
                Height = 40,
                Margin = new Thickness(2),
                Tag = key.Code
            };
            var lid = new Canvas
            {
                Width = width,
                Height = 35
            };
            Place(canvas, lid, 0, 4);
            Geometry geometry;
            switch (style)
            {
                case 4:
                    geometry = Geometry.Parse(Shape("M3,15 Q-1,9 4,7 Q3,2 9,3 Q11,-2 17,2 Q{0},-2 {1},3 Q{2},0 {3},7 Q{4},9 {3},15 L{5},29 Q{6},35 {7},29Z", width * .52, width * .65, width - 4, width - 2, width + 2, width * .68, width * .5, width * .32));
                    break;
                case 5:
                    geometry = Geometry.Parse(Shape("M5,0 H{0} L{1},5 V26 L{0},31 H5 L0,26 V5Z", width - 5, width));
                    break;
                case 6:
                    var holes = new GeometryGroup();
                    for (double x = 4; x < width; x += 7)
                    {
                        holes.Children.Add(new EllipseGeometry(new Point(x, 0), 1.7, 1.7));
                        holes.Children.Add(new EllipseGeometry(new Point(x, 31), 1.7, 1.7));
                    }

                    for (double y = 4; y < 31; y += 7)
                    {
                        holes.Children.Add(new EllipseGeometry(new Point(0, y), 1.7, 1.7));
                        holes.Children.Add(new EllipseGeometry(new Point(width, y), 1.7, 1.7));
                    }

                    geometry = Geometry.Combine(new RectangleGeometry(new Rect(0, 0, width, 31)), holes, GeometryCombineMode.Exclude, null);
                    break;
                default:
                    geometry = Geometry.Parse(Shape("M0,10 Q0,2 8,3 Q12,-1 19,2 Q{0},-1 {1},3 Q{2},2 {2},11 L{3},19 Q{4},23 {5},19 Q{6},25 {7},20 Q12,25 6,20 Q0,23 0,10Z", width * .65, width - 8, width, width - 1, width - 5, width - 9, width - 14, width * .45));
                    break;
            }

            var cap = new Path
            {
                Data = geometry,
                Fill = face,
                Stroke = rim,
                StrokeThickness = 1.4,
                StrokeLineJoin = PenLineJoin.Round
            };
            lid.Children.Add(cap);
            var effect = new Canvas();
            switch (style)
            {
                case 4:
                    foreach (double n in new[]
                    {
                        .18,
                        .34,
                        .65,
                        .82
                    }

                    )
                        Draw(lid, Shape("M{0},5 L{1},14", width * n, width * (.5 + (n - .5) * .62)), null, Cream, .8);
                    Draw(lid, Shape("M4,20 Q{0},26 {1},20", width * .5, width - 4), null, shadow, 1.1);
                    Dot(effect, width * .5 - 4, 26, 8, 7, Cream);
                    Glint(effect, width - 2, 2, Cream);
                    break;
                case 5:
                    Place(lid, new Border { Width = width - 6, Height = 25, CornerRadius = new CornerRadius(3), Background = ColorBrush("#263846"), BorderBrush = shadow, BorderThickness = new Thickness(.8) }, 3, 3);
                    Draw(lid, "M6,6 H11", null, Mint, 1.5);
                    Glint(effect, width - 5, 5, Cream);
                    Draw(effect, Shape("M6,6 H11 M{0},25 H{1}", width - 11, width - 6), null, pressed, 2);
                    break;
                case 6:
                    Place(lid, new Border { Width = width - 8, Height = 23, BorderBrush = ColorBrush("#658180"), BorderThickness = new Thickness(.8) }, 4, 4);
                    var mark = new Ellipse
                    {
                        Width = 17,
                        Height = 17,
                        Stroke = ColorBrush("#B84543"),
                        StrokeThickness = 1.2
                    };
                    Place(effect, mark, width - 17, 15);
                    Draw(effect, Shape("M{0},27 L{1},25 M{0},30 L{1},28", width - 23, width - 9), null, ColorBrush("#B84543"), .8);
                    break;
                case 7:
                    Place(canvas, new Border { Width = width, Height = 10, CornerRadius = new CornerRadius(5), Background = ColorBrush("#A48760"), BorderBrush = rim, BorderThickness = new Thickness(1) }, 0, 24);
                    for (int grain = 6; grain < width - 3; grain += 12)
                        Draw(canvas, Shape("M{0},29 L{1},33", grain, grain + 3), null, ColorBrush("#D3B081"), .8);
                    // Keep the moss surface above the wooden base.
                    canvas.Children.Remove(lid);
                    canvas.Children.Add(lid);
                    Draw(effect, "M8,4 Q4,-1 2,-4 Q8,-6 10,2 Q12,-5 17,-4 Q17,2 10,4", Mint, rim, .8);
                    if (key.Code == 32)
                    {
                        Flower(lid, 15, 14);
                        Flower(lid, width - 15, 14);
                    }

                    break;
            }

            label.Width = width;
            Place(lid, label, 0, (29 - label.DesiredSize.Height) / 2);
            Place(lid, effect);
            effect.Visibility = Visibility.Hidden;
            highlights[key.Code] = down =>
            {
                cap.Fill = down ? pressed : face;
                Canvas.SetTop(lid, down && style == 4 ? 2 : 4);
                effect.Visibility = down ? Visibility.Visible : Visibility.Hidden;
            };
            return canvas;
        }

        void Jellyfish(Canvas c, bool[] enabled)
        {
            for (int i = 0; i < 7; i++)
            {
                int x = 19 + i * 10;
                Draw(c, Shape("M{0},75 C{1},91 {2},102 {3},118 Q{4},129 {5},133", x, x - 7, x + 8, x - 1, x - 3, x + 6), null, i % 2 == 0 ? ColorBrush("#BBA9D7") : ColorBrush("#8BB9C8"), 3);
            }

            RegisterButton(c, enabled, 0, 1, "M7,73 Q8,29 40,20 Q47,17 47,26 V62 Q39,66 33,74 Q26,80 21,73 Q14,81 7,73Z", Gradient("#E4C6E8", "#C3A4D6", "#9A8ABF"));
            RegisterButton(c, enabled, 1, 2, "M53,26 Q53,18 60,20 Q90,31 94,73 Q88,81 80,73 Q72,81 65,74 Q60,67 53,62Z", Gradient("#D8D4FA", "#B8B8E6", "#9E9ACF"));
            Draw(c, "M21,45 Q27,29 37,28", null, Cream, 2.5);
            RegisterButton(c, enabled, 2, 4, "M50,45 Q56,45 56,51 V61 Q56,68 50,68 Q44,68 44,61 V51 Q44,45 50,45Z", Pink);
            Dot(c, 34, 67, 4, 5, ink);
            Dot(c, 64, 67, 4, 5, ink);
            Draw(c, "M45,72 Q50,76 55,72", null, ink, 1.2);
            foreach (int button in new[]
            {
                1,
                2
            }

            )
            {
                var glow = new Canvas();
                Place(c, glow);
                int first = button == 1 ? 0 : 4;
                for (int n = 0; n < 3; n++)
                {
                    int x = 19 + (first + n) * 10;
                    Dot(glow, x - 1, 91 + n * 7, 4, 5, ColorBrush("#C5FFF2"));
                }

                Glint(glow, button == 1 ? 9 : 95, 36, Cream);
                glow.Visibility = Visibility.Hidden;
                WrapFeedback(button, glow);
            }
        }

        void Lander(Canvas c, bool[] enabled)
        {
            var metal = ColorBrush("#D4D4BD");
            Draw(c, "M49,77 L11,112 L10,121 M49,77 L91,112 L92,121", null, metal, 3);
            Place(c, new Border { Width = 13, Height = 4, Background = metal, CornerRadius = new CornerRadius(1) }, 3, 120);
            Place(c, new Border { Width = 13, Height = 4, Background = metal, CornerRadius = new CornerRadius(1) }, 86, 120);
            Draw(c, "M20,100 V110 H31 V100 M69,100 V110 H80 V100", shadow, rim, 1.4);
            RegisterButton(c, enabled, 0, 1, "M20,60 L33,28 L46,20 V60 L38,69 H20Z", ColorBrush("#E1DDD0"));
            RegisterButton(c, enabled, 1, 2, "M52,20 L66,27 L80,57 V69 H59 L52,59Z", ColorBrush("#E9E5DC"));
            Draw(c, "M15,77 L29,68 H69 L86,77 L78,101 H24Z", ColorBrush("#C4AA6B"), rim, 1.8);
            for (int i = 0; i < 5; i++)
                Draw(c, Shape("M{0},80 L{1},96", 23 + i * 11, 27 + i * 10), null, ColorBrush("#F0D992"), 1.2);
            Dot(c, 36, 70, 27, 25, shadow);
            RegisterButton(c, enabled, 2, 4, "M50,74 A9,8 0 1 1 49.9,74Z", ColorBrush("#A3D9DC"));
            Draw(c, "M44,80 L50,77 M51,20 L60,9", null, Cream, 1.7);
            Dot(c, 58, 5, 5, 5, Pink);
            Place(c, new Border { Width = 24, Height = 7, Background = ColorBrush("#3E505B"), CornerRadius = new CornerRadius(2) }, 37, 46);
            for (int i = 0; i < 3; i++)
                Dot(c, 41 + i * 6, 48, 2, 2, pressed);
            foreach (int button in new[]
            {
                1,
                2
            }

            )
            {
                var flame = new Canvas();
                Place(c, flame);
                int x = button == 1 ? 25 : 74;
                Draw(flame, Shape("M{0},111 Q{1},119 {2},136 Q{3},120 {4},111Z", x - 5, x - 8, x, x + 8, x + 5), ColorBrush("#FFA34E"), ColorBrush("#CD704A"), 1);
                Draw(flame, Shape("M{0},112 L{1},128 L{2},112Z", x - 2, x, x + 2), Cream);
                flame.Visibility = Visibility.Hidden;
                WrapFeedback(button, flame);
            }
        }

        void Postbox(Canvas c, bool[] enabled)
        {
            var dark = ColorBrush("#603D40");
            Place(c, new Border { Width = 9, Height = 19, Background = shadow, CornerRadius = new CornerRadius(2) }, 25, 111);
            Place(c, new Border { Width = 9, Height = 19, Background = shadow, CornerRadius = new CornerRadius(2) }, 71, 111);
            RegisterButton(c, enabled, 0, 1, "M18,59 Q18,30 40,25 Q50,23 50,31 V53 L43,59Z", ColorBrush("#B95F58"));
            RegisterButton(c, enabled, 1, 2, "M56,31 Q56,23 63,25 Q84,29 87,59 H62 L56,53Z", ColorBrush("#DC8070"));
            Place(c, new Border { Width = 75, Height = 56, Background = ColorBrush("#AA5653"), BorderBrush = dark, BorderThickness = new Thickness(1.8), CornerRadius = new CornerRadius(5) }, 16, 59);
            Place(c, new Border { Width = 63, Height = 10, Background = dark, CornerRadius = new CornerRadius(3) }, 22, 62);
            RegisterButton(c, enabled, 2, 4, "M53,39 Q58,39 58,45 V50 Q58,56 53,56 Q48,56 48,50 V45 Q48,39 53,39Z", shadow);
            Place(c, new Border { Width = 48, Height = 23, Background = face, BorderBrush = rim, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3) }, 29, 84);
            Place(c, new TextBlock { Text = "POST", FontFamily = new FontFamily("Georgia"), FontWeight = FontWeights.Bold, FontSize = 12, Foreground = ink }, 36, 87);
            foreach (int code in new[]
            {
                1,
                2
            }

            )
            {
                var envelope = new Canvas
                {
                    RenderTransform = new RotateTransform(code == 1 ? -8 : 8, 52, 65)
                };
                Place(c, envelope);
                Place(envelope, new Border { Width = 39, Height = 23, Background = face, BorderBrush = rim, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(2) }, code == 1 ? 28 : 34, 44);
                int x = code == 1 ? 28 : 34;
                Draw(envelope, Shape("M{0},46 L{1},59 L{2},46", x + 1, x + 20, x + 38), null, shadow, 1);
                Heart(envelope, x + 20, 59, ColorBrush("#B44D55"));
                envelope.Visibility = Visibility.Hidden;
                WrapFeedback(code, envelope);
            }
        }

        void Mushroom(Canvas c, bool[] enabled)
        {
            Brush cocoa = ColorBrush("#79544F"), coral = Gradient("#FFD7B9", "#F7AC9F", "#E78691"), blush = ColorBrush("#EE9DA8");
            Draw(c, "M18,128 Q32,119 52,122 Q80,118 94,130 Q84,141 52,140 Q19,141 11,133Z", Mint, rim, .9);
            Draw(c, "M34,65 Q29,82 26,100 Q25,122 43,127 Q57,132 72,124 Q82,116 77,100 Q74,81 68,65Z", Gradient("#FFF4DC", "#FFF1D6", "#EDD2BB"), cocoa, 1.6);
            // A shallow, smooth underside replaces the sharp teeth of the earlier draft.
            Draw(c, "M7,68 Q51,57 98,68 Q99,78 82,83 Q49,94 18,82 Q5,77 7,68Z", Gradient("#FFF2D6", "#F3D3AF", "#DDB390"), cocoa, 1.3);
            RegisterButton(c, enabled, 0, 1, "M8,68 C4,52 17,28 36,22 Q47,18 49,25 V46 Q42,48 42,57 V65 Q27,70 8,68Z", coral);
            RegisterButton(c, enabled, 1, 2, "M56,25 Q58,18 69,23 C89,30 101,52 98,68 Q80,71 63,65 V57 Q63,48 56,46Z", coral);
            RegisterButton(c, enabled, 2, 4, "M52,49 Q58,49 58,56 V62 Q58,68 52,68 Q46,68 46,62 V56 Q46,49 52,49Z", Mint);
            Dot(c, 22, 43, 11, 7, Cream);
            Dot(c, 33, 29, 9, 6, Cream);
            Dot(c, 25, 59, 7, 5, Cream);
            Dot(c, 66, 31, 10, 7, Cream);
            Dot(c, 76, 47, 12, 8, Cream);
            Dot(c, 72, 61, 7, 4, Cream);
            Draw(c, "M15,53 Q18,39 26,34", null, ColorBrush("#FFE8CF"), 2.1);
            Dot(c, 37, 99, 5, 8, cocoa);
            Dot(c, 63, 99, 5, 8, cocoa);
            Dot(c, 38, 100, 1.5, 2, Cream);
            Dot(c, 64, 100, 1.5, 2, Cream);
            Dot(c, 29, 108, 10, 4, blush);
            Dot(c, 67, 108, 10, 4, blush);
            Draw(c, "M48,110 Q52,115 57,110", null, cocoa, 1.4);
            Draw(c, "M33,120 Q29,119 29,123 Q34,128 43,126 M63,126 Q74,128 77,123 Q77,119 73,120", face, rim, .9);
            Flower(c, 18, 130);
            // The effects are retained shapes, switched only on input changes.
            foreach (int code in new[]
            {
                1,
                2
            }

            )
            {
                var glow = new Canvas();
                Place(c, glow);
                int start = code == 1 ? 22 : 63;
                for (int n = 0; n < 3; n++)
                    Draw(glow, Shape("M{0},75 L{1},82", start + n * 8, start + 4 + n * 6), null, ColorBrush("#FFF6B8"), 1.8);
                Dot(glow, code == 1 ? 6 : 97, 49, 3, 3, Cream);
                Glint(glow, code == 1 ? 13 : 93, 36, Cream);
                glow.Visibility = Visibility.Hidden;
                WrapFeedback(code, glow);
            }
        }
    }
}
