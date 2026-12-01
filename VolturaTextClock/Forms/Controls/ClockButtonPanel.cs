using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VolturaTextClock.Forms.Controls
{
    internal sealed class ClockButtonPanel : Panel
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal AppPalette Palette { get; set; }

        public ClockButtonPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Palette == null || Width < 4 || Height < 4) return;
            float radius = System.Math.Min(9 * DeviceDpi / 96f, (Height - 2) / 2f);
            using var outline = new GraphicsPath();
            outline.AddRoundedRectangle(new RectangleF(.5f, .5f, Width - 1, Height - 1), new SizeF(radius, radius));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var fill = new SolidBrush(Palette.Surface);
            e.Graphics.FillPath(fill, outline);
            using var border = new Pen(Palette.Border);
            e.Graphics.DrawPath(border, outline);
        }
    }
}
