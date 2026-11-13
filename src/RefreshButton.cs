using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SerialInfo
{
    internal sealed class RefreshButton : Control
    {
        private readonly UiFonts _fonts;
        private bool _hover;
        private bool _pressed;

        public RefreshButton(UiFonts fonts)
        {
            _fonts = fonts;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.UserPaint,
                true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
            Size = new Size(58, 30);
            Text = "刷新";
            AccessibleName = "刷新设备列表";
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
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill = Color.White;
            Color border = UiTheme.Border;
            Color text = UiTheme.TextSecondary;

            if (!Enabled)
            {
                border = UiTheme.Divider;
                text = Color.FromArgb(176, 184, 194);
            }
            else if (_pressed)
            {
                fill = Color.FromArgb(222, 236, 255);
                border = UiTheme.Accent;
                text = UiTheme.AccentHover;
            }
            else if (_hover)
            {
                fill = UiTheme.AccentSoft;
                border = Color.FromArgb(145, 202, 255);
                text = UiTheme.Accent;
            }

            using (GraphicsPath path = UiTheme.RoundedRectangle(bounds, 8f))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(border, 1f))
            {
                e.Graphics.FillPath(fillBrush, path);
                e.Graphics.DrawPath(borderPen, path);
            }

            Rectangle textBounds = new Rectangle(0, 0, Width, Height);
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                _fonts.Footer,
                textBounds,
                text,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine);
        }
    }
}