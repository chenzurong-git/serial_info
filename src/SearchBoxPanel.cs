using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SerialInfo
{
    internal sealed class SearchBoxPanel : Panel
    {
        private readonly UiFonts _fonts;
        private readonly float _scale;
        private bool _focused;
        private bool _hover;

        public TextBox Input { get; private set; }

        public SearchBoxPanel(UiFonts fonts, float scale)
        {
            _fonts = fonts;
            _scale = scale;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
            BackColor = Color.White;
            Cursor = Cursors.IBeam;

            Input = new TextBox();
            Input.BorderStyle = BorderStyle.None;
            Input.BackColor = Color.White;
            Input.ForeColor = UiTheme.TextPrimary;
            Input.Font = fonts.Search;
            Input.GotFocus += delegate { _focused = true; Invalidate(); };
            Input.LostFocus += delegate { _focused = false; Invalidate(); };
            Controls.Add(Input);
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

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Input.Focus();
            base.OnMouseDown(e);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            int left = Sc(39);
            int top = Math.Max(0, (Height - Input.PreferredHeight) / 2 - Sc(1));
            Input.SetBounds(left, top, Math.Max(10, Width - left - Sc(13)), Input.PreferredHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = UiTheme.RoundedRectangle(bounds, Sc(10)))
            using (SolidBrush background = new SolidBrush(
                _focused ? Color.White : (_hover ? Color.FromArgb(252, 253, 255) : Color.White)))
            {
                e.Graphics.FillPath(background, path);
            }

            Color borderColor = _focused
                ? UiTheme.Accent
                : (_hover ? Color.FromArgb(174, 202, 238) : UiTheme.Border);
            using (GraphicsPath path = UiTheme.RoundedRectangle(bounds, Sc(10)))
            using (Pen border = new Pen(borderColor, _focused ? 1.4f : 1f))
            {
                e.Graphics.DrawPath(border, path);
            }

            float centerY = Height / 2f;
            float iconX = Sc(17f);
            using (Pen pen = new Pen(
                _focused ? UiTheme.Accent : UiTheme.TextMuted,
                Math.Max(1.3f, _scale * 1.4f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                e.Graphics.DrawEllipse(
                    pen,
                    iconX - Sc(5.2f),
                    centerY - Sc(5.2f),
                    Sc(9.5f),
                    Sc(9.5f));
                e.Graphics.DrawLine(
                    pen,
                    iconX + Sc(3f),
                    centerY + Sc(3f),
                    iconX + Sc(7f),
                    centerY + Sc(7f));
            }

            base.OnPaint(e);
        }

        private int Sc(float value)
        {
            return (int)Math.Round(value * _scale);
        }
    }
}