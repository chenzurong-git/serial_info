using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SerialInfo
{
    internal sealed class FilterToggleButton : Control
    {
        private readonly UiFonts _fonts;
        private readonly float _scale;
        private bool _checked;
        private bool _hover;
        private bool _pressed;

        public event EventHandler Toggled;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                }
            }
        }

        public FilterToggleButton(UiFonts fonts, float scale)
        {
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
            Size = new Size(Sc(92), Sc(38));
            Text = "隐藏蓝牙";
            AccessibleRole = AccessibleRole.CheckButton;
            AccessibleName = "隐藏蓝牙串口";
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
            bool wasPressed = _pressed;
            _pressed = false;
            Invalidate();

            if (wasPressed &&
                e.Button == MouseButtons.Left &&
                ClientRectangle.Contains(e.Location))
            {
                Toggle();
            }
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Toggle();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }

        private void Toggle()
        {
            _checked = !_checked;
            Invalidate();

            EventHandler handler = Toggled;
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
            Color fill;
            Color border;
            Color textColor;

            if (_checked)
            {
                if (_pressed)
                {
                    fill = Color.FromArgb(212, 230, 255);
                    border = UiTheme.AccentHover;
                    textColor = UiTheme.AccentHover;
                }
                else if (_hover)
                {
                    fill = Color.FromArgb(224, 238, 255);
                    border = UiTheme.Accent;
                    textColor = UiTheme.AccentHover;
                }
                else
                {
                    fill = UiTheme.AccentSoft;
                    border = UiTheme.Accent;
                    textColor = UiTheme.Accent;
                }
            }
            else
            {
                if (_pressed)
                {
                    fill = Color.FromArgb(238, 244, 252);
                    border = Color.FromArgb(145, 202, 255);
                    textColor = UiTheme.Accent;
                }
                else if (_hover)
                {
                    fill = Color.FromArgb(245, 250, 255);
                    border = Color.FromArgb(145, 202, 255);
                    textColor = UiTheme.Accent;
                }
                else
                {
                    fill = Color.White;
                    border = UiTheme.Border;
                    textColor = UiTheme.TextSecondary;
                }
            }

            using (GraphicsPath path = UiTheme.RoundedRectangle(bounds, Sc(10)))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(border, _checked ? 1.2f : 1f))
            {
                e.Graphics.FillPath(fillBrush, path);
                e.Graphics.DrawPath(borderPen, path);
            }

            int boxSize = Sc(13);
            int boxLeft = Sc(10);
            int boxTop = (Height - boxSize) / 2;
            RectangleF checkRect = new RectangleF(boxLeft, boxTop, boxSize, boxSize);

            if (_checked)
            {
                using (GraphicsPath checkPath = UiTheme.RoundedRectangle(checkRect, Sc(3.5f)))
                using (SolidBrush checkFill = new SolidBrush(UiTheme.Accent))
                {
                    e.Graphics.FillPath(checkFill, checkPath);
                }

                using (Pen tickPen = new Pen(Color.White, Math.Max(1.5f, _scale * 1.6f)))
                {
                    tickPen.StartCap = LineCap.Round;
                    tickPen.EndCap = LineCap.Round;
                    tickPen.LineJoin = LineJoin.Round;
                    PointF[] points = new PointF[]
                    {
                        new PointF(boxLeft + boxSize * 0.24f, boxTop + boxSize * 0.52f),
                        new PointF(boxLeft + boxSize * 0.44f, boxTop + boxSize * 0.72f),
                        new PointF(boxLeft + boxSize * 0.78f, boxTop + boxSize * 0.30f)
                    };
                    e.Graphics.DrawLines(tickPen, points);
                }
            }
            else
            {
                using (GraphicsPath checkPath = UiTheme.RoundedRectangle(checkRect, Sc(3.5f)))
                using (Pen checkBorder = new Pen(_hover ? UiTheme.Accent : UiTheme.TextMuted, 1.2f))
                {
                    e.Graphics.DrawPath(checkBorder, checkPath);
                }
            }

            int textLeft = boxLeft + boxSize + Sc(5);
            Rectangle textBounds = new Rectangle(
                textLeft,
                0,
                Math.Max(10, Width - textLeft - Sc(6)),
                Height);
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                _fonts.Footer,
                textBounds,
                textColor,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine);
        }

        private int Sc(float value)
        {
            return (int)Math.Round(value * _scale);
        }
    }
}
