using System.Drawing;
using System.Windows.Forms;

namespace VolturaTextClock.Forms.Controls;

internal sealed class AppearanceDialog : Form
{
    private readonly AppPalette palette;
    private readonly FlowLayoutPanel buttons;
    private readonly Button confirm;
    internal FlowLayoutPanel Content { get; }
    internal void SetCanConfirm(bool enabled) => confirm.Enabled = enabled;

    internal AppearanceDialog(Form owner, AppPalette palette, string title, string confirmKey, string cancelKey = "Cancel")
    {
        SuspendLayout();
        this.palette = palette;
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
        if (cancelKey != null)
            CancelButton = AddButton(cancelKey, cancelKey == "No" ? DialogResult.No : DialogResult.Cancel);
        AcceptButton = confirm;
        layout.Controls.Add(Content, 0, 0);
        layout.Controls.Add(buttons, 0, 1);
        Controls.Add(layout);
    }

    internal DialogResult ShowOn(Form owner)
    {
        ResumeLayout(true);
        return ShowDialog(owner);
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
        palette.ApplyControls(this, confirm);
        palette.ApplyTitleBar(this);
        base.OnLoad(e);
    }

    internal static DialogResult ShowMessage(Form owner, AppPalette palette, string message, string title, bool confirm = false)
    {
        using var dialog = new AppearanceDialog(owner, palette, title, confirm ? "Yes" : "Ok", confirm ? "No" : null);
        dialog.Content.Controls.Add(new Label { Text = message, AutoSize = true, MaximumSize = new Size(380, 0) });
        return dialog.ShowOn(owner);
    }
}
