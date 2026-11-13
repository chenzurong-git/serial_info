using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace SerialInfo
{
    internal static class TrayIconFactory
    {
        public static Icon Create()
        {
            using (Bitmap bitmap = new Bitmap(32, 32))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                RectangleF background = new RectangleF(1.5f, 1.5f, 29f, 29f);
                using (GraphicsPath path = UiTheme.RoundedRectangle(background, 8f))
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    background,
                    Color.FromArgb(33, 132, 244),
                    Color.FromArgb(13, 80, 204),
                    90f))
                {
                    graphics.FillPath(brush, path);
                }

                using (Pen highlight = new Pen(Color.FromArgb(65, 255, 255, 255), 1f))
                {
                    graphics.DrawArc(highlight, 4f, 4f, 24f, 24f, 205f, 130f);
                }

                using (Pen cable = new Pen(Color.White, 2.2f))
                {
                    cable.StartCap = LineCap.Round;
                    cable.EndCap = LineCap.Round;
                    graphics.DrawLine(cable, 16f, 4.5f, 16f, 11f);
                }

                RectangleF connector = new RectangleF(8f, 10f, 16f, 10.5f);
                using (GraphicsPath connectorPath = UiTheme.RoundedRectangle(connector, 3f))
                using (SolidBrush white = new SolidBrush(Color.White))
                {
                    graphics.FillPath(white, connectorPath);
                }

                using (SolidBrush blue = new SolidBrush(Color.FromArgb(18, 89, 205)))
                {
                    graphics.FillEllipse(blue, 11f, 14.3f, 2.8f, 2.8f);
                    graphics.FillEllipse(blue, 14.6f, 14.3f, 2.8f, 2.8f);
                    graphics.FillEllipse(blue, 18.2f, 14.3f, 2.8f, 2.8f);
                    graphics.FillRectangle(blue, 14f, 10f, 4f, 1.6f);
                }

                IntPtr handle = bitmap.GetHicon();
                try
                {
                    using (Icon temporary = Icon.FromHandle(handle))
                    {
                        return (Icon)temporary.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(handle);
                }
            }
        }
    }
}