using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VolturaTextClock.Forms.Controls;

internal sealed class ClockActionButton : Button
{
    private readonly string action;
    private bool hover;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal AppPalette Palette { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool Selected { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool KeyboardMenu { get; set; }

    internal ClockActionButton(string action)
    {
        this.action = action;
        AccessibleName = UiText.Get(action);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        Cursor = Cursors.Hand;
        TabStop = true;
        MouseEnter += (_, _) => { hover = true; Invalidate(); };
        MouseLeave += (_, _) => { hover = false; Invalidate(); };
        GotFocus += (_, _) => Invalidate();
        LostFocus += (_, _) => Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Palette?.Surface ?? BackColor);
        if (Palette == null) return;
        bool focus = Focused && (KeyboardMenu || ShowFocusCues);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.ScaleTransform(Width / 36f, Height / 36f);
        using var shape = new GraphicsPath();
        shape.AddRoundedRectangle(new RectangleF(1.5f, 1.5f, 33, 33), new SizeF(6, 6));
        if (hover || focus || Selected)
        {
            using var fill = new SolidBrush(Palette.Highlight);
            e.Graphics.FillPath(fill, shape);
        }
        using var pen = new Pen(action == "Options" || hover || focus || Selected ? Palette.Accent : Palette.Text, 1.7f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        var g = e.Graphics;
        switch (action)
        {
            case "Options":
                for (int y = 12; y <= 24; y += 6) g.DrawLine(pen, 11, y, 25, y);
                break;
            case "Close": g.DrawLine(pen, 12, 12, 24, 24); g.DrawLine(pen, 24, 12, 12, 24); break;
            case "Minimize": g.DrawLine(pen, 11, 23, 25, 23); break;
            case "Pin":
                g.DrawLines(pen, new[] { new Point(15, 10), new Point(25, 20), new Point(22, 20), new Point(18, 24), new Point(12, 18), new Point(16, 14), new Point(15, 10) });
                g.DrawLine(pen, 15, 21, 10, 26); break;
            default:
                for (int x = 12; x <= 24; x += 6) g.DrawLine(pen, x, 10, x, 26);
                g.DrawLine(pen, 9, 15, 15, 15); g.DrawLine(pen, 15, 22, 21, 22); g.DrawLine(pen, 21, 14, 27, 14); break;
        }
        if (focus)
        {
            using var outline = new Pen(Palette.Accent, 1);
            g.DrawPath(outline, shape);
        }
    }
}
