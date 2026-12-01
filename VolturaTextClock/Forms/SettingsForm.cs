using Newtonsoft.Json;
using VolturaTextClock.Updates;
using System.Collections.Generic;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using VolturaTextClock.Forms.Controls;
using VolturaTextClock.Library;
using static VolturaTextClock.Program;

namespace VolturaTextClock
{
    public partial class SettingsForm : Form
    {
        private readonly UpdateService updater = new(System.Reflection.Assembly.GetEntryAssembly() == typeof(SettingsForm).Assembly
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Voltura", "TextClock")
            : Path.Combine(Path.GetDirectoryName(ConfigurationFile), "update-test-cache"));
        private TextClockTheme theme, previewTheme;
        private AppTheme appTheme = AppearancePreferences.Theme;
        private ClockSize clockSize = AppearancePreferences.Size;
        private AppPalette palette;
        private ClockCanvas previewCanvas;
        private PictureBox preview;
        private CheckBox startWithWindows, startMinimized, alwaysOnTop, automaticUpdates, glow, flicker;
        private ComboBox language, background, themeChoice, sizeChoice;
        private Label backgroundPath;
        private Button activeFont, inactiveFont;
        private bool initializing = true;
        private readonly System.Windows.Forms.Timer previewTimer = new() { Interval = 125 };
        private Image previewBackground;

        public SettingsForm()
        {
            theme = ClockAppearance.LoadTheme();
            InitializeComponent();
            previewTimer.Tick += (_, _) => RenderPreview();
            VisibleChanged += (_, _) => UpdatePreviewAnimation();
            preview.VisibleChanged += (_, _) => UpdatePreviewAnimation();
            tabs.SelectedIndexChanged += (_, _) => UpdatePreviewAnimation();
            preview.SizeChanged += (_, _) => RenderPreview();
            updater.Changed += UpdateUi;
            Shown += async (_, _) => { try { await updater.RestorePendingAsync(); } catch (OperationCanceledException) { } };
            FormClosed += async (_, _) => { updater.Changed -= UpdateUi; await updater.DisposeAsync(); };
            initializing = false;
            ApplyPalette(AppPalette.Resolve(appTheme));
            UpdateUi();
            RefreshPreview(reloadBackground: true);
        }

        private void RefreshPreview(bool reloadBackground = false)
        {
            if (initializing) return;
            var canvas = ClockAppearance.ResolveCanvas(theme, palette);
            if (reloadBackground || canvas.Light != previewCanvas.Light)
            {
                var replacement = ClockAppearance.LoadBackground(theme, canvas.Light);
                previewBackground?.Dispose();
                previewBackground = replacement;
            }
            previewCanvas = canvas;
            previewTheme = ClockAppearance.ForDisplay(theme, previewCanvas.Light);
            RenderPreview();
            UpdatePreviewAnimation();
            activeFont.Text = $"{theme.ActiveFont}, {theme.ActiveFontSize:0} px" + (theme.ActiveBold ? ", " + UiText.Get("Bold") : "") + (theme.ActiveItalic ? ", " + UiText.Get("Italic") : "");
            inactiveFont.Text = $"{theme.InactiveFont}, {theme.InactiveFontSize:0} px" + (theme.InactiveBold ? ", " + UiText.Get("Bold") : "") + (theme.InactiveItalic ? ", " + UiText.Get("Italic") : "");
        }

        private void UpdatePreviewAnimation() =>
            previewTimer.Enabled = !Disposing && !IsDisposed && Visible && preview.Visible && tabs.SelectedIndex == 1 && theme.Flicker;

        private void RenderPreview()
        {
            if (IsDisposed || previewTheme == null || preview.Width <= 0 || preview.Height <= 0) return;
            var now = DateTime.Now;
            int side = Math.Max(1, Math.Min(preview.ClientSize.Width, preview.ClientSize.Height) * AppearancePreferences.ClockSide(clockSize) / 640);
            var image = TextClock.Render(previewTheme, new Size(side, side), now, previewBackground,
                TextClock.GetIntensity(previewTheme, now), previewCanvas.Fill, previewCanvas.ActiveOutline, previewCanvas.InactiveOutline);
            var previous = preview.Image;
            preview.Image = image;
            previous?.Dispose();
        }

        private void ResetAppearance()
        {
            initializing = true;
            theme = new TextClockTheme { Language = theme.Language };
            appTheme = AppTheme.System;
            clockSize = ClockSize.Default;
            themeChoice.SelectedItem = appTheme.ToString();
            sizeChoice.SelectedItem = clockSize.ToString();
            background.SelectedItem = theme.BackgroundTemplate;
            backgroundPath.Text = PathName(theme.BackgroundImagePath);
            glow.Checked = theme.Glow;
            flicker.Checked = theme.Flicker;
            initializing = false;
            ApplyPalette(AppPalette.Resolve(appTheme));
            RefreshPreview(reloadBackground: true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                previewTimer.Dispose();
                previewBackground?.Dispose();
                preview?.Image?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void ChooseFont(bool active)
        {
            var choice = AppearancePickers.ChooseFont(this, appTheme, UiText.Get(active ? "ActiveFont" : "InactiveFont"),
                active ? theme.ActiveFont : theme.InactiveFont, active ? theme.ActiveFontSize : theme.InactiveFontSize,
                active ? theme.ActiveBold : theme.InactiveBold, active ? theme.ActiveItalic : theme.InactiveItalic);
            if (choice is not { } font) return;
            if (active) (theme.ActiveFont, theme.ActiveFontSize, theme.ActiveBold, theme.ActiveItalic) = font;
            else (theme.InactiveFont, theme.InactiveFontSize, theme.InactiveBold, theme.InactiveItalic) = font;
            RefreshPreview();
        }

        private void ChooseColor(string kind)
        {
            string current = kind == "Active" ? previewTheme.ActiveColor : kind == "Inactive" ? previewTheme.InactiveColor : previewTheme.GlowColor;
            var initial = ColorTranslator.FromHtml(current);
            string color = AppearancePickers.ChooseColor(this, appTheme, UiText.Get(kind), initial);
            if (color == null || ColorTranslator.FromHtml(color).ToArgb() == initial.ToArgb()) return;
            if (kind == "Active") { theme.ActiveColor = color; theme.CustomActiveColor = true; }
            else if (kind == "Inactive") { theme.InactiveColor = color; theme.CustomInactiveColor = true; }
            else { theme.GlowColor = color; theme.CustomGlowColor = true; }
            RefreshPreview();
        }

        private void BrowseBackground()
        {
            using var dialog = new OpenFileDialog { Title = UiText.Get("ChooseImage"), Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp", CheckFileExists = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                using var image = Image.FromFile(dialog.FileName);
                theme.BackgroundImagePath = dialog.FileName;
                backgroundPath.Text = Path.GetFileName(dialog.FileName);
                if (theme.BackgroundTemplate == "Custom") RefreshPreview(reloadBackground: true);
                else background.SelectedItem = "Custom";
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is OutOfMemoryException || ex is UnauthorizedAccessException)
            { AppearanceDialog.ShowMessage(this, appTheme, UiText.Get("BadImage"), UiText.Get("Background")); }
        }

        private void SaveSettings()
        {
            try
            {
                StartWithWindows.Active = startWithWindows.Checked;
                SettingsStore.Save(ConfigurationFile, new Dictionary<string, object>
                {
                    ["autoStart"] = startWithWindows.Checked, ["startMinimized"] = startMinimized.Checked,
                    ["alwaysOnTop"] = alwaysOnTop.Checked, ["automaticUpdateCheck"] = automaticUpdates.Checked,
                    ["interfaceLanguage"] = (string)interfaceLanguage.SelectedItem,
                    ["appTheme"] = appTheme.ToString(), ["clockSize"] = clockSize.ToString(),
                    ["clockTheme"] = JsonConvert.SerializeObject(theme)
                });
                UiText.Language = (string)interfaceLanguage.SelectedItem;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                Log.Error = error;
                AppearanceDialog.ShowMessage(this, appTheme, UiText.Get("SaveFailed"), UiText.Get("Settings"));
            }
        }

        private async void CheckForUpdates(object sender, EventArgs e)
        {
            if (!updater.Eligible) { AppLinks.Open(UpdateChecker.ReleasesUrl); return; }
            await updater.CheckAsync();
        }

        private void UpdateUi()
        {
            if (IsDisposed || Disposing) return;
            if (InvokeRequired) { if (IsHandleCreated) BeginInvoke(new Action(UpdateUi)); return; }
            var state = updater.State;
            updateStatus.Text = UiText.Get(state.Status.ToString());
            checkUpdate.Enabled = !state.Busy;
            downloadUpdate.Visible = state.Status == UpdateStatus.Available;
            installUpdate.Visible = state.Ready;
            cancelUpdate.Visible = state.Busy && state.Status != UpdateStatus.Installing;
        }
    }
}
