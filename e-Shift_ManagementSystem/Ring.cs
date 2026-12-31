using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace e_Shift_ManagementSystem
{
    /// <summary>The coloured ring around the word "Summary".</summary>
    public class Ring : Panel
    {
        private const int Thickness = 18;

        public Ring()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var area = Rectangle.Inflate(ClientRectangle, -Thickness, -Thickness);
            if (area.Width <= 0 || area.Height <= 0)
                return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var colours = new LinearGradientBrush(ClientRectangle, Color.DarkOrange, Color.MidnightBlue, 45f))
            using (var pen = new Pen(colours, Thickness))
                e.Graphics.DrawEllipse(pen, area);
        }
    }
}
