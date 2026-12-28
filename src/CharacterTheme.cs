using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ScreenKey
{
    internal sealed partial class CharacterTheme
    {
        internal static readonly string[] Names =
        {
            "奶油猫爪",
            "蜂蜜小铺",
            "云朵晴天",
            "荷塘蛙蛙",
            "潮汐水母",
            "月面着陆",
            "午夜邮局",
            "雨后菌庭"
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
                },
                new[]
                {
                    "#638898",
                    "#293F55",
                    "#C7C2F0",
                    "#B8FFF1",
                    "#8CAFC5"
                },
                new[]
                {
                    "#435462",
                    "#E8EEE4",
                    "#D4D9D1",
                    "#F6C65F",
                    "#7C919A"
                },
                new[]
                {
                    "#785B50",
                    "#493F36",
                    "#F6E5C8",
                    "#EFD9A3",
                    "#C9AA89"
                },
                new[]
                {
                    "#72544D",
                    "#3C5D45",
                    "#BDD5A1",
                    "#FFD995",
                    "#84A279"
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
            if (style >= 4)
                return SceneKeycap(key);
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
                Width = style == 0 ? 148 : style >= 4 ? 112 : 104,
                Height = style == 0 ? 104 : 147,
                Margin = new Thickness(11, 8, 1, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            switch (style)
            {
                case 0:
                    var cat = Place(canvas, new Canvas
                    {
                        Width = 148,
                        Height = 120,
                        RenderTransform = new ScaleTransform(1, .84)
                    });
                    Cat(cat, enabled);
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
                case 4:
                    Jellyfish(canvas, enabled);
                    break;
                case 5:
                    Lander(canvas, enabled);
                    break;
                case 6:
                    Postbox(canvas, enabled);
                    break;
                case 7:
                    Mushroom(canvas, enabled);
                    break;
            }

            if (style != 0)
            {
                RegisterButton(canvas, enabled, 3, 5, "M5,79 Q2,80 3,84 L5,93 Q7,97 10,92 L9,83 Q9,79 5,79Z", Mint);
                RegisterButton(canvas, enabled, 4, 6, "M7,98 Q4,99 6,103 L8,111 Q11,115 13,110 L11,102 Q11,98 7,98Z", Mint);
            }
            return canvas;
        }

        void Cat(Canvas c, bool[] enabled)
        {
            var ivory = ColorBrush("#FFF5E6");
            var cocoa = ColorBrush("#754B36");
            var apricot = ColorBrush("#FFC49C");
            var coral = ColorBrush("#F3987E");
            var pawPink = ColorBrush("#FFD1B7");
            var wheelIdle = ColorBrush("#EFBEA0");
            Draw(c, "M17,51 Q17,33 28,24 Q37,17 49,29 Q75,24 100,29 Q112,18 121,24 Q132,32 132,51 Q143,68 141,83 Q140,104 112,107 Q75,112 38,107 Q9,104 8,83 Q6,68 17,51Z", ivory, cocoa, 2.6);
            Draw(c, "M28,32 Q30,27 35,30 L42,35 Q34,35 28,40Z M107,35 L114,30 Q119,27 122,33 L123,40Z", apricot);
            Draw(c, "M29,77 L28,81 M36,78 L35,82 M113,78 L114,82 M120,77 L121,81", null, apricot, 2.8);

            var openEyes = new Ellipse[2];
            var winks = new Path[2];
            var happyEyes = new Path[2];
            var paws = new Path[2];
            var toes = new Path[2];
            var pads = new Canvas[2];
            var hearts = new Canvas[2];
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 51 : 99;
                openEyes[side] = Dot(c, x - 4.5, 62, 9, 11, cocoa);
                winks[side] = Draw(c, side == 0 ? "M47,63 L55,68 L47,72" : "M103,63 L95,68 L103,72", null, cocoa, 2.7);
                happyEyes[side] = Draw(c, Shape("M{0},68 C{0},62 {1},62 {1},68", x - 4.5, x + 4.5), null, cocoa, 2.7);
                int pawX = side == 0 ? 38 : 111;
                paws[side] = Draw(c, Shape("M{0},113 Q{1},113 {2},106 Q{3},95 {4},98 Q{5},100 {6},108 Q{7},114 {0},113Z", pawX, pawX - 13, pawX - 12, pawX - 11, pawX + 1, pawX + 12, pawX + 12, pawX + 11), ivory, cocoa, 2);
                toes[side] = Draw(c, Shape("M{0},109 V112 M{1},109 V112", pawX - 4, pawX + 2), null, ColorBrush("#BA8B70"), 1.2);
                pads[side] = Place(c, new Canvas());
                Dot(pads[side], pawX - 3.5, 105, 7, 5, coral);
                Dot(pads[side], pawX - 7, 102, 2.7, 3, coral);
                Dot(pads[side], pawX - 1.5, 100, 3, 3.3, coral);
                Dot(pads[side], pawX + 4, 102, 2.7, 3, coral);
                hearts[side] = Place(c, new Canvas());
                Heart(hearts[side], side == 0 ? 14 : 136, 26, coral);
                Draw(hearts[side], side == 0 ? "M5,18 L2,15 M11,15 L10,11" : "M139,15 L140,11 M144,18 L147,15", null, cocoa, 1.3);
                if (enabled[side])
                    paws[side].Tag = side == 0 ? 1 : 2;
            }

            var smile = Place(c, new Canvas());
            Draw(smile, "M70,82 C71,92 79,92 80,82", coral, cocoa, 1.8);
            Draw(c, "M68,77 C66,83 74,85 75,79 C76,85 84,83 82,77", null, cocoa, 2.1);
            Path wheel = null;
            var wheelRays = Place(c, new Canvas());
            if (enabled[2])
            {
                wheel = Draw(c, "M75,21 Q81,21 81,28 V31 Q81,38 75,38 Q69,38 69,31 V28 Q69,21 75,21Z", wheelIdle, cocoa, 1.7);
                wheel.Tag = 4;
                Draw(wheelRays, "M71,16 L69,12 M79,16 L81,12", null, coral, 1.8);
            }

            // Every expression is derived from all held buttons, so releases also
            // restore the correct face while another mouse button is still held.
            var held = new bool[3];
            Action refresh = () =>
            {
                for (int side = 0; side < 2; side++)
                {
                    openEyes[side].Visibility = held[side] || held[2] ? Visibility.Hidden : Visibility.Visible;
                    winks[side].Visibility = held[side] && !held[2] ? Visibility.Visible : Visibility.Hidden;
                    happyEyes[side].Visibility = held[2] ? Visibility.Visible : Visibility.Hidden;
                    paws[side].Fill = held[side] ? pawPink : ivory;
                    toes[side].Visibility = held[side] ? Visibility.Hidden : Visibility.Visible;
                    pads[side].Visibility = held[side] ? Visibility.Visible : Visibility.Hidden;
                    hearts[side].Visibility = held[side] ? Visibility.Visible : Visibility.Hidden;
                }

                smile.Visibility = held[2] ? Visibility.Visible : Visibility.Hidden;
                wheelRays.Visibility = held[2] ? Visibility.Visible : Visibility.Hidden;
                if (wheel != null)
                    wheel.Fill = held[2] ? coral : wheelIdle;
            };
            for (int slot = 0; slot < 3; slot++)
            {
                int button = slot;
                if (enabled[button])
                    highlights[button == 2 ? 4 : button + 1] = down =>
                    {
                        held[button] = down;
                        refresh();
                    };
            }

            refresh();
            for (int side = 0; side < 2; side++)
            {
                if (!enabled[side + 3])
                    continue;
                int x = side == 0 ? 10 : 138;
                var extra = Draw(c, Shape("M{0},104 Q{1},104 {1},109 V111 Q{1},116 {0},116 Q{2},116 {2},111 V109 Q{2},104 {0},104Z", x, x + 4, x - 4), ivory, cocoa, 1.5);
                int code = side + 5;
                extra.Tag = code;
                highlights[code] = down => extra.Fill = down ? coral : ivory;
            }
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
            Draw(c, "M12,119 Q30,110 51,113 Q80,109 96,121 Q90,132 55,134 Q20,134 9,125Z", Mint, rim, 1);
            Draw(c, "M24,78 Q14,100 25,117 Q33,127 52,127 Q73,127 82,114 Q90,95 77,78Z", face, rim, 1.7);
            Draw(c, "M23,56 Q51,38 81,56 Q98,76 74,83 Q51,92 28,83 Q7,78 23,56Z", face, rim, 1.5);
            RegisterButton(c, enabled, 0, 1, "M11,61 Q8,46 21,38 Q15,20 29,18 Q47,17 45,37 L48,44 V70 Q40,78 25,77 Q12,77 11,61Z");
            RegisterButton(c, enabled, 1, 2, "M55,44 L57,37 Q54,18 72,18 Q88,20 81,38 Q96,46 93,63 Q92,77 78,78 Q63,79 55,70Z");
            Dot(c, 24, 23, 17, 18, Cream);
            Dot(c, 61, 23, 17, 18, Cream);
            Dot(c, 29, 27, 7, 10, ink);
            Dot(c, 66, 27, 7, 10, ink);
            Dot(c, 30, 28, 2.5, 3, Cream);
            Dot(c, 67, 28, 2.5, 3, Cream);
            RegisterButton(c, enabled, 2, 4, "M51,46 Q56,46 56,52 V58 Q56,65 51,65 Q46,65 46,58 V52 Q46,46 51,46Z", Mint);
            Dot(c, 22, 64, 13, 5, Pink);
            Dot(c, 69, 64, 13, 5, Pink);
            Draw(c, "M43,68 Q51,76 59,68", null, ink, 1.5);
            Dot(c, 35, 87, 33, 26, Gradient("#F7F4C4", "#F2EDBC", "#DFDFAB"));
            Draw(c, "M31,90 Q19,93 23,104 Q24,108 30,106 M73,90 Q85,93 81,103 Q80,107 74,105", face, rim, 1.2);
            Draw(c, "M29,111 Q14,110 18,120 Q19,125 36,123 M73,111 Q88,110 85,120 Q84,125 67,123", face, rim, 1.2);
            Draw(c, "M23,119 L22,122 M28,119 V123 M75,119 V123 M80,119 L81,122", null, rim, .8);
            Flower(c, 15, 119);
            var sprout = new Canvas();
            Place(c, sprout);
            Draw(sprout, "M51,19 L50,10 Q41,11 42,5 Q48,3 51,9 Q54,2 61,5 Q62,12 52,12Z", Mint, rim, 1);
            Heart(sprout, 95, 35, Pink);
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
