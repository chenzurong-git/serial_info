using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace SerialInfo
{
    internal sealed class TrayApplicationContext : ApplicationContext
    {
        private readonly EventWaitHandle _showEvent;
        private readonly Control _dispatcher;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _menu;
        private ToolStripMenuItem _hideBluetoothItem;
        private ToolStripMenuItem _startupItem;
        private readonly System.Windows.Forms.Timer _refreshTimer;
        private readonly Icon _trayIcon;
        private readonly Font _menuFont;
        private readonly RegisteredWaitHandle _showWait;

        private PortPopupForm _popup;
        private string _portSignature;
        private int _lastVisibleCount = -1;
        private bool _disposed;

        public TrayApplicationContext(EventWaitHandle showEvent)
        {
            _showEvent = showEvent;
            _dispatcher = new Control();
            _dispatcher.CreateControl();

            _trayIcon = TrayIconFactory.Create();
            _menuFont = CreateMenuFont();
            _menu = BuildMenu();

            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = _trayIcon;
            _notifyIcon.Text = AppInfo.WindowTitle;
            _notifyIcon.ContextMenuStrip = _menu;
            _notifyIcon.Visible = true;
            _notifyIcon.MouseClick += OnTrayMouseClick;

            _refreshTimer = new System.Windows.Forms.Timer();
            _refreshTimer.Interval = 1000;
            _refreshTimer.Tick += delegate { RefreshTrayState(false); };
            _refreshTimer.Start();

            _showWait = ThreadPool.RegisterWaitForSingleObject(
                _showEvent,
                OnShowSignal,
                null,
                Timeout.Infinite,
                false);

            AppSettings.Changed += OnSettingsChanged;

            RefreshTrayState(true);
        }

        private Font CreateMenuFont()
        {
            try
            {
                return new Font("Microsoft YaHei UI", 9.25f, FontStyle.Regular, GraphicsUnit.Point);
            }
            catch
            {
                return new Font(FontFamily.GenericSansSerif, 9.25f, FontStyle.Regular, GraphicsUnit.Point);
            }
        }

        private ContextMenuStrip BuildMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = _menuFont;
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = true;

            ToolStripMenuItem openItem = new ToolStripMenuItem("打开串口面板");
            openItem.Click += delegate { ShowPopup(); };

            ToolStripMenuItem refreshItem = new ToolStripMenuItem("刷新设备列表");
            refreshItem.Click += delegate { RefreshAndShow(); };

            _hideBluetoothItem = new ToolStripMenuItem("隐藏蓝牙串口");
            _hideBluetoothItem.Click += delegate { ToggleHideBluetooth(); };

            _startupItem = new ToolStripMenuItem("开机自动启动");
            _startupItem.Click += delegate { ToggleStartup(); };

            ToolStripMenuItem versionItem = new ToolStripMenuItem(
                "版本 " + AppInfo.DisplayVersion);
            versionItem.Enabled = false;

            ToolStripMenuItem exitItem = new ToolStripMenuItem("退出");
            exitItem.Click += delegate { ExitApplication(); };

            menu.Items.Add(openItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(refreshItem);
            menu.Items.Add(_hideBluetoothItem);
            menu.Items.Add(_startupItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(versionItem);
            menu.Items.Add(exitItem);
            menu.Opening += delegate
            {
                _hideBluetoothItem.Checked = AppSettings.HideBluetoothPorts;
                _startupItem.Checked = StartupManager.IsEnabled();
            };
            return menu;
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                TogglePopup();
            }
        }

        private void TogglePopup()
        {
            if (_popup != null && !_popup.IsDisposed && _popup.Visible)
            {
                _popup.Hide();
                return;
            }

            if (_popup != null &&
                !_popup.IsDisposed &&
                (DateTime.UtcNow - _popup.LastDeactivatedUtc).TotalMilliseconds < 350)
            {
                return;
            }

            ShowPopup();
        }

        private void ShowPopup()
        {
            if (_popup == null || _popup.IsDisposed)
            {
                _popup = new PortPopupForm();
            }

            _popup.ShowNearTray();
        }

        private void RefreshAndShow()
        {
            RefreshTrayState(true);
            if (_popup != null && !_popup.IsDisposed && _popup.Visible)
            {
                _popup.RefreshPortsAsync(true);
            }
        }

        private void RefreshTrayState(bool forcePopupRefresh)
        {
            int visibleCount;
            string[] ports = SerialPortInfoProvider.ObservePortNames(
                AppSettings.HideBluetoothPorts,
                out visibleCount);
            string signature = string.Join("|", ports);
            bool changed = !string.Equals(
                signature,
                _portSignature,
                StringComparison.Ordinal);

            if (changed || visibleCount != _lastVisibleCount)
            {
                _portSignature = signature;
                _lastVisibleCount = visibleCount;
                UpdateTrayToolTip(visibleCount);
            }

            if ((changed || forcePopupRefresh) &&
                _popup != null &&
                !_popup.IsDisposed &&
                _popup.Visible)
            {
                _popup.RefreshPortsAsync(false);
            }
        }

        private void ToggleHideBluetooth()
        {
            bool hide = !AppSettings.HideBluetoothPorts;
            AppSettings.HideBluetoothPorts = hide;
            _hideBluetoothItem.Checked = hide;
        }

        private void OnSettingsChanged(object sender, EventArgs e)
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                if (_dispatcher.IsHandleCreated)
                {
                    _dispatcher.BeginInvoke(new MethodInvoker(delegate
                    {
                        if (!_disposed)
                        {
                            RefreshTrayState(false);
                        }
                    }));
                }
            }
            catch (Exception exception)
            {
                ErrorReporter.Write("Refresh tray after settings change", exception);
            }
        }

        private void UpdateTrayToolTip(int count)
        {
            string text = count == 0
                ? AppInfo.WindowTitle + " · 未检测到串口"
                : AppInfo.WindowTitle + " · " + count + " 个串口";
            if (text.Length > 63)
            {
                text = text.Substring(0, 63);
            }
            _notifyIcon.Text = text;
        }

        private void ToggleStartup()
        {
            try
            {
                bool enable = !StartupManager.IsEnabled();
                StartupManager.SetEnabled(enable);
                _startupItem.Checked = StartupManager.IsEnabled();
                _notifyIcon.ShowBalloonTip(
                    2200,
                    "串口信息",
                    enable ? "已启用开机自动启动" : "已关闭开机自动启动",
                    ToolTipIcon.Info);
            }
            catch (Exception exception)
            {
                ErrorReporter.Write("Toggle startup", exception);
                MessageBox.Show(
                    "无法修改开机启动设置。\n\n" + exception.Message,
                    "串口信息",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }


        private void OnShowSignal(object state, bool timedOut)
        {
            if (timedOut || _disposed)
            {
                return;
            }

            try
            {
                if (_dispatcher.IsHandleCreated)
                {
                    _dispatcher.BeginInvoke(new MethodInvoker(ShowPopup));
                }
            }
            catch (Exception exception)
            {
                ErrorReporter.Write("Show existing instance", exception);
            }
        }

        private void ExitApplication()
        {
            _notifyIcon.Visible = false;
            if (_popup != null && !_popup.IsDisposed)
            {
                _popup.CloseForExit();
            }
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                AppSettings.Changed -= OnSettingsChanged;
                if (_showWait != null)
                {
                    _showWait.Unregister(null);
                }
                if (_refreshTimer != null)
                {
                    _refreshTimer.Stop();
                    _refreshTimer.Dispose();
                }
                if (_notifyIcon != null)
                {
                    _notifyIcon.Visible = false;
                    _notifyIcon.Dispose();
                }
                if (_menu != null)
                {
                    _menu.Dispose();
                }
                if (_popup != null && !_popup.IsDisposed)
                {
                    _popup.CloseForExit();
                    _popup.Dispose();
                }
                if (_trayIcon != null)
                {
                    _trayIcon.Dispose();
                }
                if (_menuFont != null)
                {
                    _menuFont.Dispose();
                }
                if (_dispatcher != null && !_dispatcher.IsDisposed)
                {
                    _dispatcher.Dispose();
                }
            }

            base.Dispose(disposing);
        }
    }
}
