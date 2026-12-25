using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ScreenKey
{
    internal sealed class PeachTheme
    {
        internal const string Name = "蜜桃方糖";
        readonly Dictionary<int, Action<bool>> highlights;
        static readonly Brush Rim = Solid("#935666"), Ink = Solid("#693448"), Shine = Solid("#FFF9EB");
        static readonly Brush Pink = Jelly("#FFF1EA", "#FFC6CE", "#EF9DB6"), Blush = Jelly("#FFF0E0", "#FFD0CB", "#F1A6B1");
        static readonly Brush Mint = Jelly("#F4FFDF", "#C3EFCE", "#8DCBB4"), Honey = Jelly("#FFF7B9", "#FFDD75", "#F7AE53");
        static readonly Geometry Sparkle = Geometry.Parse("M0,-4 Q0.5,-0.5 4,0 Q0.5,0.5 0,4 Q-0.5,0.5 -4,0 Q-0.5,-0.5 0,-4 Z");
        internal PeachTheme(Dictionary<int, Action<bool>> highlights)
        {
            this.highlights = highlights;
        }

        static Color ColorOf(string rgb)
        {
            return (Color)ColorConverter.ConvertFromString(rgb);
        }

        static Brush Solid(string rgb)
        {
            var brush = new SolidColorBrush(ColorOf(rgb));
            brush.Freeze();
            return brush;
        }

        static Brush Jelly(string top, string mid, string bottom)
        {
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(.5, 0),
                EndPoint = new Point(.5, 1)
            };
            brush.GradientStops.Add(new GradientStop(ColorOf(top), 0));
            brush.GradientStops.Add(new GradientStop(ColorOf(mid), .55));
            brush.GradientStops.Add(new GradientStop(ColorOf(bottom), 1));
            brush.Freeze();
            return brush;
        }

        static Path Mark(Canvas c, string data, Brush fill, Brush stroke = null, double width = 1.5)
        {
            var p = new Path
            {
                Data = Geometry.Parse(data),
                Fill = fill,
                Stroke = stroke,
                StrokeThickness = width,
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            c.Children.Add(p);
            return p;
        }

        static void Put(Canvas c, UIElement item, double x, double y)
        {
            Canvas.SetLeft(item, x);
            Canvas.SetTop(item, y);
            c.Children.Add(item);
        }

        static void Dot(Canvas c, double x, double y, double w, double h, Brush fill)
        {
            Put(c, new Ellipse { Width = w, Height = h, Fill = fill }, x, y);
        }

        static Path Glint(Canvas c, double x, double y, double size)
        {
            var p = new Path
            {
                Data = Sparkle,
                Fill = Shine,
                RenderTransform = new ScaleTransform(size, size)
            };
            Put(c, p, x, y);
            return p;
        }

        internal FrameworkElement Keycap(Binding key)
        {
            string text = String.IsNullOrWhiteSpace(key.Label) ? Preferences.KeyName(key.Code) : key.Label;
            bool space = key.Code == 32;
            var label = new TextBlock
            {
                Text = text == Preferences.KeyName(key.Code) ? text.ToUpperInvariant() : text,
                FontFamily = new FontFamily("Trebuchet MS, Microsoft YaHei UI"),
                FontWeight = FontWeights.Bold,
                FontSize = text.Length > 2 ? 12 : 16,
                Foreground = Ink,
                TextAlignment = TextAlignment.Center
            };
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double width = Math.Max(space ? 139 : 39, label.DesiredSize.Width + (space ? 44 : 16));
            var c = new Canvas
            {
                Width = width,
                Height = 29,
                Margin = new Thickness(2, 2, 2, 2),
                Tag = key.Code
            };
            var idle = space ? Mint : text.Length > 2 ? Blush : Pink;
            var baseLayer = new Border
            {
                Width = width,
                Height = 27,
                CornerRadius = new CornerRadius(9),
                BorderBrush = Rim,
                BorderThickness = new Thickness(1.5),
                Background = Solid(space ? "#83ABA0" : "#B67186")
            };
            Put(c, baseLayer, 0, 2);
            var lid = new Canvas
            {
                Width = width,
                Height = 26
            };
            Put(c, lid, 0, 0);
            var face = new Border
            {
                Width = width,
                Height = 26,
                CornerRadius = new CornerRadius(9),
                BorderThickness = new Thickness(1.5),
                BorderBrush = Rim,
                Background = idle
            };
            Put(lid, face, 0, 0);
            Mark(lid, "M4,9 Q5,4 11,4", null, Shine, 2.2);
            if (space)
                foreach (double x in new[]
                {
                    16.0,
                    width - 16
                }

                )
                {
                    var heart = Mark(lid, "M0,4 C-8,-0.5 -3,-5 0,-2 C3,-5 8,-0.5 0,4 Z", Solid("#E998A7"), Solid("#AA7986"), .75);
                    Canvas.SetLeft(heart, x);
                    Canvas.SetTop(heart, 13);
                }

            label.Width = width;
            Put(lid, label, 0, (26 - label.DesiredSize.Height) / 2);
            var star = Glint(lid, width - 2, 1, 1);
            star.Visibility = Visibility.Hidden;
            highlights[key.Code] = down =>
            {
                face.Background = down ? Honey : idle;
                Canvas.SetTop(lid, down ? 2 : 0);
                star.Visibility = down ? Visibility.Visible : Visibility.Hidden;
            };
            return c;
        }

        internal Canvas Mouse(bool[] enabled)
        {
            var c = new Canvas
            {
                Width = 93,
                Height = 139,
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            Mark(c, "M47,17 C35,20 27,14 26,5 C35,4 44,8 47,17 Z", Solid("#B3E7AC"), Solid("#628F79"));
            Mark(c, "M45,17 C47,8 54,3 62,4 C60,12 54,17 45,17 Z", Solid("#86CFAD"), Solid("#507E6F"));
            Mark(c, "M42,18 Q42,12 46,8", null, Solid("#855F50"), 2.4);
            if (enabled[0])
            {
                var left = Button(c, 1, "M8,67 C8,41 20,14 39,17 Q43,18 43,23 L43,39 Q35,41 35,50 L35,64 Q35,67 31,67 Z", Pink);
                Mark(c, "M18,38 Q21,29 26,26", null, Shine, 3);
                var star = Glint(c, 10, 27, 1);
                star.Visibility = Visibility.Hidden;
                highlights[1] = down =>
                {
                    left.Fill = down ? Honey : Pink;
                    star.Visibility = down ? Visibility.Visible : Visibility.Hidden;
                };
            }

            if (enabled[1])
                Button(c, 2, "M51,18 C73,9 86,40 85,65 Q84,67 80,67 L59,67 Q56,67 56,64 L56,51 Q56,41 49,39 L49,23 Q49,19 51,18 Z", Pink);
            if (enabled[2])
                Button(c, 4, "M45,43 C51,42 52,47 52,51 L52,60 Q52,66 46,66 Q40,66 40,60 L40,51 Q40,44 45,43 Z", Mint);
            Mark(c, "M7,71 C19,68 31,72 46,71 C61,72 75,68 85,71 C90,100 73,125 53,132 Q49,134 46,138 Q42,134 37,133 C15,127 2,100 7,71 Z", Pink, Rim, 2);
            Mark(c, "M14,88 Q11,80 15,77", null, Shine, 3);
            foreach (double x in new[]
            {
                32.0,
                60
            }

            )
            {
                Dot(c, x - 3, 91, 6, 8, Ink);
                Dot(c, x - 1.6, 92, 1.8, 2, Shine);
            }

            var cheek = Solid("#E88BA5");
            Dot(c, 19, 99, 10, 5.5, cheek);
            Dot(c, 63, 99, 10, 5.5, cheek);
            Mark(c, "M41,101 Q43,105 46,101 Q49,105 52,101", null, Ink, 1.8);
            if (enabled[3])
                Button(c, 5, "M4,74 Q1,74 2,78 L4,86 Q6,89 9,86 L7,76 Q6,74 4,74 Z", Mint);
            if (enabled[4])
                Button(c, 6, "M7,90 Q4,90 5,94 L8,102 Q10,105 13,102 L10,93 Q9,90 7,90 Z", Mint);
            return c;
        }

        Path Button(Canvas c, int code, string geometry, Brush idle)
        {
            var part = Mark(c, geometry, idle, Rim, 1.8);
            part.Tag = code;
            highlights[code] = down => part.Fill = down ? Honey : idle;
            return part;
        }
    }
}
