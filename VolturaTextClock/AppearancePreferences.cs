using Microsoft.Win32;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using VolturaTextClock.Forms.Controls;

namespace VolturaTextClock;

internal enum AppTheme { System, Light, Dark }
internal enum ClockSize { Default, Small, Large }

internal static class AppearancePreferences
{
    internal static AppTheme Theme => Read("appTheme", AppTheme.System);
    internal static ClockSize Size => Read("clockSize", ClockSize.Default);

    private static T Read<T>(string key, T fallback) where T : struct, Enum =>
        Enum.TryParse(Program.AppConfig.GetValue(key, fallback.ToString()), out T value) && Enum.IsDefined(value)
            ? value : fallback;

    internal static int ClockSide(ClockSize size) => size switch
    {
        ClockSize.Small => 320,
        ClockSize.Large => 640,
        _ => 480
    };
}

internal sealed record AppPalette(Color Surface, Color Field, Color Text, Color Muted, Color Border, Color Accent, Color Highlight, bool Dark)
{
    private static readonly AppPalette Light = new(Color.FromArgb(247, 245, 240), Color.FromArgb(255, 253, 248),
        Color.FromArgb(39, 38, 36), Color.FromArgb(93, 88, 82), Color.FromArgb(174, 166, 152),
        Color.FromArgb(112, 65, 16), Color.FromArgb(237, 228, 213), false);
    private static readonly AppPalette DarkMode = new(Color.FromArgb(30, 30, 29), Color.FromArgb(40, 39, 37),
        Color.FromArgb(247, 242, 232), Color.FromArgb(189, 181, 168), Color.FromArgb(115, 107, 95),
        Color.FromArgb(255, 218, 157), Color.FromArgb(66, 59, 49), true);

    internal static AppPalette Resolve(AppTheme theme)
    {
        if (SystemInformation.HighContrast)
            return new(SystemColors.Window, SystemColors.Window, SystemColors.WindowText, SystemColors.WindowText,
                SystemColors.WindowText, SystemColors.WindowText, SystemColors.Window, SystemColors.Window.GetBrightness() < .5f);
        bool dark = theme == AppTheme.Dark || (theme == AppTheme.System && WindowsUsesDarkMode());
        return dark ? DarkMode : Light;
    }

    private static bool WindowsUsesDarkMode()
    {
        try
        {
            return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1) is 0;
        }
        catch (Exception error) when (error is UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }

    internal static bool IsThemeChange(int message) => message is 0x0015 or 0x001A or 0x031A;

    internal void ApplyTitleBar(Form form)
    {
        const int useImmersiveDarkMode = 20;
        int dark = Dark ? 1 : 0;
        DwmSetWindowAttribute(form.Handle, useImmersiveDarkMode, in dark, sizeof(int));
    }

    internal void ApplyControls(Control control, Button primary)
    {
        Color? swatch = control.Tag is Color color ? color : null;
        control.BackColor = swatch ?? (control is Button or ComboBox or TextBox ? Field : Surface);
        control.ForeColor = Equals(control.Tag, "muted") ? Muted : Text;
        switch (control)
        {
            case SettingsTabs tabs: tabs.Palette = this; break;
            case SettingsComboBox box: box.Palette = this; break;
            case SettingsCheckBox check: check.Palette = this; break;
            case Button button:
                button.FlatAppearance.BorderColor = button == primary ? Accent : Border;
                button.FlatAppearance.MouseOverBackColor = swatch ?? Highlight;
                button.FlatAppearance.MouseDownBackColor = swatch ?? Highlight;
                break;
            case LinkLabel link:
                link.LinkColor = Accent;
                link.ActiveLinkColor = Text;
                link.VisitedLinkColor = Accent;
                break;
        }
        foreach (Control child in control.Controls) ApplyControls(child, primary);
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, in int value, int size);
}
