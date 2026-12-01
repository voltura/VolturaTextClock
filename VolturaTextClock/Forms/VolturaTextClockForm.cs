using System;
using System.Drawing;
using System.Windows.Forms;
using VolturaTextClock.Forms.Controls;
using VolturaTextClock.Library;
using static VolturaTextClock.Program;

namespace VolturaTextClock;

public partial class VolturaTextClockForm : Form
{
    private static readonly string[] Actions = { "Settings", "Pin", "Minimize", "Close", "Options" };
    private TextClockTheme theme, displayTheme;
    private AppTheme appTheme;
    private ClockSize clockSize;
    private AppPalette palette;
    private ClockCanvas canvas;
    private string clockMonitor;
    private Image clockBackground;
    private readonly ClockButtonPanel buttonPanel = new() { Visible = false };
    private readonly ClockActionButton[] actionButtons;
    private readonly ToolTip actionHints = new() { OwnerDraw = true, InitialDelay = 500 };
    private ClockActionButton MenuButton => actionButtons[^1];
    private bool buttonsExpanded, mouseInside, keyboardMenu, showingDialog, closing;

    public VolturaTextClockForm()
    {
        InitializeComponent();
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        clockPicBox.MoveOtherWithMouse(this);
        clockPicBox.Controls.Add(buttonPanel);
        actionButtons = Actions.Select(key => new ClockActionButton(key)).ToArray();
        buttonPanel.Controls.AddRange(actionButtons);
        actionButtons[0].Click += (_, _) => ShowSettingsForm();
        actionButtons[1].Click += (_, _) => TogglePin();
        actionButtons[2].Click += (_, _) => WindowState = FormWindowState.Minimized;
        actionButtons[3].Click += (_, _) => ConfirmClose();
        MenuButton.Click += (_, _) => ToggleButtons();
        actionHints.Popup += (_, e) => e.ToolTipSize += new Size(ScaleToDpi(12), ScaleToDpi(6));
        actionHints.Draw += (_, e) =>
        {
            using var background = new SolidBrush(palette.Field);
            using var border = new Pen(palette.Border);
            e.Graphics.FillRectangle(background, e.Bounds);
            e.Graphics.DrawRectangle(border, new Rectangle(e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1));
            TextRenderer.DrawText(e.Graphics, e.ToolTipText, e.Font, e.Bounds, palette.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        };
        foreach (var control in new Control[] { clockPicBox, buttonPanel }.Concat(actionButtons))
        {
            control.MouseEnter += (_, _) => SetPointerPresence(true);
            control.MouseMove += (_, _) =>
            {
                if (!PointerIsInside()) return;
                if (keyboardMenu)
                {
                    keyboardMenu = false;
                    mouseInside = true;
                    LayoutButtons();
                    return;
                }
                SetPointerPresence(true);
            };
            control.MouseLeave += (_, _) => SetPointerPresence(PointerIsInside());
        }
        clockPicBox.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) SetPointerPresence(true); };
        clockPicBox.MouseCaptureChanged += (_, _) => RefitOnMonitorChange();
        clockPicBox.SizeChanged += (_, _) => LayoutButtons();
        LocationChanged += (_, _) => RefitOnMonitorChange();
        Resize += (_, _) =>
        {
            if (WindowState == FormWindowState.Minimized) DismissMenu();
            RenderClock();
        };
        VisibleChanged += (_, _) => RenderClock();
        DpiChanged += (_, _) => BeginInvoke(new Action(() =>
        {
            if (closing || IsDisposed || WindowState != FormWindowState.Normal) return;
            ApplyClockSize();
            LayoutButtons();
            RenderClock();
        }));
        FormClosed += (_, _) =>
        {
            clockTimer.Stop();
            clockBackground?.Dispose();
            clockPicBox.Image?.Dispose();
            actionHints.Dispose();
        };
        if (AppConfig.GetValue("startMinimized", false)) WindowState = FormWindowState.Minimized;
    }

    private int ScaleToDpi(int value) => (int)Math.Round(value * DeviceDpi / 96f);

    private void RefitOnMonitorChange()
    {
        if (closing || Disposing || clockMonitor == null || clockPicBox.Capture || WindowState != FormWindowState.Normal) return;
        var screen = Screen.FromControl(this);
        if (screen.DeviceName != clockMonitor) ApplyClockSize(screen);
    }

    private void ApplyClockSize(Screen screen = null)
    {
        screen ??= Screen.FromControl(this);
        clockMonitor = screen.DeviceName;
        var area = screen.WorkingArea;
        int side = ScaleToDpi(AppearancePreferences.ClockSide(clockSize));
        if (area.Width <= 0 || area.Height <= 0)
        {
            ClientSize = new Size(side, side);
            return;
        }
        side = Math.Max(1, Math.Min(side, Math.Min(area.Width, area.Height) - ScaleToDpi(16)));
        ClientSize = new Size(side, side);
        Location = new Point(Math.Clamp(Left, area.Left, area.Right - side), Math.Clamp(Top, area.Top, area.Bottom - side));
    }

    private void ApplySettings()
    {
        theme = ClockAppearance.LoadTheme();
        appTheme = AppearancePreferences.Theme;
        clockSize = AppearancePreferences.Size;
        TopMost = AppConfig.GetValue("alwaysOnTop", true);
        ApplyClockSize();
        ApplyPalette(AppPalette.Resolve(appTheme));
        UpdateActionHints();
        LayoutButtons();
    }

    private void ApplyPalette(AppPalette updated)
    {
        palette = updated;
        canvas = ClockAppearance.ResolveCanvas(theme, palette);
        displayTheme = ClockAppearance.ForDisplay(theme, canvas.Light);
        var replacement = ClockAppearance.LoadBackground(theme, canvas.Light);
        clockBackground?.Dispose();
        clockBackground = replacement;
        buttonPanel.Palette = palette;
        foreach (var button in actionButtons) button.Palette = palette;
        buttonPanel.Invalidate(true);
        RenderClock();
    }

    private void RenderClock()
    {
        if (closing || IsDisposed || displayTheme == null || !Visible || WindowState == FormWindowState.Minimized ||
            clockPicBox.Width <= 0 || clockPicBox.Height <= 0)
        {
            clockTimer.Stop();
            return;
        }
        var now = DateTime.Now;
        var image = TextClock.Render(displayTheme, clockPicBox.ClientSize, now, clockBackground,
            TextClock.GetIntensity(displayTheme, now), canvas.Fill, canvas.ActiveOutline, canvas.InactiveOutline);
        var previous = clockPicBox.Image;
        clockPicBox.Image = image;
        previous?.Dispose();
        clockTimer.Interval = theme.Flicker ? 125 : 60000 - now.Second * 1000 - now.Millisecond;
        clockTimer.Start();
    }

    private void VolturaTextClockForm_Load(object sender, EventArgs e)
    {
        string[] coordinates = AppConfig.GetValue("mainFormLocation", "40,40").Split(',');
        if (coordinates.Length == 2 && int.TryParse(coordinates[0], out int x) && int.TryParse(coordinates[1], out int y) &&
            Screen.AllScreens.Any(screen => screen.WorkingArea.Contains(x, y)))
            Location = new Point(x, y);
        ApplySettings();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!AppConfig.GetValue("automaticUpdateCheck", false)) return;
        try
        {
            var version = await UpdateChecker.GetNewerVersionAsync(typeof(VolturaTextClockForm).Assembly.GetName().Version);
            if (version != null && !IsDisposed && !showingDialog &&
                ShowConfirmation("UpdatePrompt", "Voltura TextClock") == DialogResult.Yes)
                ShowSettingsForm();
        }
        catch (Exception ex) { Log.Error = ex; }
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (!closing && palette != null && AppPalette.IsThemeChange(m.Msg))
        {
            var updated = AppPalette.Resolve(appTheme);
            if (updated != palette) ApplyPalette(updated);
        }
    }

    private void ShowSettingsForm()
    {
        DismissMenu();
        clockTimer.Stop();
        using var settings = new SettingsForm();
        showingDialog = true;
        bool pinned = TopMost;
        TopMost = false;
        try { settings.ShowDialog(this); }
        finally
        {
            showingDialog = false;
            TopMost = pinned;
            if (!IsDisposed && !Disposing)
            {
                if (settings.DialogResult == DialogResult.OK) ApplySettings();
                else RenderClock();
                SetPointerPresence(PointerIsInside());
            }
        }
    }

    private DialogResult ShowConfirmation(string question, string caption)
    {
        showingDialog = true;
        DismissMenu();
        try { return AppearanceDialog.ShowMessage(this, appTheme, UiText.Get(question), caption, confirm: true); }
        finally
        {
            showingDialog = false;
            SetPointerPresence(PointerIsInside());
        }
    }

    private bool PointerIsInside() => !closing && !Disposing && !IsDisposed && Visible && clockPicBox.IsHandleCreated &&
        clockPicBox.ClientRectangle.Contains(clockPicBox.PointToClient(Cursor.Position));

    private void SetPointerPresence(bool inside)
    {
        if (closing || Disposing || IsDisposed || showingDialog || WindowState != FormWindowState.Normal) return;
        if (inside)
        {
            if (mouseInside) return;
            mouseInside = true;
            LayoutButtons();
        }
        else if (mouseInside)
        {
            mouseInside = false;
            if (!keyboardMenu) DismissMenu();
        }
    }

    private void DismissMenu()
    {
        mouseInside = false;
        keyboardMenu = false;
        buttonsExpanded = false;
        LayoutButtons();
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        DismissMenu();
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData is Keys.Tab or (Keys.Shift | Keys.Tab))
        {
            keyboardMenu = true;
            LayoutButtons();
            var order = buttonsExpanded ? new[] { MenuButton }.Concat(actionButtons.Take(4)).ToArray() : new[] { MenuButton };
            int current = Array.FindIndex(order, button => button.Focused);
            int next = keyData == Keys.Tab ? (current + 1) % order.Length : (current <= 0 ? order.Length - 1 : current - 1);
            order[next].Focus();
            return true;
        }
        if (keyData == Keys.Escape && buttonPanel.Visible)
        {
            DismissMenu();
            SetPointerPresence(PointerIsInside());
            return true;
        }
        return base.ProcessDialogKey(keyData);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F10)
        {
            keyboardMenu = true;
            buttonsExpanded = true;
            LayoutButtons();
            actionButtons[0].Focus();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ToggleButtons()
    {
        buttonsExpanded = !buttonsExpanded;
        LayoutButtons();
    }

    private void LayoutButtons()
    {
        if (closing || Disposing || IsDisposed || actionButtons == null) return;
        bool visible = (mouseInside || keyboardMenu) && WindowState == FormWindowState.Normal && !showingDialog;
        if (!visible)
        {
            if (buttonPanel.Visible)
            {
                foreach (var button in actionButtons) actionHints.Hide(button);
                ActiveControl = null;
                buttonPanel.Hide();
            }
            return;
        }

        int inset = ScaleToDpi(9);
        int padding = ScaleToDpi(4);
        int gap = ScaleToDpi(3);
        int count = buttonsExpanded ? actionButtons.Length : 1;
        int size = Math.Min(ScaleToDpi(32), Math.Max(1, (clockPicBox.Width - 2 * (inset + padding) - (count - 1) * gap) / count));
        int width = 2 * padding + count * size + (count - 1) * gap;
        int height = size + 2 * padding;
        buttonPanel.SetBounds(clockPicBox.Width - width - inset, clockPicBox.Height - height - inset, width, height);
        int left = padding;
        foreach (var button in actionButtons)
        {
            button.KeyboardMenu = keyboardMenu;
            bool showButton = buttonsExpanded || button == MenuButton;
            if (showButton)
            {
                button.SetBounds(left, padding, size, size);
                left += size + gap;
            }
            button.Visible = showButton;
        }
        bool changed = MenuButton.Selected != buttonsExpanded;
        MenuButton.Selected = buttonsExpanded;
        if (changed) UpdateActionHints();
        buttonPanel.Show();
        buttonPanel.Invalidate(true);
    }

    private void UpdateActionHints()
    {
        actionButtons[1].Selected = TopMost;
        for (int index = 0; index < actionButtons.Length; index++)
        {
            string key = Actions[index];
            if (key == "Pin" && TopMost) key = "Unpin";
            if (key == "Options" && buttonsExpanded) key = "HideOptions";
            var button = actionButtons[index];
            button.AccessibleName = UiText.Get(key);
            actionHints.SetToolTip(button, button.AccessibleName);
        }
    }

    private void ClockTimer_Tick(object sender, EventArgs e) => RenderClock();

    private void TogglePin()
    {
        TopMost = !TopMost;
        AppConfig.AddOrUpdateAppSetting("alwaysOnTop", TopMost);
        UpdateActionHints();
        if (buttonsExpanded) ToggleButtons();
        if (keyboardMenu) MenuButton.Focus();
    }

    private void ConfirmClose()
    {
        if (ShowConfirmation("CloseQuestion", UiText.Get("Close")) == DialogResult.Yes) Close();
    }

    private void VolturaTextClockForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        var position = WindowState == FormWindowState.Normal ? Location : RestoreBounds.Location;
        AppConfig.AddOrUpdateAppSetting("mainFormLocation", $"{position.X},{position.Y}");
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        closing = !e.Cancel;
    }

    protected override CreateParams CreateParams
    {
        get { var parameters = base.CreateParams; parameters.ClassStyle |= 0x20000; return parameters; }
    }
}
