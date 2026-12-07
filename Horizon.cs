using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class Horizon : Panel
{
    internal Horizon() { DoubleBuffered = true; }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(Width / 800f, Height / 116f);
        using (var sky = new LinearGradientBrush(new Rectangle(0,0,800,116), Color.FromArgb(16,43,47), Color.FromArgb(40,90,85), 0f))
        using (var sun = new SolidBrush(Color.FromArgb(255,191,112)))
        using (var dark = new SolidBrush(Color.FromArgb(21,54,57)))
        using (var bank = new SolidBrush(Color.FromArgb(13,39,42)))
        using (var waves = new Pen(Color.FromArgb(81,147,135), 1.1f)) {
            g.FillRectangle(sky, 0,0,800,116);
            g.FillEllipse(sun, 640,18,56,56);
            for(int i=0;i<5;i++) g.DrawLine(waves, 620,62+i*3,712,62+i*3);
            g.FillPolygon(dark, new[]{new Point(375,116),new Point(455,88),new Point(517,93),new Point(614,60),new Point(650,72),new Point(710,65),new Point(800,28),new Point(802,116)});
            g.FillPolygon(bank, new[]{new Point(460,116),new Point(551,96),new Point(608,104),new Point(717,80),new Point(764,85),new Point(800,71),new Point(802,116)});
            for(int i=0; i<4; i++) g.DrawBezier(waves, 445+i*34,118,556+i*15,86,650+i*14,120,806,78+i*7);
        }
    }
}