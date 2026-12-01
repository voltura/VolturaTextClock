using System.Windows.Forms;

namespace VolturaTextClock;

public partial class SettingsForm
{
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        palette?.ApplyTitleBar(this);
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (palette != null && m.Msg is 0x0015 or 0x001A or 0x031A)
        {
            var updated = AppPalette.Resolve(appTheme);
            if (updated != palette)
            {
                ApplyPalette(updated);
                RefreshPreview(reloadBackground: true);
            }
        }
    }

    private void ApplyPalette(AppPalette updated)
    {
        if (updated == palette) return;
        palette = updated;
        palette.ApplyControls(this, AcceptButton as Button);
        if (IsHandleCreated) palette.ApplyTitleBar(this);
        Invalidate(true);
    }
}
