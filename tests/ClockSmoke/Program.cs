using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using VolturaTextClock;
using VolturaTextClock.Library;

internal static class Smoke
{
    private static readonly BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static readonly string Output = Path.Combine(AppContext.BaseDirectory, "smoke-output");

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--export-media")
        {
            Directory.CreateDirectory(args[1]);
            foreach (var scene in new[] { ("clock-english.png", TextClockTheme.LANGUAGE.English, "#FFFFF9"), ("clock-swedish.png", TextClockTheme.LANGUAGE.Swedish, "#FFFFF9"), ("clock-warm.png", TextClockTheme.LANGUAGE.English, "#FFE1A6") })
            {
                using var image = TextClock.Render(new TextClockTheme { Language = scene.Item2, ActiveColor = scene.Item3, InactiveColor = "#616A77", ActiveFont = "Consolas", InactiveFont = "Consolas", ActiveFontSize = 27, InactiveFontSize = 27 }, new Size(720, 720), new DateTime(2026, 11, 3, 10, 25, 0));
                image.Save(Path.Combine(args[1], scene.Item1));
            }
            var appearance = typeof(VolturaTextClockForm).Assembly.GetType("VolturaTextClock.ClockAppearance")!;
            var source = new TextClockTheme { Language = TextClockTheme.LANGUAGE.English };
            var display = (TextClockTheme)appearance.GetMethod("ForDisplay", Hidden)!.Invoke(null, new object[] { source, true })!;
            using var background = (Image)appearance.GetMethod("LoadBackground", Hidden)!.Invoke(null, new object[] { source, true })!;
            using var light = TextClock.Render(display, new Size(720, 720), new DateTime(2026, 11, 3, 10, 25, 0), background);
            light.Save(Path.Combine(args[1], "clock-light.png"));
            return;
        }
        Directory.CreateDirectory(Output);
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        foreach (var language in new[] { TextClockTheme.LANGUAGE.Swedish, TextClockTheme.LANGUAGE.English })
        {
            for (int minute = 0; minute < 24 * 60; minute++)
            {
                var reading = ClockCalculator.GetReading(new DateTime(2026, 1, 1).AddMinutes(minute), language);
                Check(reading.Active.Sum(row => row.Count(value => value)) > 5, "clock has highlighted words");
            }
            Console.WriteLine($"PASS {language}: all 1,440 minutes have valid word mappings");
        }
        Expect(10, 25, TextClockTheme.LANGUAGE.Swedish, "KLOCKAN ÄR FEM I HALV ELVA");
        Expect(10, 35, TextClockTheme.LANGUAGE.Swedish, "KLOCKAN ÄR FEM ÖVER HALV ELVA");
        Expect(10, 25, TextClockTheme.LANGUAGE.English, "IT IS TWENTY FIVE PAST TEN");
        Expect(10, 45, TextClockTheme.LANGUAGE.English, "IT IS QUARTER TO ELEVEN");
        Expect(23, 58, TextClockTheme.LANGUAGE.Swedish, "KLOCKAN ÄR TOLV");
        Expect(23, 58, TextClockTheme.LANGUAGE.English, "IT IS TWELVE OCLOCK");
        Expect(12, 0, TextClockTheme.LANGUAGE.Swedish, "KLOCKAN ÄR TOLV");
        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("sv-SE");
        Check(ClockCalculator.ResolveLanguage(TextClockTheme.LANGUAGE.System) == TextClockTheme.LANGUAGE.Swedish, "Swedish system language");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
        Check(ClockCalculator.ResolveLanguage(TextClockTheme.LANGUAGE.System) == TextClockTheme.LANGUAGE.English, "English fallback language");
        CultureInfo.CurrentUICulture = savedCulture;

        foreach (int size in new[] { 480, 600, 720, 960 })
        {
            using var image = TextClock.Render(new TextClockTheme { Language = TextClockTheme.LANGUAGE.English }, new Size(size, size), new DateTime(2026, 1, 1, 10, 25, 0));
            Check(image.Size == new Size(size, size), "render dimensions match requested DPI size");
            image.Save(Path.Combine(Output, $"english-{size}.png"));
        }
        using (var image = TextClock.Render(new TextClockTheme { Language = TextClockTheme.LANGUAGE.Swedish }, new Size(480, 480), new DateTime(2026, 1, 1, 10, 25, 0)))
            image.Save(Path.Combine(Output, "swedish-480.png"));
        Console.WriteLine("PASS known time phrases, system language and four render sizes");

        var assembly = typeof(VolturaTextClockForm).Assembly;
        var program = assembly.GetType("VolturaTextClock.Program")!;
        string settingsFile = Path.Combine(Output, "settings.json");
        Configure(false);
        Console.WriteLine("Checking clock window, menu and DPI changes");
        using (var form = new VolturaTextClockForm())
        {
            form.Show(); Application.DoEvents();
            Check(form.ShowInTaskbar && form.MinimizeBox, "taskbar minimizing is enabled");
            var picture = (PictureBox)typeof(VolturaTextClockForm).GetField("clockPicBox", Hidden)!.GetValue(form)!;
            Check(picture.Image != null && picture.Image.Size == picture.ClientSize, "visible clock renders at control size");
            var buttonPanel = picture.Controls.OfType<Panel>().Single();
            var pointer = typeof(VolturaTextClockForm).GetMethod("SetPointerPresence", Hidden)!;
            pointer.Invoke(form, new object[] { false });
            Check(!buttonPanel.Visible, "menu is hidden away from the clock");
            pointer.Invoke(form, new object[] { true });
            Check(buttonPanel.Visible && buttonPanel.Controls.Cast<Control>().Count(button => button.Visible) == 1, "hover reveals the menu button");
            typeof(VolturaTextClockForm).GetMethod("ToggleButtons", Hidden)!.Invoke(form, null);
            Check(buttonPanel.Controls.Cast<Control>().All(button => button.Visible), "expanding the menu shows the clock controls");

            foreach (Control button in buttonPanel.Controls)
            {
                using var buffer = new Bitmap(button.Width, button.Height);
                using var graphics = Graphics.FromImage(buffer);
                graphics.Clear(Color.Fuchsia);
                using var paint = new PaintEventArgs(graphics, button.ClientRectangle);
                button.GetType().GetMethod("OnPaint", Hidden)!.Invoke(button, new object[] { paint });
                for (int y = 0; y < buffer.Height; y++)
                    for (int x = 0; x < buffer.Width; x++)
                        Check(buffer.GetPixel(x, y).ToArgb() != Color.Fuchsia.ToArgb(),
                            "menu button paint clears pixels from the previous frame");
            }

            var previousPosition = form.Location;
            var workArea = Screen.FromControl(form).WorkingArea;
            form.Location = new Point(workArea.Right - form.Width, workArea.Bottom - form.Height);
            form.TopMost = true;
            bool confirmShown = false;
            using (var modalCheck = new System.Windows.Forms.Timer { Interval = 20 })
            {
                var deadline = System.Diagnostics.Stopwatch.StartNew();
                modalCheck.Tick += (_, _) =>
                {
                    var dialog = form.OwnedForms.SingleOrDefault(window => window.Visible && window.Modal);
                    if (dialog == null)
                    {
                        Check(deadline.ElapsedMilliseconds < 3000, "the close confirmation appears as an owned dialog");
                        return;
                    }
                    modalCheck.Stop();
                    try
                    {
                        Check(dialog.TopMost, "close confirmation shares the pinned clock's stacking level");
                        Check(workArea.Contains(dialog.Bounds), "close confirmation fits the owner monitor");
                        confirmShown = true;
                    }
                    finally { dialog.CancelButton!.PerformClick(); }
                };
                modalCheck.Start();
                ((Button)buttonPanel.Controls[3]).PerformClick();
            }
            Check(confirmShown && form.Visible && form.TopMost, "declining close keeps the clock visible and pinned");
            form.TopMost = false;
            form.Location = previousPosition;
            pointer.Invoke(form, new object[] { false });
            Check(!buttonPanel.Visible, "leaving the clock hides the expanded menu");
            pointer.Invoke(form, new object[] { true });
            Check(buttonPanel.Controls.Cast<Control>().Count(button => button.Visible) == 1, "returning to the clock shows a collapsed menu");
            foreach (int size in new[] { 600, 720, 480 })
            {
                form.ClientSize = new Size(size, size); Application.DoEvents();
                Check(picture.ClientSize == form.ClientSize && picture.Image!.Size == picture.ClientSize, "resized clock fills form without clipping");
            }
            int originalDpi = form.DeviceDpi;
            foreach (int dpi in new[] { 96, 144, 192, originalDpi })
            {
                var suggested = new NativeRect { Left = form.Left, Top = form.Top, Right = form.Left + 480 * dpi / 96, Bottom = form.Top + 480 * dpi / 96 };
                nint memory = Marshal.AllocHGlobal(Marshal.SizeOf<NativeRect>());
                try
                {
                    Marshal.StructureToPtr(suggested, memory, false);
                    SendMessage(form.Handle, 0x02E0, (nint)((dpi << 16) | dpi), memory);
                    Application.DoEvents();
                    Check(picture.ClientSize == form.ClientSize && picture.Image!.Size == picture.ClientSize, "DPI change redraws at the actual control size");
                }
                finally { Marshal.FreeHGlobal(memory); }
            }
            form.WindowState = FormWindowState.Minimized; Application.DoEvents();
            form.WindowState = FormWindowState.Normal; Application.DoEvents();
            Check(picture.Image != null, "restored clock has an image");
            foreach (string state in new[] { "collapsed", "expanded" })
            {
                if (state == "expanded") typeof(VolturaTextClockForm).GetMethod("ToggleButtons", Hidden)!.Invoke(form, null);
                Application.DoEvents();
                using var snapshot = new Bitmap(form.Width, form.Height);
                form.DrawToBitmap(snapshot, new Rectangle(Point.Empty, snapshot.Size));
                snapshot.Save(Path.Combine(Output, $"buttons-{state}.png"));
            }
            form.Close();
        }
        Configure(true);
        using (var form = new VolturaTextClockForm())
        {
            form.Show(); Application.DoEvents();
            Check(form.WindowState == FormWindowState.Minimized, "start-minimized setting takes effect");
            form.Close();
        }
        Configure(false);
        foreach (var (themeName, sizeName, side) in new[] { ("Light", "Small", 320), ("Dark", "Large", 640), ("System", "Default", 480) })
        {
            Configure(false, themeName, sizeName);
            using var form = new VolturaTextClockForm();
            form.Show(); Application.DoEvents();
            var area = Screen.FromControl(form).WorkingArea;
            int expected = (int)Math.Round(side * form.DeviceDpi / 96f);
            if (area.Width > 0 && area.Height > 0)
                expected = Math.Max(1, Math.Min(expected, Math.Min(area.Width, area.Height) - (int)Math.Round(16 * form.DeviceDpi / 96f)));
            Check(form.ClientSize == new Size(expected, expected), $"{sizeName} preset stays square and fits its monitor");
            var picture = (PictureBox)typeof(VolturaTextClockForm).GetField("clockPicBox", Hidden)!.GetValue(form)!;
            if (themeName != "System" && !SystemInformation.HighContrast)
                Check((((Bitmap)picture.Image!).GetPixel(0, 0).GetBrightness() > .5f) == (themeName == "Light"), $"{themeName} renders the themed clock face");
            form.Close();
        }
        Configure(false, "Light", "Small", "{\"ActiveColor\":\"#FFFFFF\",\"BackgroundTemplate\":\"None\"}");
        using (var form = new VolturaTextClockForm())
        {
            form.Show(); Application.DoEvents();
            var picture = (PictureBox)typeof(VolturaTextClockForm).GetField("clockPicBox", Hidden)!.GetValue(form)!;
            Check(((Bitmap)picture.Image!).GetPixel(0, 0).GetBrightness() < .5f,
                "legacy white letters keep a dark plain canvas in Light mode");
            form.Close();
        }
        Configure(false, "Dark", "Small", "{\"ActiveColor\":\"#292521\",\"InactiveColor\":\"#FFFFFF\",\"BackgroundTemplate\":\"None\"}");
        using (var form = new VolturaTextClockForm())
        {
            form.Show(); Application.DoEvents();
            if (!SystemInformation.HighContrast)
            {
                var canvas = typeof(VolturaTextClockForm).GetField("canvas", Hidden)!.GetValue(form)!;
                var canvasType = canvas.GetType();
                Check(canvasType.GetProperty("Light")!.GetValue(canvas) is false, "conflicting custom colors retain the chosen dark canvas");
                Check(canvasType.GetProperty("ActiveOutline")!.GetValue(canvas) is Color &&
                    canvasType.GetProperty("InactiveOutline")!.GetValue(canvas) is null,
                    "the low-contrast active letters gain an outline without changing readable inactive letters");
            }
            form.Close();
        }
        Configure(false, "Light", "Small", "{\"ActiveColor\":\"#909090\",\"InactiveColor\":\"#202020\",\"BackgroundTemplate\":\"None\",\"Glow\":false,\"Flicker\":true}");
        using (var form = new VolturaTextClockForm())
        {
            form.Show(); Application.DoEvents();
            if (!SystemInformation.HighContrast)
            {
                var canvas = typeof(VolturaTextClockForm).GetField("canvas", Hidden)!.GetValue(form)!;
                Check(canvas.GetType().GetProperty("ActiveOutline")!.GetValue(canvas) is Color,
                    "the active color stays outlined throughout flicker");
            }
            form.Close();
        }
        Configure(false);
        Console.WriteLine("Checking Appearance preview, Save and reset");
        using (var settings = new SettingsForm())
        {
            settings.Show(); Application.DoEvents();
            var settingsTabs = settings.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<TabControl>().Single();
            settingsTabs.SelectedIndex = 1;
            Application.DoEvents();
            Console.WriteLine($"SETTINGS DPI={settings.DeviceDpi} Font={settings.Font.SizeInPoints} Height={settings.Font.Height} Size={settings.Size}");
            var language = (ComboBox)typeof(SettingsForm).GetField("language", Hidden)!.GetValue(settings)!;
            language.SelectedItem = "English";
            var appearance = (TextClockTheme)typeof(SettingsForm).GetField("theme", Hidden)!.GetValue(settings)!;
            appearance.ActiveColor = "#AADDFF";
            appearance.ActiveItalic = true;
            appearance.Flicker = true;
            var backgrounds = (ComboBox)typeof(SettingsForm).GetField("background", Hidden)!.GetValue(settings)!;
            foreach (string template in new[] { "Original", "Brushed", "Rust", "None" })
            {
                backgrounds.SelectedItem = template;
                var preview = (PictureBox)typeof(SettingsForm).GetField("preview", Hidden)!.GetValue(settings)!;
                Check(preview.Image != null, "background template renders");
            }
            appearance.BackgroundImagePath = Path.Combine(Output, "swedish-480.png");
            backgrounds.SelectedItem = "Custom";
            using (var unlocked = File.Open(appearance.BackgroundImagePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Check(unlocked.Length > 0, "custom background is not left locked");
            backgrounds.SelectedItem = "Original";
            var flickerOption = (CheckBox)typeof(SettingsForm).GetField("flicker", Hidden)!.GetValue(settings)!;
            var animation = (System.Windows.Forms.Timer)typeof(SettingsForm).GetField("previewTimer", Hidden)!.GetValue(settings)!;
            var animatedPreview = (PictureBox)typeof(SettingsForm).GetField("preview", Hidden)!.GetValue(settings)!;
            var themeSelection = (ComboBox)typeof(SettingsForm).GetField("themeChoice", Hidden)!.GetValue(settings)!;
            var sizeSelection = (ComboBox)typeof(SettingsForm).GetField("sizeChoice", Hidden)!.GetValue(settings)!;
            sizeSelection.SelectedItem = "Small";
            int smallPreview = animatedPreview.Image!.Width;
            sizeSelection.SelectedItem = "Large";
            Check(animatedPreview.Image!.Width > smallPreview, "clock size changes the live preview");
            themeSelection.SelectedItem = "Dark";
            if (!SystemInformation.HighContrast) Check(settings.BackColor.GetBrightness() < .5f, "Dark applies immediately to settings");
            flickerOption.Checked = true;
            Check(animation.Enabled, "flicker checkbox starts preview animation");
            using (var firstFrame = new Bitmap(animatedPreview.Image!))
            {
                var elapsed = System.Diagnostics.Stopwatch.StartNew();
                bool changed = false;
                while (!changed && elapsed.ElapsedMilliseconds < 2000)
                {
                    Application.DoEvents();
                    var frame = (Bitmap)animatedPreview.Image!;
                    for (int y = 0; y < frame.Height && !changed; y += 3)
                        for (int x = 0; x < frame.Width && !changed; x += 3)
                            changed = frame.GetPixel(x, y) != firstFrame.GetPixel(x, y);
                    System.Threading.Thread.Sleep(20);
                }
                Check(changed, "enabled flicker visibly changes preview pixels over time");
            }
            flickerOption.Checked = false;
            Check(!animation.Enabled, "unchecking flicker stops preview animation");
            flickerOption.Checked = true;
            settings.Hide();
            Check(!animation.Enabled, "hidden settings stop preview animation");
            settings.Show();
            Check(animation.Enabled, "visible settings resume selected animation");
            using var screenshot = new Bitmap(settings.Width, settings.Height);
            settings.DrawToBitmap(screenshot, new Rectangle(Point.Empty, screenshot.Size));
            screenshot.Save(Path.Combine(Output, "settings.png"));
            // Only the test settings file is injected; startup remains disabled and the test has its own product name.
            typeof(SettingsForm).GetMethod("SaveSettings", Hidden)!.Invoke(settings, null);
        }
        using (var reopened = new SettingsForm())
        {
            var theme = (TextClockTheme)typeof(SettingsForm).GetField("theme", Hidden)!.GetValue(reopened)!;
            Check(theme.Language == TextClockTheme.LANGUAGE.English, "language persists after reopening settings");
            Check(theme.ActiveColor == "#AADDFF" && theme.ActiveItalic && theme.Flicker, "appearance options persist");
            string saved = File.ReadAllText(settingsFile);
            var themeSelection = (ComboBox)typeof(SettingsForm).GetField("themeChoice", Hidden)!.GetValue(reopened)!;
            var sizeSelection = (ComboBox)typeof(SettingsForm).GetField("sizeChoice", Hidden)!.GetValue(reopened)!;
            Check(Equals(themeSelection.SelectedItem, "Dark") && Equals(sizeSelection.SelectedItem, "Large"), "theme and size persist");
            typeof(SettingsForm).GetMethod("ResetAppearance", Hidden)!.Invoke(reopened, null);
            var reset = (TextClockTheme)typeof(SettingsForm).GetField("theme", Hidden)!.GetValue(reopened)!;
            Check(Equals(themeSelection.SelectedItem, "System") && Equals(sizeSelection.SelectedItem, "Default"), "reset restores default theme and size");
            Check(JsonConvert.SerializeObject(reset) == JsonConvert.SerializeObject(new TextClockTheme { Language = TextClockTheme.LANGUAGE.English }),
                "reset restores all clock appearance settings while preserving clock language");
            Check(File.ReadAllText(settingsFile) == saved, "reset remains unsaved until confirmed");
            typeof(SettingsForm).GetMethod("SaveSettings", Hidden)!.Invoke(reopened, null);
        }
        using (var resetSettings = new SettingsForm())
        {
            var reset = (TextClockTheme)typeof(SettingsForm).GetField("theme", Hidden)!.GetValue(resetSettings)!;
            Check(reset.Language == TextClockTheme.LANGUAGE.English && !reset.Flicker && !reset.ActiveItalic, "saved reset survives reopening");
        }
        var checker = assembly.GetType("VolturaTextClock.UpdateChecker")!;
        var compare = checker.GetMethod("TryGetNewerVersion", Hidden)!;
        Check(compare.Invoke(null, new object[] { "v1.0.9", new Version(1, 0, 8, 0) }) is Version, "newer release detected");
        Check(compare.Invoke(null, new object[] { "v1.0.8", new Version(1, 0, 8, 0) }) is null, "equivalent three-part release is not an update");
        Check(compare.Invoke(null, new object[] { "v1.0.7", new Version(1, 0, 8, 0) }) is null, "older release rejected");
        Check(compare.Invoke(null, new object[] { "not-a-version", new Version(1, 0, 8, 0) }) is null, "invalid release tag rejected");
        Console.WriteLine("PASS taskbar/restore, startup, settings persistence and update version handling");
        Console.WriteLine("Rendered previews: " + Output);

        void Configure(bool minimized, string appTheme = "System", string clockSize = "Default", string clockTheme = "{}")
        {
            File.WriteAllText(settingsFile, JsonConvert.SerializeObject(new { appSettings = new { autoStart = false, startMinimized = minimized, alwaysOnTop = false, automaticUpdateCheck = false, mainFormLocation = "40,40", clockTheme, appTheme, clockSize } }));
            program.GetField("ConfigurationFile", Hidden)!.SetValue(null, settingsFile);
            if (program.GetField("AppConfig", Hidden)!.GetValue(null) is IDisposable previous) previous.Dispose();
            program.GetField("AppConfig", Hidden)!.SetValue(null, new ConfigurationBuilder().AddJsonFile(settingsFile).Build());
        }
    }

    private static void Expect(int hour, int minute, TextClockTheme.LANGUAGE language, string text) =>
        Check(ClockCalculator.GetReading(new DateTime(2026, 1, 1, hour, minute, 0), language).Text == text, "expected time: " + text);
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);
}
