using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace VolturaTextClock.Forms.Controls;

internal sealed class AppearanceDialog : Form
{
    private readonly AppTheme appTheme;
    private readonly FlowLayoutPanel buttons;
    private readonly Button confirm;
    internal FlowLayoutPanel Content { get; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal AppPalette Palette { get; private set; }
    internal void SetCanConfirm(bool enabled) => confirm.Enabled = enabled;

    internal AppearanceDialog(Form owner, AppTheme appTheme, string title, string confirmKey, string cancelKey = "Cancel")
    {
        SuspendLayout();
        this.appTheme = appTheme;
        Text = title;
        Icon = owner?.Icon;
        Font = new Font("Segoe UI", 10);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        AutoSize = true;
        var layout = new TableLayoutPanel
        {
            AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(18),
            ColumnCount = 1, RowCount = 2
        };
        Content = new FlowLayoutPanel
        {
            AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty
        };
        buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 12, 0, 0)
        };
        confirm = AddButton(confirmKey, cancelKey == "No" ? DialogResult.Yes : DialogResult.OK);
        CancelButton = cancelKey == null ? confirm : AddButton(cancelKey, cancelKey == "No" ? DialogResult.No : DialogResult.Cancel);
        AcceptButton = confirm;
        layout.Controls.Add(Content, 0, 0);
        layout.Controls.Add(buttons, 0, 1);
        Controls.Add(layout);
    }

    internal DialogResult ShowOn(Form owner)
    {
        TopMost = owner?.TopMost == true;
        ResumeLayout(true);
        return ShowDialog(owner);
    }

    protected override void OnShown(EventArgs e)
    {
        if (Owner is Form owner)
        {
            var area = Screen.FromControl(owner).WorkingArea;
            Location = new Point(
                Math.Clamp(owner.Left + (owner.Width - Width) / 2, area.Left, area.Left + Math.Max(0, area.Width - Width)),
                Math.Clamp(owner.Top + (owner.Height - Height) / 2, area.Top, area.Top + Math.Max(0, area.Height - Height)));
        }
        Activate();
        base.OnShown(e);
    }

    private Button AddButton(string key, DialogResult result)
    {
        var button = new Button
        {
            Text = UiText.Get(key), DialogResult = result, AutoSize = true, FlatStyle = FlatStyle.Flat,
            Padding = new Padding(10, 2, 10, 2)
        };
        buttons.Controls.Add(button);
        return button;
    }

    protected override void OnLoad(EventArgs e)
    {
        ApplyPalette();
        base.OnLoad(e);
    }

    protected override void WndProc(ref Message message)
    {
        base.WndProc(ref message);
        if (Palette != null && AppPalette.IsThemeChange(message.Msg)) ApplyPalette();
    }

    private void ApplyPalette()
    {
        var updated = AppPalette.Resolve(appTheme);
        if (updated == Palette) return;
        Palette = updated;
        Palette.ApplyControls(this, confirm);
        Palette.ApplyTitleBar(this);
        Invalidate(true);
    }

    internal static DialogResult ShowMessage(Form owner, AppTheme appTheme, string message, string title, bool confirm = false)
    {
        using var dialog = new AppearanceDialog(owner, appTheme, title, confirm ? "Yes" : "Ok", confirm ? "No" : null);
        dialog.Content.Controls.Add(new Label { Text = message, AutoSize = true, MaximumSize = new Size(380, 0) });
        return dialog.ShowOn(owner);
    }
}
