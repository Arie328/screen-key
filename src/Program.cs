using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("键映")]
[assembly: AssemblyProduct("键映")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]
namespace ScreenKey
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool owner;
            using (var mutex = new Mutex(true, @"Local\ScreenKey.Desktop.v1", out owner))
            {
                if (!owner)
                {
                    try
                    {
                        using (var signal = EventWaitHandle.OpenExisting(@"Local\ScreenKey.Settings.v1"))
                            signal.Set();
                    }
                    catch (WaitHandleCannotBeOpenedException)
                    {
                    }

                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ScreenKey.Settings.v1"))
                using (var context = new TrayContext(signal))
                    Application.Run(context);
            }
        }
    }

    sealed class TrayContext : ApplicationContext
    {
        readonly Preferences prefs = Preferences.Load();
        readonly Overlay overlay;
        readonly NotifyIcon tray;
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer
        {
            Interval = 250
        };
        readonly RegisteredWaitHandle settingsRequest;
        volatile bool exiting;
        Settings settings;
        bool dirty;
        readonly Icon appIcon;
        public TrayContext(EventWaitHandle signal)
        {
            overlay = new Overlay(prefs);
            overlay.PositionSaved = ScheduleSave;
            overlay.Show();
            menu.Items.Add("设置…", null, (s, e) => OpenSettings());
            var toggle = menu.Items.Add("隐藏面板", null, (s, e) =>
            {
                if (overlay.IsVisible)
                    overlay.Hide();
                else
                    overlay.Show();
            });
            menu.Opening += (s, e) => toggle.Text = overlay.IsVisible ? "隐藏面板" : "显示面板";
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, (s, e) => ExitThread());
            appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            tray = new NotifyIcon
            {
                Icon = appIcon,
                Text = "键映 · 双击打开设置",
                ContextMenuStrip = menu,
                Visible = true
            };
            tray.DoubleClick += (s, e) => OpenSettings();
            settingsRequest = ThreadPool.RegisterWaitForSingleObject(signal, (state, timedOut) =>
            {
                if (!exiting)
                    overlay.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (!exiting)
                            OpenSettings();
                    }));
            }, null, Timeout.Infinite, false);
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                Save();
            };
        }

        void ScheduleSave()
        {
            dirty = true;
            timer.Start();
        }

        void OpenSettings()
        {
            if (settings == null)
            {
                settings = new Settings(prefs, overlay, ScheduleSave);
                settings.Closed += (s, e) => settings = null;
            }

            if (!settings.IsVisible)
                settings.Show();
            settings.WindowState = System.Windows.WindowState.Normal;
            settings.Activate();
        }

        void Save()
        {
            dirty = false;
            try
            {
                prefs.Save();
            }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is UnauthorizedAccessException))
                    throw;
                tray.ShowBalloonTip(4000, "键映", "设置保存失败：" + ex.Message, ToolTipIcon.Warning);
            }
        }

        protected override void ExitThreadCore()
        {
            exiting = true;
            settingsRequest.Unregister(null);
            if (dirty)
                Save();
            timer.Stop();
            if (settings != null)
                settings.Close();
            overlay.Close();
            tray.Visible = false;
            tray.Dispose();
            appIcon.Dispose();
            menu.Dispose();
            timer.Dispose();
            base.ExitThreadCore();
        }
    }
}
