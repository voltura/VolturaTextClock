using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VolturaTextClock.Forms.Controls;

internal sealed class SettingsComboBox : ComboBox
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal AppPalette Palette { get; set; }

    internal SettingsComboBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        SelectedIndexChanged += (_, _) => Invalidate();
        GotFocus += (_, _) => Invalidate();
        LostFocus += (_, _) => Invalidate();
        DropDown += (_, _) => Invalidate();
        DropDownClosed += (_, _) => Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ResizeItems();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ResizeItems();
    }

    private void ResizeItems() => ItemHeight = LogicalToDeviceUnits(19);

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Palette == null) return;
        var bounds = ClientRectangle;
        e.Graphics.Clear(Palette.Field);
        if (bounds.Width < 2 || bounds.Height < 2) return;
        using var border = new Pen(Focused && ShowFocusCues || DroppedDown ? Palette.Accent : Palette.Border);
        e.Graphics.DrawRectangle(border, 0, 0, bounds.Width - 1, bounds.Height - 1);
        int arrowWidth = LogicalToDeviceUnits(22);
        int inset = LogicalToDeviceUnits(5);
        var label = new Rectangle(inset, 0, Math.Max(0, bounds.Width - arrowWidth - inset), bounds.Height);
        TextRenderer.DrawText(e.Graphics, GetItemText(SelectedItem), Font, label, Enabled ? Palette.Text : Palette.Muted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        int x = bounds.Right - arrowWidth / 2;
        int y = bounds.Height / 2;
        int half = LogicalToDeviceUnits(3);
        using var arrow = new Pen(Palette.Text, Math.Max(1f, DeviceDpi / 96f)) { LineJoin = LineJoin.Round };
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.DrawLines(arrow, new[] { new Point(x - half, y - half / 2), new Point(x, y + half / 2), new Point(x + half, y - half / 2) });
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (Palette == null || e.Index < 0) return;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        var fillColor = selected ? Palette.Highlight : Palette.Field;
        using var fill = new SolidBrush(fillColor);
        e.Graphics.FillRectangle(fill, e.Bounds);
        var label = e.Bounds;
        label.X += LogicalToDeviceUnits(5);
        label.Width = Math.Max(0, label.Width - LogicalToDeviceUnits(5));
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, label, Palette.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        if ((e.State & DrawItemState.Focus) != 0)
            ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds, Palette.Text, fillColor);
    }
}
