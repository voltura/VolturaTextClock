using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace VolturaTextClock.Forms.Controls;

internal sealed class SettingsTabs : TabControl
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal AppPalette Palette { get; set; }

    internal SettingsTabs()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        SizeMode = TabSizeMode.Fixed;
        SelectedIndexChanged += (_, _) => Invalidate();
        GotFocus += (_, _) => Invalidate();
        LostFocus += (_, _) => Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ResizeTabs();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ResizeTabs();
    }

    private void ResizeTabs() => ItemSize = new Size(LogicalToDeviceUnits(152), LogicalToDeviceUnits(32));

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Palette == null) base.OnPaintBackground(e);
        else e.Graphics.Clear(Palette.Surface);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Palette == null) return;
        using var highlight = new SolidBrush(Palette.Highlight);
        using var border = new Pen(Palette.Border);
        using var accent = new SolidBrush(Palette.Accent);
        var content = DisplayRectangle;
        content.Inflate(1, 1);
        e.Graphics.DrawRectangle(border, content);
        for (int index = 0; index < TabCount; index++)
        {
            bool selected = index == SelectedIndex;
            var bounds = GetTabRect(index);
            bounds.Width -= LogicalToDeviceUnits(4);
            if (selected)
            {
                e.Graphics.FillRectangle(highlight, bounds);
                int underline = LogicalToDeviceUnits(2);
                e.Graphics.FillRectangle(accent, bounds.X, bounds.Bottom - underline, bounds.Width, underline);
            }
            TextRenderer.DrawText(e.Graphics, TabPages[index].Text, Font, bounds,
                selected ? Palette.Accent : Palette.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            if (selected && Focused && ShowFocusCues)
            {
                bounds.Inflate(-3, -3);
                ControlPaint.DrawFocusRectangle(e.Graphics, bounds, Palette.Text, Palette.Highlight);
            }
        }
    }
}
