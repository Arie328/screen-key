using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ScreenKey
{
    internal class Settings : Form
    {
        readonly Preferences prefs;
        readonly Action changed;
        readonly Overlay overlay;
        readonly ListBox bindings = new ListBox
        {
            Dock = DockStyle.Fill,
            IntegralHeight = false
        };
        readonly ComboBox key = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 135
        };
        readonly NumericUpDown row = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 8,
            Width = 48
        };
        readonly TextBox label = new TextBox
        {
            Width = 100,
            MaxLength = 12
        };
        sealed class Choice
        {
            public int Code;
            public override string ToString()
            {
                return ((Keys)Code).ToString();
            }
        }

        public Settings(Preferences prefs, Overlay overlay, Action changed)
        {
            this.prefs = prefs;
            this.overlay = overlay;
            this.changed = changed;
            Text = "Screen Key · 桌面键鼠设置";
            Font = SystemFonts.MessageBoxFont;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(605, 440);
            MinimumSize = new Size(590, 455);
            AutoScaleMode = AutoScaleMode.Dpi;
            var tabs = new TabControl
            {
                Dock = DockStyle.Fill
            };
            Controls.Add(tabs);
            var appearance = new TabPage("外观与位置");
            var keyboard = new TabPage("键位映射");
            var mouse = new TabPage("鼠标");
            tabs.TabPages.AddRange(new[] { appearance, keyboard, mouse });
            var body = Stack(appearance);
            Slider(body, "按键不透明度", 15, 100, prefs.Opacity, v => prefs.Opacity = v);
            Slider(body, "显示大小", 50, 200, prefs.Scale, v => prefs.Scale = v);
            var themes = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 150
            };
            themes.Items.AddRange(Preferences.Themes);
            themes.SelectedItem = prefs.Theme;
            themes.SelectedIndexChanged += (s, e) =>
            {
                prefs.Theme = (string)themes.SelectedItem;
                changed();
            };
            Line(body, Caption("显示样式"), themes);
            var move = new CheckBox
            {
                Text = "解锁位置，拖动任意键帽移动面板",
                AutoSize = true
            };
            move.CheckedChanged += (s, e) => overlay.SetMoving(move.Checked);
            Line(body, move);
            Line(body, ButtonFor("放回右下角", () =>
            {
                prefs.Left = prefs.Top = double.NaN;
                changed();
            }));
            FormClosed += (s, e) => overlay.SetMoving(false);
            var editor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 4,
                ColumnCount = 1,
                Padding = new Padding(10)
            };
            keyboard.Controls.Add(editor);
            editor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            editor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            editor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            editor.Controls.Add(Caption("选择实际按键，填写面板上的文字。行号从上到下，同一行按列表顺序显示。"), 0, 0);
            editor.Controls.Add(bindings, 0, 1);
            var choices = Enum.GetValues(typeof(Keys)).Cast<Keys>().Select(k => (int)k).Distinct().Where(c => c >= 8 && c <= 254).OrderBy(c => ((Keys)c).ToString()).Select(c => new Choice { Code = c }).ToArray();
            key.Items.AddRange(choices);
            key.SelectedIndex = 0;
            var fields = Bar();
            fields.Controls.AddRange(new Control[] { Caption("触发键"), key, Caption("显示"), label, Caption("行"), row });
            editor.Controls.Add(fields, 0, 2);
            var actions = Bar();
            actions.Controls.AddRange(new Control[] { ButtonFor("新增", () => Apply(false)), ButtonFor("更新所选", () => Apply(true)), ButtonFor("删除", Remove), ButtonFor("同一行左移", () => MoveKey(-1)), ButtonFor("同一行右移", () => MoveKey(1)) });
            editor.Controls.Add(actions, 0, 3);
            bindings.SelectedIndexChanged += (s, e) =>
            {
                var k = Selected();
                if (k == null)
                    return;
                key.SelectedItem = choices.FirstOrDefault(c => c.Code == k.Code);
                label.Text = k.Label;
                row.Value = k.Row;
            };
            RefreshList(null);
            var mb = Stack(mouse);
            var show = new CheckBox
            {
                Text = "显示鼠标",
                Checked = prefs.Mouse,
                AutoSize = true
            };
            Line(mb, show);
            var buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Enabled = prefs.Mouse
            };
            mb.Controls.Add(buttons);
            var names = new[]
            {
                "左键",
                "右键",
                "中键（按下滚轮）",
                "侧键 M4",
                "侧键 M5"
            };
            for (int i = 0; i < names.Length; i++)
            {
                int n = i;
                var cb = new CheckBox
                {
                    Text = names[i],
                    AutoSize = true,
                    Checked = prefs.Buttons[i]
                };
                buttons.Controls.Add(cb);
                cb.CheckedChanged += (s, e) =>
                {
                    prefs.Buttons[n] = cb.Checked;
                    changed();
                };
            }

            show.CheckedChanged += (s, e) =>
            {
                prefs.Mouse = buttons.Enabled = show.Checked;
                changed();
            };
        }

        static FlowLayoutPanel Stack(Control host)
        {
            var p = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(12),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            host.Controls.Add(p);
            return p;
        }

        static FlowLayoutPanel Bar()
        {
            return new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 0, 4)
            };
        }

        static void Line(Control host, params Control[] items)
        {
            var p = Bar();
            p.Controls.AddRange(items);
            host.Controls.Add(p);
        }

        static Label Caption(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Margin = new Padding(3, 7, 5, 3)
            };
        }

        static Button ButtonFor(string text, Action a)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true
            };
            b.Click += (s, e) => a();
            return b;
        }

        void Slider(Control host, string title, int min, int max, int value, Action<int> set)
        {
            var t = new TrackBar
            {
                Minimum = min,
                Maximum = max,
                Value = value,
                Width = 245,
                TickFrequency = 10,
                SmallChange = 1,
                LargeChange = 5
            };
            var display = Caption(value + "%");
            Line(host, Caption(title), t, display);
            t.ValueChanged += (s, e) =>
            {
                display.Text = t.Value + "%";
                set(t.Value);
                changed();
            };
        }

        Binding Selected()
        {
            return bindings.SelectedItem as Binding;
        }

        void RefreshList(Binding selected)
        {
            bindings.BeginUpdate();
            bindings.Items.Clear();
            foreach (var k in prefs.Keys.OrderBy(b => b.Row))
                bindings.Items.Add(k);
            bindings.EndUpdate();
            if (selected != null)
                bindings.SelectedItem = selected;
        }

        void Apply(bool update)
        {
            var old = Selected();
            if (update && old == null)
                return;
            var c = (Choice)key.SelectedItem;
            if (c == null)
                return;
            if (prefs.Keys.Any(k => k.Code == c.Code && (!update || k != old)))
            {
                MessageBox.Show(this, "这个触发键已在面板中。选中已有映射后可以更新它。", "Screen Key");
                return;
            }

            var target = update ? old : new Binding();
            target.Code = c.Code;
            target.Label = String.IsNullOrWhiteSpace(label.Text) ? Preferences.KeyName(c.Code) : label.Text.Trim();
            target.Row = (int)row.Value;
            if (!update)
                prefs.Keys.Add(target);
            RefreshList(target);
            changed();
        }

        void Remove()
        {
            var selected = Selected();
            if (selected == null)
                return;
            prefs.Keys.Remove(selected);
            RefreshList(null);
            changed();
        }

        void MoveKey(int step)
        {
            var selected = Selected();
            if (selected == null)
                return;
            var inRow = prefs.Keys.Where(k => k.Row == selected.Row).ToList();
            int to = inRow.IndexOf(selected) + step;
            if (to < 0 || to >= inRow.Count)
                return;
            int a = prefs.Keys.IndexOf(selected), b = prefs.Keys.IndexOf(inRow[to]);
            prefs.Keys[a] = prefs.Keys[b];
            prefs.Keys[b] = selected;
            RefreshList(selected);
            changed();
        }
    }
}
