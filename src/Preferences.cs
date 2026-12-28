using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using System.Linq;
using Forms = System.Windows.Forms;

namespace ScreenKey
{
    public class Binding
    {
        public int Code { get; set; }
        public string Label { get; set; }
        public int Row { get; set; }

        public string DisplayCode
        {
            get
            {
                return ((Forms.Keys)Code).ToString();
            }
        }

        public Binding()
        {
        }

        public override string ToString()
        {
            return string.Format("第 {0} 行    {1}   →   {2}", Row, (Forms.Keys)Code, Label);
        }

        public Binding(Forms.Keys key, string label, int row)
        {
            Code = (int)key;
            Label = label;
            Row = row;
        }
    }

    public class Preferences
    {
        public int Opacity = 92, Scale = 100;
        public string Theme = "竞速线框";
        public bool Mouse = true;
        public bool[] Buttons =
        {
            true,
            true,
            true,
            false,
            false
        };
        public double Left = double.NaN, Top = double.NaN;
        public List<Binding> Keys = new List<Binding>();
        public static readonly string[] Themes =
        {
            "竞速线框",
            "复古奶油",
            "午夜霓虹",
            PeachTheme.Name,
            CharacterTheme.Names[0],
            CharacterTheme.Names[1],
            CharacterTheme.Names[2],
            CharacterTheme.Names[3]
        };
        public static Preferences Default()
        {
            var p = new Preferences();
            string[][] rows =
            {
                new[]
                {
                    "Tab",
                    "Q",
                    "W",
                    "E",
                    "R"
                },
                new[]
                {
                    "LShiftKey",
                    "A",
                    "S",
                    "D",
                    "F"
                },
                new[]
                {
                    "LControlKey",
                    "Z",
                    "X",
                    "C",
                    "V"
                },
                new[]
                {
                    "LMenu",
                    "Space"
                }
            };
            for (int i = 0; i < rows.Length; i++)
                foreach (var name in rows[i])
                {
                    var key = (Forms.Keys)Enum.Parse(typeof(Forms.Keys), name);
                    p.Keys.Add(new Binding(key, KeyName((int)key), i + 1));
                }

            return p;
        }

        public static string KeyName(int code)
        {
            switch ((Forms.Keys)code)
            {
                case Forms.Keys.LShiftKey:
                    return "Shift";
                case Forms.Keys.RShiftKey:
                    return "RShift";
                case Forms.Keys.LControlKey:
                    return "Ctrl";
                case Forms.Keys.RControlKey:
                    return "RCtrl";
                case Forms.Keys.LMenu:
                    return "Alt";
                case Forms.Keys.RMenu:
                    return "RAlt";
                case Forms.Keys.Return:
                    return "Enter";
                case Forms.Keys.Escape:
                    return "Esc";
                case Forms.Keys.Capital:
                    return "Caps";
                case Forms.Keys.Prior:
                    return "PgUp";
                case Forms.Keys.Next:
                    return "PgDn";
                case Forms.Keys.Back:
                    return "⌫";
                case Forms.Keys.Left:
                    return "←";
                case Forms.Keys.Right:
                    return "→";
                case Forms.Keys.Up:
                    return "↑";
                case Forms.Keys.Down:
                    return "↓";
            }

            if (code >= 48 && code <= 57)
                return ((char)code).ToString();
            return ((Forms.Keys)code).ToString();
        }

        static string ConfigPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScreenKey", "settings.xml");
            }
        }

        public static Preferences Load()
        {
            return Load(ConfigPath);
        }

        internal static Preferences Load(string path)
        {
            if (!File.Exists(path))
                return Default();
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    var p = (Preferences)new XmlSerializer(typeof(Preferences)).Deserialize(stream);
                    p.Opacity = Math.Max(15, Math.Min(100, p.Opacity));
                    p.Scale = Math.Max(50, Math.Min(200, p.Scale));
                    string[] previousThemes =
                    {
                        "暗色描边",
                        "浅色描边",
                        "霓虹青"
                    };
                    int previousTheme = Array.IndexOf(previousThemes, p.Theme);
                    if (previousTheme >= 0)
                        p.Theme = Themes[previousTheme];
                    if (!Themes.Contains(p.Theme))
                        p.Theme = Themes[0];
                    if (p.Buttons == null || p.Buttons.Length != 5)
                        p.Buttons = Default().Buttons;
                    p.Keys = (p.Keys ?? new List<Binding>()).Where(k => k != null && k.Code >= 8 && k.Code <= 254 && k.Row >= 1 && k.Row <= 8).GroupBy(k => k.Code).Select(g => g.First()).ToList();
                    return p;
                }
            }
            catch (InvalidOperationException)
            {
                return Default();
            }
            catch (IOException)
            {
                return Default();
            }
        }

        public void Save()
        {
            Save(ConfigPath);
        }

        internal void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + ".tmp";
            using (var stream = File.Create(temp))
                new XmlSerializer(typeof(Preferences)).Serialize(stream, this);
            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
        }
    }
}
