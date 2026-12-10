using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using WinFormsTimer = System.Windows.Forms.Timer;
using Microsoft.Win32;

namespace GlassClock
{
    public class AppContext : ApplicationContext
    {
        private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
        private const string AppName = "GlassClock";

        private AppConfig _config;
        private OverlayForm _overlay;
        private SettingsForm _settings;
        private NotifyIcon _tray;
        private WinFormsTimer _stateTimer;
        private WinFormsTimer _ntpTimer;
        private bool _syncing;

        public AppContext()
        {
            _config = ConfigStore.Load();
            _overlay = new OverlayForm(_config);
            _overlay.Show();

            _tray = new NotifyIcon();
            _tray.Icon = SystemIcons.Application;
            _tray.Text = "GlassClock 毛玻璃时间";
            _tray.Visible = true;
            _tray.DoubleClick += delegate { ShowSettings(); };

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("⚙ 设置", null, delegate { ShowSettings(); });
            menu.Items.Add("🕒 立即同步时间", null, delegate { SyncNtp(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate { ExitThread(); });
            _tray.ContextMenuStrip = menu;

            _stateTimer = new WinFormsTimer();
            _stateTimer.Interval = 500;
            _stateTimer.Tick += delegate { UpdateWindowState(); };
            _stateTimer.Start();

            _ntpTimer = new WinFormsTimer();
            _ntpTimer.Interval = Math.Max(1, _config.NtpIntervalMinutes) * 60 * 1000;
            _ntpTimer.Tick += delegate { SyncNtp(); };
            if (_config.UseNtp)
            {
                _ntpTimer.Start();
                SyncNtp();
            }

            ApplyAutoStart();
        }

        private void UpdateWindowState()
        {
            if (_config.LayerMode != 2)
            {
                _overlay.SetAutoHidden(false);
                return;
            }

            bool[] flags = new bool[2];
            DetectWindowState(flags);
            bool maximized = flags[0], fullscreen = flags[1];

            bool hide = false;
            if (_config.AutoHideCondition == 0) hide = maximized || fullscreen;
            else if (_config.AutoHideCondition == 1) hide = maximized;
            else hide = fullscreen;

            _overlay.SetAutoHidden(hide);
        }

        private void DetectWindowState(bool[] flags)
        {
            bool maximized = false, fullscreen = false;
            Rectangle overlayRect = new Rectangle(_config.X, _config.Y, _config.Width, _config.Height);
            Screen targetScreen = Screen.FromRectangle(overlayRect);

            NativeMethods.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (hWnd == IntPtr.Zero || hWnd == _overlay.Handle) return true;
                if (!NativeMethods.IsWindowVisible(hWnd)) return true;
                if (NativeMethods.IsCloaked(hWnd)) return true;

                string cls = NativeMethods.GetClassNameText(hWnd);
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd") return true;

                NativeMethods.RECT r;
                if (!NativeMethods.GetWindowRect(hWnd, out r)) return true;
                Rectangle rect = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
                if (rect.Width < 200 || rect.Height < 150) return true;
                if (!targetScreen.Bounds.IntersectsWith(rect)) return true;

                NativeMethods.WINDOWPLACEMENT wp = new NativeMethods.WINDOWPLACEMENT();
                wp.Length = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.WINDOWPLACEMENT));
                bool hasPlacement = NativeMethods.GetWindowPlacement(hWnd, ref wp);
                bool isMax = hasPlacement && wp.ShowCmd == 3;
                if (!isMax) isMax = NativeMethods.IsZoomed(hWnd);

                int style = NativeMethods.GetWindowLong(hWnd, NativeMethods.GWL_STYLE);
                bool noCaption = (style & NativeMethods.WS_CAPTION) == 0;
                Rectangle sb = targetScreen.Bounds;
                bool coversScreen = Math.Abs(rect.Left - sb.Left) <= 2 && Math.Abs(rect.Top - sb.Top) <= 2 &&
                                    Math.Abs(rect.Right - sb.Right) <= 2 && Math.Abs(rect.Bottom - sb.Bottom) <= 2;

                if (isMax) maximized = true;
                if (coversScreen && !isMax && noCaption) fullscreen = true;

                flags[0] = maximized;
                flags[1] = fullscreen;
                return !(maximized && fullscreen);
            }, IntPtr.Zero);
        }

        public void ShowSettings()
        {
            if (_settings == null || _settings.IsDisposed)
            {
                _settings = new SettingsForm(_config.Clone(), OnSettingsApplied, SyncNtp);
                _settings.StartPosition = FormStartPosition.CenterScreen;
            }
            if (!_settings.Visible) _settings.Show();
            _settings.BringToFront();
        }

        private void OnSettingsApplied(AppConfig newConfig)
        {
            _config = newConfig;
            _config.Normalize();
            ConfigStore.Save(_config);
            ApplyAutoStart();
            _overlay.ApplyConfig(_config);

            _ntpTimer.Interval = Math.Max(1, _config.NtpIntervalMinutes) * 60 * 1000;
            if (_config.UseNtp)
            {
                if (!_ntpTimer.Enabled) _ntpTimer.Start();
                SyncNtp();
            }
            else
            {
                _ntpTimer.Stop();
                _config.NtpOffsetTicks = 0;
                _overlay.SetNtpOffset(0);
            }
        }

        private void ApplyAutoStart()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (key == null) return;
                    if (_config.AutoStart)
                    {
                        string exe = Application.ExecutablePath;
                        key.SetValue(AppName, "\"" + exe + "\" --background", RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(AppName, false);
                    }
                }
            }
            catch
            {
                // 某些精简系统可能禁用注册表写入，静默跳过
            }
        }

        public void SyncNtp()
        {
            if (_syncing || !_config.UseNtp) return;
            _syncing = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                NtpResult result = NtpClient.Query(_config.NtpServer, 3000);
                if (result.Success)
                {
                    _config.NtpOffsetTicks = result.OffsetTicks;
                    _config.LastNtpSyncUtc = DateTime.UtcNow;
                    ConfigStore.Save(_config);
                    try
                    {
                        _overlay.BeginInvoke(new Action(delegate
                        {
                            _overlay.SetNtpOffset(_config.NtpOffsetTicks);
                        }), null);
                    }
                    catch { }
                }
                _syncing = false;
            });
        }

        protected override void ExitThreadCore()
        {
            if (_tray != null) _tray.Visible = false;
            if (_tray != null) _tray.Dispose();
            base.ExitThreadCore();
        }
    }
}
