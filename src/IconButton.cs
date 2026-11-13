using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SerialInfo
{
    internal enum IconGlyph
    {
        Refresh,
        Close
    }

    internal sealed class IconButton : Control
    {
        private readonly IconGlyph _glyph;
        private bool _hover;

        public IconButton(IconGlyph glyph)
        {
            _glyph = glyph;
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
            Size = new Size(30, 30);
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

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Min(Width, Height) / 30f;
            Color color = Enabled ? UiTheme.TextSecondary : Color.FromArgb(190, 198, 208);

            if (_hover && Enabled)
            {
                using (SolidBrush brush = new SolidBrush(UiTheme.AccentSoft))
                {
                    e.Graphics.FillEllipse(
                        brush,
                        new RectangleF(1f * scale, 1f * scale, 28f * scale, 28f * scale));
                }
                color = UiTheme.Accent;
            }

            using (Pen pen = new Pen(color, Math.Max(1.6f, 1.9f * scale)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                if (_glyph == IconGlyph.Close)
                {
                    e.Graphics.DrawLine(
                        pen,
                        10.5f * scale,
                        10.5f * scale,
                        19.5f * scale,
                        19.5f * scale);
                    e.Graphics.DrawLine(
                        pen,
                        19.5f * scale,
                        10.5f * scale,
                        10.5f * scale,
                        19.5f * scale);
                }
                else
                {
                    RectangleF arc = new RectangleF(
                        8.5f * scale,
                        8.5f * scale,
                        13f * scale,
                        13f * scale);
                    e.Graphics.DrawArc(pen, arc, 42f, 286f);

                    PointF tip = new PointF(19.7f * scale, 9.4f * scale);
                    e.Graphics.DrawLine(
                        pen,
                        tip,
                        new PointF(15.6f * scale, 9.4f * scale));
                    e.Graphics.DrawLine(
                        pen,
                        tip,
                        new PointF(19.7f * scale, 13.5f * scale));
                }
            }

            base.OnPaint(e);
        }
    }
}