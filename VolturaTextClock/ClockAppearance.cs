using Newtonsoft.Json;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using VolturaTextClock.Library;
using static VolturaTextClock.Program;

namespace VolturaTextClock
{
    internal static class ClockAppearance
    {
        private static readonly TextClockTheme Defaults = new();
        private static readonly Color LightCanvas = Color.FromArgb(255, 253, 248);
        private static readonly Color DarkCanvas = Color.FromArgb(20, 24, 29);

        internal static TextClockTheme LoadTheme()
        {
            try
            {
                var theme = JsonConvert.DeserializeObject<TextClockTheme>(AppConfig.GetValue("clockTheme", "{}")) ?? new TextClockTheme();
                var defaults = Defaults;
                if (!Enum.IsDefined(theme.Language)) theme.Language = TextClockTheme.LANGUAGE.System;
                if (!float.IsFinite(theme.ActiveFontSize)) theme.ActiveFontSize = defaults.ActiveFontSize;
                if (!float.IsFinite(theme.InactiveFontSize)) theme.InactiveFontSize = defaults.InactiveFontSize;
                theme.ActiveFontSize = Math.Clamp(theme.ActiveFontSize, 8, 36);
                theme.InactiveFontSize = Math.Clamp(theme.InactiveFontSize, 8, 36);
                theme.ActiveFont ??= defaults.ActiveFont;
                theme.InactiveFont ??= defaults.InactiveFont;
                theme.ActiveColor = ValidColor(theme.ActiveColor, defaults.ActiveColor);
                theme.InactiveColor = ValidColor(theme.InactiveColor, defaults.InactiveColor);
                theme.GlowColor = ValidColor(theme.GlowColor, defaults.GlowColor);
                if (theme.BackgroundTemplate is not ("Original" or "Brushed" or "Rust" or "None" or "Custom")) theme.BackgroundTemplate = "Original";
                return theme;
            }
            catch (JsonException ex) { Log.Error = ex; return new TextClockTheme(); }
        }

        private static string ValidColor(string color, string fallback)
        {
            if (string.IsNullOrWhiteSpace(color)) return fallback;
            try { return ColorTranslator.FromHtml(color).IsEmpty ? fallback : color; }
            catch (ArgumentException) { return fallback; }
        }

        internal static ClockCanvas ResolveCanvas(TextClockTheme theme, AppPalette palette)
        {
            if (theme.BackgroundTemplate is not ("Original" or "None")) return default;

            const double minimumContrast = 3;
            bool customActive = theme.CustomActiveColor || theme.ActiveColor != Defaults.ActiveColor;
            bool customInactive = theme.CustomInactiveColor || theme.InactiveColor != Defaults.InactiveColor;
            var active = ColorTranslator.FromHtml(theme.ActiveColor);
            double alpha = (int)(255 * TextClock.GetMinimumIntensity(theme)) / 255d;
            double inactive = Luminance(ColorTranslator.FromHtml(theme.InactiveColor));
            double light = Luminance(LightCanvas);
            double dark = Luminance(DarkCanvas);
            double activeOnLight = ActiveContrast(LightCanvas, light);
            double activeOnDark = ActiveContrast(DarkCanvas, dark);
            bool lightReadable = Readable(activeOnLight, light);
            bool darkReadable = Readable(activeOnDark, dark);
            bool lightCanvas = lightReadable == darkReadable ? !palette.Dark : lightReadable;
            double canvas = lightCanvas ? light : dark;
            Color outline = lightCanvas ? DarkCanvas : LightCanvas;
            return new ClockCanvas(lightCanvas,
                customActive && (lightCanvas ? activeOnLight : activeOnDark) < minimumContrast ? outline : null,
                customInactive && Contrast(inactive, canvas) < minimumContrast ? outline : null);

            double ActiveContrast(Color background, double canvas) =>
                Contrast(Luminance(Color.FromArgb(Composite(active.R, background.R), Composite(active.G, background.G),
                    Composite(active.B, background.B))), canvas);

            int Composite(byte foreground, byte background) => (int)Math.Round(alpha * foreground + (1 - alpha) * background);

            bool Readable(double activeContrast, double canvas) =>
                (!customActive || activeContrast >= minimumContrast) &&
                (!customInactive || Contrast(inactive, canvas) >= minimumContrast);

            static double Contrast(double a, double b) => (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);

            static double Luminance(Color color)
            {
                static double Linear(byte channel)
                {
                    double value = channel / 255d;
                    return value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
                }
                return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
            }
        }

        internal static Color CanvasColor(bool light) => light ? LightCanvas : DarkCanvas;

        internal static TextClockTheme ForDisplay(TextClockTheme theme, bool lightCanvas)
        {
            if (!lightCanvas) return theme;
            var display = theme.Copy();
            if (!display.CustomActiveColor && display.ActiveColor == Defaults.ActiveColor)
                display.ActiveColor = "#292521";
            if (!display.CustomInactiveColor && display.InactiveColor == Defaults.InactiveColor)
                display.InactiveColor = "#888075";
            if (!display.CustomGlowColor && display.GlowColor == Defaults.GlowColor)
                display.GlowColor = "#7C5624";
            return display;
        }

        internal static Image LoadBackground(TextClockTheme theme, bool lightOriginal = false)
        {
            if (theme.BackgroundTemplate == "None") return null;
            if (theme.BackgroundTemplate == "Custom")
            {
                try { using var file = Image.FromFile(theme.BackgroundImagePath); return new Bitmap(file); }
                catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException || ex is OutOfMemoryException) { Log.Error = ex; }
            }
            if (theme.BackgroundTemplate == "Brushed" || theme.BackgroundTemplate == "Rust")
            {
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("VolturaTextClock." + theme.BackgroundTemplate + ".jpg");
                if (stream != null) { using var image = Image.FromStream(stream); return new Bitmap(image); }
            }
            var original = Properties.Resources.background;
            if (!lightOriginal || theme.BackgroundTemplate != "Original") return new Bitmap(original);

            var light = new Bitmap(original.Width, original.Height);
            using var graphics = Graphics.FromImage(light);
            using var attributes = new ImageAttributes();
            attributes.SetColorMatrix(new ColorMatrix(new[]
            {
                new[] { -.48f, 0, 0, 0, 0 },
                new[] { 0, -.48f, 0, 0, 0 },
                new[] { 0, 0, -.48f, 0, 0 },
                new[] { 0, 0, 0, 1f, 0 },
                new[] { 1f, .98f, .95f, 0, 1f }
            }));
            graphics.DrawImage(original, new Rectangle(0, 0, light.Width, light.Height), 0, 0,
                original.Width, original.Height, GraphicsUnit.Pixel, attributes);
            return light;
        }
    }

    internal readonly record struct ClockCanvas(bool Light, Color? ActiveOutline, Color? InactiveOutline)
    {
        internal Color Fill => ClockAppearance.CanvasColor(Light);
    }
}
