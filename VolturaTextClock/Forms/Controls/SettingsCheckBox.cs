using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VolturaTextClock.Forms.Controls;

internal sealed class SettingsCheckBox : CheckBox
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal AppPalette Palette { get; set; }

    private bool hovered;

    internal SettingsCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        AutoSize = true;
        MouseEnter += (_, _) => { hovered = true; Invalidate(); };
        MouseLeave += (_, _) => { hovered = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Palette == null) { base.OnPaint(e); return; }
        e.Graphics.Clear(Palette.Surface);
        bool focused = Focused && ShowFocusCues;
        int size = LogicalToDeviceUnits(12);
        int stroke = Math.Max(1, LogicalToDeviceUnits(1));
        var bounds = new Rectangle(stroke, (Height - size) / 2, size, size);
        using var fill = new SolidBrush(Checked ? Palette.Accent : Palette.Field);
        using var border = new Pen(Checked || hovered || focused ? Palette.Accent : Palette.Border, stroke);
        e.Graphics.FillRectangle(fill, bounds);
        e.Graphics.DrawRectangle(border, bounds);
        if (Checked)
        {
            using var tick = new Pen(Palette.Surface, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawLines(tick, new[] { new PointF(bounds.X + size * .22f, bounds.Y + size * .5f),
                new PointF(bounds.X + size * .42f, bounds.Y + size * .69f), new PointF(bounds.X + size * .78f, bounds.Y + size * .33f) });
        }
        var label = Rectangle.FromLTRB(bounds.Right + LogicalToDeviceUnits(4), 0, Width, Height);
        TextRenderer.DrawText(e.Graphics, Text, Font, label, Enabled ? Palette.Text : Palette.Muted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping);
        if (focused && label.Width > 1) ControlPaint.DrawFocusRectangle(e.Graphics, label, Palette.Text, Palette.Surface);
    }
}
