using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace VolturaTextClock.Library
{
    public static class TextClock
    {
        private const float FlickerAverage = .88f;
        private const float FlickerAmplitude = .12f;

        public static float GetIntensity(TextClockTheme theme, DateTime time) =>
            theme.Flicker ? FlickerAverage + FlickerAmplitude * (float)Math.Sin(time.TimeOfDay.TotalSeconds * 4) : 1;

        public static float GetMinimumIntensity(TextClockTheme theme) => theme.Flicker ? FlickerAverage - FlickerAmplitude : 1;

        public static Bitmap Render(TextClockTheme theme, Size size, DateTime time, Image background = null, float intensity = 1) =>
            Render(theme, size, time, background, intensity, Color.FromArgb(20, 24, 29));

        public static Bitmap Render(TextClockTheme theme, Size size, DateTime time, Image background, float intensity, Color canvasColor,
            Color? activeOutline = null, Color? inactiveOutline = null)
        {
            if (size.Width <= 0 || size.Height <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            var image = new Bitmap(size.Width, size.Height);
            using var graphics = Graphics.FromImage(image);
            graphics.Clear(canvasColor);
            if (background != null) graphics.DrawImage(background, new Rectangle(Point.Empty, size));
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            var reading = ClockCalculator.GetReading(time, theme.Language);
            float cellWidth = size.Width / 13f, cellHeight = size.Height / 12f;
            using var activeFont = CreateFont(theme.ActiveFont, theme.ActiveFontSize, theme.ActiveBold, theme.ActiveItalic, size);
            using var inactiveFont = CreateFont(theme.InactiveFont, theme.InactiveFontSize, theme.InactiveBold, theme.InactiveItalic, size);
            using var activeBrush = new SolidBrush(Color.FromArgb((int)(255 * Math.Clamp(intensity, .65f, 1)), ColorTranslator.FromHtml(theme.ActiveColor)));
            using var inactiveBrush = new SolidBrush(ColorTranslator.FromHtml(theme.InactiveColor));
            using var glowBrush = new SolidBrush(Color.FromArgb(40, ColorTranslator.FromHtml(theme.GlowColor)));
            using var activeOutlineBrush = activeOutline.HasValue ? new SolidBrush(activeOutline.Value) : null;
            using var inactiveOutlineBrush = inactiveOutline.HasValue ? new SolidBrush(inactiveOutline.Value) : null;
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            float outlineRadius = Math.Max(1, size.Width / 240f);
            var offsets = new[] { new PointF(-outlineRadius, 0), new PointF(outlineRadius, 0), new PointF(0, -outlineRadius), new PointF(0, outlineRadius) };
            for (int row = 0; row < reading.Rows.Length; row++)
            {
                float left = (size.Width - reading.Rows[row].Length * cellWidth) / 2;
                for (int col = 0; col < reading.Rows[row].Length; col++)
                {
                    var bounds = new RectangleF(left + col * cellWidth, (row + 1) * cellHeight, cellWidth, cellHeight);
                    string letter = reading.Rows[row][col].ToString();
                    bool active = reading.Active[row][col];
                    var font = active ? activeFont : inactiveFont;
                    if (active && theme.Glow) DrawAround(letter, font, glowBrush, bounds);
                    var outline = active ? activeOutlineBrush : inactiveOutlineBrush;
                    if (outline != null) DrawAround(letter, font, outline, bounds);
                    graphics.DrawString(letter, font, active ? activeBrush : inactiveBrush, bounds, format);
                }
            }
            return image;

            void DrawAround(string letter, Font font, Brush brush, RectangleF bounds)
            {
                foreach (var offset in offsets)
                {
                    var shifted = bounds;
                    shifted.Offset(offset);
                    graphics.DrawString(letter, font, brush, shifted, format);
                }
            }
        }

        private static Font CreateFont(string family, float points, bool bold, bool italic, Size size)
        {
            float pixels = Math.Clamp(points, 8, 36) * Math.Min(size.Width, size.Height) / 480f;
            FontStyle style = (bold ? FontStyle.Bold : FontStyle.Regular) | (italic ? FontStyle.Italic : FontStyle.Regular);
            try { return new Font(family, pixels, style, GraphicsUnit.Pixel); }
            catch (ArgumentException) { return new Font(FontFamily.GenericSansSerif, pixels, style, GraphicsUnit.Pixel); }
        }
    }
}
