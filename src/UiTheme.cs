using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SerialInfo
{
    internal static class UiTheme
    {
        public static readonly Color Accent = Color.FromArgb(22, 104, 220);
        public static readonly Color AccentHover = Color.FromArgb(9, 88, 217);
        public static readonly Color AccentSoft = Color.FromArgb(235, 244, 255);
        public static readonly Color Surface = Color.FromArgb(247, 249, 252);
        public static readonly Color TextPrimary = Color.FromArgb(20, 40, 65);
        public static readonly Color TextSecondary = Color.FromArgb(91, 107, 128);
        public static readonly Color TextMuted = Color.FromArgb(132, 146, 164);
        public static readonly Color Border = Color.FromArgb(225, 232, 240);
        public static readonly Color Divider = Color.FromArgb(236, 241, 246);
        public static readonly Color Success = Color.FromArgb(27, 127, 75);
        public static readonly Color SuccessSoft = Color.FromArgb(232, 248, 240);
        public static readonly Color Danger = Color.FromArgb(190, 55, 55);
        public static readonly Color DangerSoft = Color.FromArgb(255, 239, 239);
        public static readonly Color InsertionAccent = Color.FromArgb(240, 142, 32);
        public static readonly Color InsertionAccentHover = Color.FromArgb(216, 113, 12);

        public static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return path;
            }

            float diameter = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
            if (diameter <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            RectangleF arc = new RectangleF(bounds.X, bounds.Y, diameter, diameter);
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Color Blend(Color first, Color second, float amount)
        {
            amount = Math.Max(0f, Math.Min(1f, amount));
            return Color.FromArgb(
                (int)(first.A + (second.A - first.A) * amount),
                (int)(first.R + (second.R - first.R) * amount),
                (int)(first.G + (second.G - first.G) * amount),
                (int)(first.B + (second.B - first.B) * amount));
        }

        public static float GetSystemScale()
        {
            using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
            {
                return Math.Max(1f, graphics.DpiX / 96f);
            }
        }
    }

    internal sealed class UiFonts : IDisposable
    {
        private readonly List<Font> _owned = new List<Font>();

        public Font HeaderTitle { get; private set; }
        public Font Subtitle { get; private set; }
        public Font Search { get; private set; }
        public Font CardPort { get; private set; }
        public Font CardName { get; private set; }
        public Font CardMeta { get; private set; }
        public Font Badge { get; private set; }
        public Font Footer { get; private set; }
        public Font EmptyTitle { get; private set; }
        public Font EmptySubtitle { get; private set; }

        public UiFonts()
        {
            HeaderTitle = Create(15.5f, FontStyle.Bold);
            Subtitle = Create(9f, FontStyle.Regular);
            Search = Create(9.5f, FontStyle.Regular);
            CardPort = Create(11.5f, FontStyle.Bold);
            CardName = Create(9.25f, FontStyle.Regular);
            CardMeta = Create(8.1f, FontStyle.Regular);
            Badge = Create(8f, FontStyle.Regular);
            Footer = Create(8.5f, FontStyle.Regular);
            EmptyTitle = Create(11.5f, FontStyle.Bold);
            EmptySubtitle = Create(8.75f, FontStyle.Regular);
        }

        private Font Create(float size, FontStyle style)
        {
            Font font;
            try
            {
                font = new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
            }
            catch
            {
                font = new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Point);
            }

            _owned.Add(font);
            return font;
        }

        public void Dispose()
        {
            for (int i = 0; i < _owned.Count; i++)
            {
                _owned[i].Dispose();
            }
            _owned.Clear();
        }
    }

    internal sealed class DoubleBufferedFlowPanel : FlowLayoutPanel
    {
        public DoubleBufferedFlowPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        }
    }
}