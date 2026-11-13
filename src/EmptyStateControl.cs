using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SerialInfo
{
    internal sealed class EmptyStateControl : Control
    {
        private readonly string _title;
        private readonly string _subtitle;
        private readonly UiFonts _fonts;
        private readonly float _scale;

        public EmptyStateControl(string title, string subtitle, UiFonts fonts, float scale)
        {
            _title = title;
            _subtitle = subtitle;
            _fonts = fonts;
            _scale = scale;

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.UserPaint,
                true);
            BackColor = Color.Transparent;
            Height = Sc(240);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            int contentHeight = Sc(142);
            int top = Math.Max(Sc(8), (Height - contentHeight) / 2);
            int centerX = Width / 2;
            RectangleF iconCircle = new RectangleF(
                centerX - Sc(32),
                top,
                Sc(64),
                Sc(64));

            using (SolidBrush circleBrush = new SolidBrush(UiTheme.AccentSoft))
            {
                e.Graphics.FillEllipse(circleBrush, iconCircle);
            }

            DrawPortGlyph(e.Graphics, centerX, top + Sc(32));

            Rectangle titleBounds = new Rectangle(
                Sc(12),
                top + Sc(78),
                Width - Sc(24),
                Sc(24));
            TextRenderer.DrawText(
                e.Graphics,
                _title,
                _fonts.EmptyTitle,
                titleBounds,
                UiTheme.TextPrimary,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);

            Rectangle subtitleBounds = new Rectangle(
                Sc(20),
                top + Sc(105),
                Width - Sc(40),
                Sc(30));
            TextRenderer.DrawText(
                e.Graphics,
                _subtitle,
                _fonts.EmptySubtitle,
                subtitleBounds,
                UiTheme.TextMuted,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.Top |
                TextFormatFlags.WordBreak |
                TextFormatFlags.NoPadding);
        }

        private void DrawPortGlyph(Graphics graphics, int centerX, int centerY)
        {
            using (Pen cable = new Pen(UiTheme.Accent, Math.Max(1.8f, _scale * 2f)))
            {
                cable.StartCap = LineCap.Round;
                cable.EndCap = LineCap.Round;
                graphics.DrawLine(
                    cable,
                    centerX,
                    centerY - Sc(21),
                    centerX,
                    centerY - Sc(8));
            }

            RectangleF connector = new RectangleF(
                centerX - Sc(17),
                centerY - Sc(9),
                Sc(34),
                Sc(21));
            using (GraphicsPath connectorPath = UiTheme.RoundedRectangle(connector, Sc(5)))
            using (SolidBrush fill = new SolidBrush(UiTheme.Accent))
            {
                graphics.FillPath(fill, connectorPath);
            }

            using (SolidBrush pin = new SolidBrush(Color.White))
            {
                graphics.FillEllipse(
                    pin,
                    centerX - Sc(11),
                    centerY + Sc(1),
                    Sc(5),
                    Sc(5));
                graphics.FillEllipse(
                    pin,
                    centerX - Sc(2.5f),
                    centerY + Sc(1),
                    Sc(5),
                    Sc(5));
                graphics.FillEllipse(
                    pin,
                    centerX + Sc(6),
                    centerY + Sc(1),
                    Sc(5),
                    Sc(5));
            }
        }

        private int Sc(float value)
        {
            return (int)Math.Round(value * _scale);
        }
    }
}