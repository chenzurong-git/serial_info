using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SerialInfo
{
    internal sealed class PortPopupForm : Form
    {
        private const int EmSetCueBanner = 0x1501;
        private const int DwmWindowCornerPreference = 33;
        private const int DwmWindowCornerRound = 2;

        private readonly UiFonts _fonts;
        private readonly float _scale;
        private readonly SearchBoxPanel _searchBox;
        private readonly RefreshButton _refreshButton;
        private readonly IconButton _closeButton;
        private readonly DoubleBufferedFlowPanel _list;
        private readonly Timer _toastTimer;
        private readonly ToolTip _toolTip;

        private List<SerialPortInfo> _allPorts = new List<SerialPortInfo>();
        private int _visibleCount;
        private bool _loading;
        private bool _refreshing;
        private bool _refreshQueued;
        private bool _allowClose;
        private string _errorMessage;
        private string _toastMessage;
        private DateTime _updatedAt;

        public PortPopupForm()
        {
            _scale = UiTheme.GetSystemScale();
            _fonts = new UiFonts();

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            AutoScaleMode = AutoScaleMode.None;
            BackColor = UiTheme.Surface;
            ClientSize = new Size(Sc(420), Sc(580));
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            KeyPreview = true;
            DoubleBuffered = true;

            _searchBox = new SearchBoxPanel(_fonts, _scale);
            _searchBox.Input.TextChanged += delegate
            {
                if (!_loading)
                {
                    ApplyFilter();
                }
            };
            _searchBox.Input.KeyDown += OnSearchKeyDown;

            _refreshButton = new RefreshButton(_fonts);
            _refreshButton.Click += delegate { RefreshPortsAsync(true); };

            _closeButton = new IconButton(IconGlyph.Close);
            _closeButton.Click += delegate { Hide(); };

            _list = new DoubleBufferedFlowPanel();
            _list.AutoScroll = true;
            _list.BackColor = UiTheme.Surface;
            _list.FlowDirection = FlowDirection.TopDown;
            _list.WrapContents = false;
            _list.Padding = new Padding(0, Sc(2), 0, Sc(4));
            _list.ClientSizeChanged += delegate { ResizeItems(); };

            _toastTimer = new Timer();
            _toastTimer.Interval = 2200;
            _toastTimer.Tick += delegate
            {
                _toastTimer.Stop();
                _toastMessage = null;
                Invalidate();
            };

            _toolTip = new ToolTip();
            _toolTip.InitialDelay = 450;
            _toolTip.ReshowDelay = 100;
            _toolTip.AutoPopDelay = 12000;
            _toolTip.SetToolTip(_refreshButton, "刷新设备列表 (F5)");
            _toolTip.SetToolTip(_closeButton, "关闭 (Esc)");

            Controls.Add(_searchBox);
            Controls.Add(_refreshButton);
            Controls.Add(_closeButton);
            Controls.Add(_list);

            UpdateWindowRegion();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ClassStyle |= 0x00020000;
                return parameters;
            }
        }

        public void ShowNearTray()
        {
            int margin = Sc(12);
            Screen screen = Screen.FromPoint(Cursor.Position);
            Rectangle area = screen.WorkingArea;
            int maximumHeight = Math.Max(Sc(360), area.Height - margin * 2);
            Height = Math.Min(Sc(580), maximumHeight);
            Width = Math.Min(Sc(420), area.Width - margin * 2);

            int x = area.Right - Width - margin;
            int y = area.Bottom - Height - margin;
            x = Math.Max(area.Left + margin, x);
            y = Math.Max(area.Top + margin, y);
            Location = new Point(x, y);

            _toastMessage = null;
            if (!Visible)
            {
                Show();
            }
            BringToFront();
            Activate();
            RefreshPortsAsync(_allPorts.Count == 0);
        }        public void RefreshPortsAsync(bool showLoading)
        {
            if (_refreshing)
            {
                _refreshQueued = true;
                return;
            }

            _refreshing = true;
            _errorMessage = null;
            _refreshButton.Enabled = false;

            if (showLoading && _allPorts.Count == 0)
            {
                _loading = true;
                BuildList();
                Invalidate();
            }

            Task.Run(new Func<List<SerialPortInfo>>(SerialPortInfoProvider.Query))
                .ContinueWith(delegate(Task<List<SerialPortInfo>> task)
                {
                    if (IsDisposed)
                    {
                        return;
                    }

                    try
                    {
                        if (task.IsFaulted)
                        {
                            Exception exception = task.Exception;
                            if (exception != null && exception.InnerException != null)
                            {
                                exception = exception.InnerException;
                            }
                            _errorMessage = exception == null ? "未知错误" : exception.Message;
                            ErrorReporter.Write("Query serial ports", exception);
                            _loading = false;
                            if (_allPorts.Count == 0)
                            {
                                BuildList();
                            }
                            else
                            {
                                ApplyFilter();
                                ShowToast("刷新失败，显示上次结果");
                            }
                        }
                        else
                        {
                            _allPorts = task.Result ?? new List<SerialPortInfo>();
                            _updatedAt = DateTime.Now;
                            _loading = false;
                            ApplyFilter();
                        }
                    }
                    finally
                    {
                        _refreshing = false;
                        _refreshButton.Enabled = true;
                        if (_refreshQueued)
                        {
                            _refreshQueued = false;
                            RefreshPortsAsync(false);
                        }
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        public DateTime LastDeactivatedUtc { get; private set; }

        public void CloseForExit()
        {
            _allowClose = true;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            NativeMethods.SendMessage(
                _searchBox.Input.Handle,
                EmSetCueBanner,
                new IntPtr(1),
                "搜索 COM 号或设备名称");

            int cornerPreference = DwmWindowCornerRound;
            NativeMethods.DwmSetWindowAttribute(
                Handle,
                DwmWindowCornerPreference,
                ref cornerPreference,
                sizeof(int));
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!_allowClose && Visible)
            {
                LastDeactivatedUtc = DateTime.UtcNow;
                Hide();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (_searchBox.Input.TextLength > 0)
                {
                    _searchBox.Input.Clear();
                }
                else
                {
                    Hide();
                }
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F5 ||
                (e.Control && e.KeyCode == Keys.R))
            {
                RefreshPortsAsync(true);
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateWindowRegion();
            PerformLayout();
            ResizeItems();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_searchBox == null || _list == null)
            {
                return;
            }

            int margin = Sc(20);
            int searchTop = Sc(88);
            int searchHeight = Sc(38);
            int listTop = searchTop + searchHeight + Sc(12);
            int footerHeight = Sc(48);
            int listHeight = Math.Max(Sc(120), Height - footerHeight - Sc(8) - listTop);

            _refreshButton.SetBounds(Width - Sc(116), Sc(21), Sc(58), Sc(30));
            _closeButton.SetBounds(Width - Sc(46), Sc(21), Sc(30), Sc(30));
            _searchBox.SetBounds(margin, searchTop, Width - margin * 2, searchHeight);
            _list.SetBounds(margin, listTop, Width - margin * 2, listHeight);
        }        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            int headerHeight = Sc(74);
            using (SolidBrush headerBrush = new SolidBrush(Color.White))
            {
                e.Graphics.FillRectangle(headerBrush, 0, 0, Width, headerHeight);
            }

            using (Pen divider = new Pen(UiTheme.Divider, 1f))
            {
                e.Graphics.DrawLine(divider, 0, headerHeight, Width, headerHeight);
                e.Graphics.DrawLine(
                    divider,
                    Sc(20),
                    Height - Sc(48),
                    Width - Sc(20),
                    Height - Sc(48));
            }

            Rectangle titleBounds = new Rectangle(
                Sc(20),
                Sc(10),
                Width - Sc(160),
                Sc(28));
            TextRenderer.DrawText(
                e.Graphics,
                "串口信息",
                _fonts.HeaderTitle,
                titleBounds,
                UiTheme.TextPrimary,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine);

            string subtitle = BuildSubtitle();
            Color indicator = GetIndicatorColor();
            using (SolidBrush indicatorBrush = new SolidBrush(indicator))
            {
                e.Graphics.FillEllipse(
                    indicatorBrush,
                    Sc(20),
                    Sc(46),
                    Sc(7),
                    Sc(7));
            }

            Rectangle subtitleBounds = new Rectangle(
                Sc(33),
                Sc(38),
                Width - Sc(160),
                Sc(22));
            TextRenderer.DrawText(
                e.Graphics,
                subtitle,
                _fonts.Subtitle,
                subtitleBounds,
                UiTheme.TextSecondary,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);

            DrawFooter(e.Graphics);

            using (GraphicsPath borderPath = UiTheme.RoundedRectangle(
                new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f),
                Sc(14)))
            using (Pen borderPen = new Pen(UiTheme.Border, 1f))
            {
                e.Graphics.DrawPath(borderPen, borderPath);
            }
        }

        private void DrawFooter(Graphics graphics)
        {
            string timeText = _updatedAt == DateTime.MinValue
                ? string.Empty
                : _updatedAt.ToString("HH:mm:ss") + " 更新";
            Size timeSize = string.IsNullOrEmpty(timeText)
                ? Size.Empty
                : TextRenderer.MeasureText(timeText, _fonts.Footer);

            int rightReserve = string.IsNullOrEmpty(timeText) ? 0 : timeSize.Width + Sc(16);
            Rectangle hintBounds = new Rectangle(
                Sc(20),
                Height - Sc(34),
                Width - Sc(40) - rightReserve,
                Sc(20));
            string hint = string.IsNullOrEmpty(_toastMessage)
                ? "单击设备卡片可复制完整信息"
                : _toastMessage;
            TextRenderer.DrawText(
                graphics,
                hint,
                _fonts.Footer,
                hintBounds,
                string.IsNullOrEmpty(_toastMessage) ? UiTheme.TextMuted : UiTheme.Accent,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);

            if (!string.IsNullOrEmpty(timeText))
            {
                Rectangle timeBounds = new Rectangle(
                    Width - Sc(20) - timeSize.Width,
                    Height - Sc(34),
                    timeSize.Width,
                    Sc(20));
                TextRenderer.DrawText(
                    graphics,
                    timeText,
                    _fonts.Footer,
                    timeBounds,
                    UiTheme.TextMuted,
                    TextFormatFlags.Right |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding |
                    TextFormatFlags.SingleLine);
            }
        }        private void ApplyFilter()
        {
            string query = (_searchBox.Input.Text ?? string.Empty).Trim();
            List<SerialPortInfo> filtered = new List<SerialPortInfo>();

            for (int i = 0; i < _allPorts.Count; i++)
            {
                SerialPortInfo info = _allPorts[i];
                if (query.Length == 0 ||
                    (info.SearchText ?? string.Empty).IndexOf(
                        query,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    filtered.Add(info);
                }
            }

            _visibleCount = filtered.Count;
            BuildList(filtered);
            Invalidate();
        }

        private void BuildList()
        {
            BuildList(new List<SerialPortInfo>());
        }

        private void BuildList(List<SerialPortInfo> filtered)
        {
            _list.SuspendLayout();
            try
            {
                while (_list.Controls.Count > 0)
                {
                    Control control = _list.Controls[0];
                    _list.Controls.RemoveAt(0);
                    control.Dispose();
                }

                if (_loading && _allPorts.Count == 0)
                {
                    AddEmptyState("正在读取串口信息…", "正在扫描当前系统已连接的设备");
                    return;
                }

                if (!string.IsNullOrEmpty(_errorMessage) && _allPorts.Count == 0)
                {
                    AddEmptyState("读取串口信息失败", "请点击右上角刷新按钮重试");
                    return;
                }

                if (_allPorts.Count == 0)
                {
                    AddEmptyState("未检测到串口设备", "连接设备后点击右上角刷新按钮");
                    return;
                }

                if (filtered.Count == 0)
                {
                    AddEmptyState("没有匹配的串口", "换一个 COM 号或设备名称试试");
                    return;
                }

                for (int i = 0; i < filtered.Count; i++)
                {
                    PortCard card = new PortCard(filtered[i], _fonts, _scale);
                    card.Margin = new Padding(0, 0, 0, Sc(8));
                    card.CardActivated += OnCardActivated;
                    _list.Controls.Add(card);
                    _toolTip.SetToolTip(card, filtered[i].CopyText);
                }
            }
            finally
            {
                _list.ResumeLayout(true);
                ResizeItems();
            }
        }

        private void AddEmptyState(string title, string subtitle)
        {
            EmptyStateControl empty = new EmptyStateControl(
                title,
                subtitle,
                _fonts,
                _scale);
            empty.Margin = new Padding(0);
            _list.Controls.Add(empty);
        }

        private void ResizeItems()
        {
            if (_list == null || _list.IsDisposed)
            {
                return;
            }

            int width = Math.Max(Sc(120), _list.ClientSize.Width - Sc(2));
            for (int i = 0; i < _list.Controls.Count; i++)
            {
                Control control = _list.Controls[i];
                PortCard card = control as PortCard;
                EmptyStateControl empty = control as EmptyStateControl;
                if (card != null)
                {
                    card.Width = width;
                    card.Height = Sc(84);
                }
                else if (empty != null)
                {
                    empty.Width = width;
                    empty.Height = Math.Max(Sc(180), _list.ClientSize.Height - Sc(8));
                }
            }
        }        private void OnCardActivated(object sender, EventArgs e)
        {
            PortCard card = sender as PortCard;
            if (card == null)
            {
                return;
            }

            try
            {
                Clipboard.SetDataObject(card.Info.CopyText, true);
                ShowToast("已复制 " + card.Info.PortName + " 的设备信息");
            }
            catch (Exception exception)
            {
                ErrorReporter.Write("Copy serial port info", exception);
                ShowToast("复制失败，请重试");
            }
        }

        private void ShowToast(string message)
        {
            _toastMessage = message;
            _toastTimer.Stop();
            _toastTimer.Start();
            Invalidate();
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (_searchBox.Input.TextLength > 0)
                {
                    _searchBox.Input.Clear();
                }
                else
                {
                    Hide();
                }
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F5 ||
                (e.Control && e.KeyCode == Keys.R))
            {
                RefreshPortsAsync(true);
                e.SuppressKeyPress = true;
            }
        }

        private string BuildSubtitle()
        {
            if (_loading && _allPorts.Count == 0)
            {
                return "正在扫描串口…";
            }
            if (!string.IsNullOrEmpty(_errorMessage) && _allPorts.Count == 0)
            {
                return "读取失败，请点击刷新重试";
            }
            if (_allPorts.Count == 0)
            {
                return "当前没有可用串口";
            }

            string query = (_searchBox.Input.Text ?? string.Empty).Trim();
            if (query.Length > 0)
            {
                return "显示 " + _visibleCount + " / " + _allPorts.Count + " 个串口";
            }

            return "已连接 " + _allPorts.Count + " 个串口";
        }

        private Color GetIndicatorColor()
        {
            if (!string.IsNullOrEmpty(_errorMessage) && _allPorts.Count == 0)
            {
                return UiTheme.Danger;
            }
            if (_loading)
            {
                return UiTheme.Accent;
            }
            return _allPorts.Count > 0 ? UiTheme.Success : UiTheme.TextMuted;
        }

        private void UpdateWindowRegion()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            using (GraphicsPath path = UiTheme.RoundedRectangle(
                new RectangleF(0f, 0f, Width, Height),
                Sc(14)))
            {
                Region oldRegion = Region;
                Region = new Region(path);
                if (oldRegion != null)
                {
                    oldRegion.Dispose();
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toastTimer.Dispose();
                _toolTip.Dispose();
                _fonts.Dispose();
            }
            base.Dispose(disposing);
        }

        private int Sc(float value)
        {
            return (int)Math.Round(value * _scale);
        }
    }
}