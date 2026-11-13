using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SerialInfo
{
    internal sealed class PortCard : Control
    {
        private readonly SerialPortInfo _info;
        private readonly UiFonts _fonts;
        private readonly float _scale;
        private bool _hover;

        public SerialPortInfo Info
        {
            get { return _info; }
        }

        public event EventHandler CardActivated;

        public PortCard(SerialPortInfo info, UiFonts fonts, float scale)
        {
            _info = info;
            _fonts = fonts;
            _scale = scale;

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.UserPaint,
                true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
            Height = Sc(84);
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = info.PortName + " " + info.DisplayName;
            Text = info.CopyText;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                ActivateCard();
            }
            base.OnMouseClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                ActivateCard();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }

        private void ActivateCard()
        {
            EventHandler handler = CardActivated;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = UiTheme.RoundedRectangle(bounds, Sc(10)))
            using (SolidBrush background = new SolidBrush(
                _hover ? Color.FromArgb(245, 250, 255) : Color.White))
            using (Pen border = new Pen(
                _hover ? Color.FromArgb(145, 202, 255) : UiTheme.Border,
                1f))
            {
                e.Graphics.FillPath(background, path);
                e.Graphics.DrawPath(border, path);
            }

            using (GraphicsPath accentPath = UiTheme.RoundedRectangle(
                new RectangleF(Sc(1), Sc(17), Sc(3), Height - Sc(34)),
                1.5f))
            using (SolidBrush accentBrush = new SolidBrush(
                _hover ? UiTheme.Accent : Color.FromArgb(112, 170, 240)))
            {
                e.Graphics.FillPath(accentBrush, accentPath);
            }

            string status = string.IsNullOrEmpty(_info.Status) ? "可用" : _info.Status;
            bool isProblem = status.StartsWith("异常", StringComparison.Ordinal) ||
                status.StartsWith("未启动", StringComparison.Ordinal);
            Color badgeTextColor = isProblem ? UiTheme.Danger : UiTheme.Success;
            Color badgeFillColor = isProblem ? UiTheme.DangerSoft : UiTheme.SuccessSoft;

            Size badgeTextSize = TextRenderer.MeasureText(status, _fonts.Badge);
            int badgeHeight = Sc(20);
            int badgeWidth = badgeTextSize.Width + Sc(14);
            Rectangle badgeBounds = new Rectangle(
                Width - Sc(14) - badgeWidth,
                Sc(11),
                badgeWidth,
                badgeHeight);

            using (GraphicsPath badgePath = UiTheme.RoundedRectangle(badgeBounds, Sc(10)))
            using (SolidBrush badgeBrush = new SolidBrush(badgeFillColor))
            {
                e.Graphics.FillPath(badgeBrush, badgePath);
            }

            TextRenderer.DrawText(
                e.Graphics,
                status,
                _fonts.Badge,
                badgeBounds,
                badgeTextColor,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine);

            Rectangle portBounds = new Rectangle(
                Sc(16),
                Sc(11),
                Math.Max(Sc(30), badgeBounds.Left - Sc(24)),
                Sc(22));
            TextRenderer.DrawText(
                e.Graphics,
                _info.PortName,
                _fonts.CardPort,
                portBounds,
                UiTheme.TextPrimary,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);

            Rectangle nameBounds = new Rectangle(
                Sc(16),
                Sc(38),
                Width - Sc(32),
                Sc(19));
            TextRenderer.DrawText(
                e.Graphics,
                _info.DisplayName,
                _fonts.CardName,
                nameBounds,
                UiTheme.TextSecondary,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);

            string meta = _info.ShortMeta;
            if (!string.IsNullOrEmpty(meta))
            {
                Rectangle metaBounds = new Rectangle(
                    Sc(16),
                    Sc(60),
                    Width - Sc(32),
                    Sc(17));
                TextRenderer.DrawText(
                    e.Graphics,
                    meta,
                    _fonts.CardMeta,
                    metaBounds,
                    UiTheme.TextMuted,
                    TextFormatFlags.Left |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding |
                    TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis);
            }

            if (Focused)
            {
                Rectangle focusBounds = new Rectangle(
                    Sc(4),
                    Sc(4),
                    Width - Sc(8),
                    Height - Sc(8));
                ControlPaint.DrawFocusRectangle(e.Graphics, focusBounds, UiTheme.Accent, Color.White);
            }
        }

        private int Sc(float value)
        {
            return (int)Math.Round(value * _scale);
        }
    }
}