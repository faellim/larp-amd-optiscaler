using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal static class Night
{
    internal static readonly Color Base = Color.FromArgb(24,21,32), Surface = Color.FromArgb(38,33,47),
        Field = Color.FromArgb(48,42,57), Line = Color.FromArgb(79,66,86), Text = Color.FromArgb(248,241,243),
        Soft = Color.FromArgb(204,188,202), Apricot = Color.FromArgb(255,180,138), Lilac = Color.FromArgb(200,172,247);
    internal static GraphicsPath Shape(Rectangle rect, int radius)
    {
        var p = new GraphicsPath();
        int d = Math.Min(radius*2, Math.Min(rect.Width,rect.Height));
        p.AddArc(rect.Left,rect.Top,d,d,180,90);
        p.AddArc(rect.Right-d,rect.Top,d,d,270,90);
        p.AddArc(rect.Right-d,rect.Bottom-d,d,d,0,90);
        p.AddArc(rect.Left,rect.Bottom-d,d,d,90,90);
        p.CloseFigure();
        return p;
    }
}

// Keep native button semantics (tab, space, Enter, accessibility), paint only the surface.
internal sealed class GlowButton : Button
{
    internal bool Primary;
    internal string Glyph;
    bool hover, down;
    internal GlowButton(string glyph)
    {
        Glyph=glyph; FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
        UseVisualStyleBackColor=false; DoubleBuffered=true; Cursor=Cursors.Hand;
        SetStyle(ControlStyles.ResizeRedraw,true);
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover=false; down=false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); down=true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); down=false; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics; using (var background = new SolidBrush(Parent.BackColor)) g.FillRectangle(background, ClientRectangle); g.SmoothingMode=SmoothingMode.AntiAlias;
        var rect=new Rectangle(1,1,Width-3,Height-3);
        var start=Primary ? Night.Apricot : Night.Field;
        var end=Primary ? Color.FromArgb(246,143,163) : Night.Surface;
        if (hover && Enabled) { start=ControlPaint.Light(start,.13f); end=ControlPaint.Light(end,.13f); }
        if (down && Enabled) start=ControlPaint.Dark(start,.07f);
        if (!Enabled) { start=Night.Surface; end=Night.Surface; }
        using(var shape=Night.Shape(rect,Primary?15:10))
        using(var brush=new LinearGradientBrush(rect,start,end,12f))
        using(var stroke=new Pen(Focused && ShowFocusCues ? Color.White : Primary ? start : Night.Line, Focused && ShowFocusCues ? 2:1)) {
            g.FillPath(brush,shape);g.DrawPath(stroke,shape);
        }
        Color fg=Enabled ? (Primary ? Night.Base : Night.Text) : Color.FromArgb(163,147,164);
        int iconWidth=Glyph==null ? 0 : Height*2/3;
        var label=new Rectangle(iconWidth,0,Width-iconWidth-4,Height);
        if (Glyph!=null) {
            using(var font=new Font("Segoe MDL2 Assets",Primary?15:11))
                TextRenderer.DrawText(g,Glyph,font,new Rectangle(7,0,iconWidth,Height),Primary?fg:Night.Lilac,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
        TextRenderer.DrawText(g,Text,Font,label,fg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
    }
}

internal sealed class ChoicePill : RadioButton
{
    bool hover;
    internal ChoicePill(string label)
    {
        Text = label;
        Appearance = Appearance.Button;
        FlatStyle = FlatStyle.Flat;
        DoubleBuffered = true;
        AutoSize = false;
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        // RadioButton may redraw only the changed state. Paint the corners in the same
        // buffered pass as the pill so stale pixels never show through the rounded edge.
        using (var background = new SolidBrush(Parent.BackColor))
            g.FillRectangle(background, ClientRectangle);
        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        if (rect.Width < 2 || rect.Height < 2) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color fill = Checked ? Night.Apricot : hover && Enabled ? Color.FromArgb(67,53,76) : Night.Field;
        if (!Enabled) fill = Night.Field;
        Color border = Focused && ShowFocusCues ? Color.White : Checked && Enabled ? Night.Apricot : Night.Line;
        using (var shape = Night.Shape(rect, rect.Height / 2))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(border, Focused && ShowFocusCues ? 2 : 1)) {
            g.FillPath(brush, shape);
            g.DrawPath(pen, shape);
        }
        TextRenderer.DrawText(g, Text, Font, rect, !Enabled ? Night.Soft : Checked ? Night.Base : Night.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

internal sealed class PillGroup : Panel
{
    internal event EventHandler SelectionChanged;
    internal int SelectedIndex
    {
        get {
            for (int i = 0; i < Controls.Count; i++)
                if (((RadioButton)Controls[i]).Checked) return i;
            return -1;
        }
        set {
            if (value < 0 || value >= Controls.Count) throw new ArgumentOutOfRangeException("value");
            ((RadioButton)Controls[value]).Checked = true;
        }
    }

    internal void SetOptions(params string[] labels)
    {
        SuspendLayout();
        try {
            while (Controls.Count > 0) Controls[Controls.Count - 1].Dispose();
            foreach (var label in labels) {
                var pill = new ChoicePill(label) { TabIndex = Controls.Count };
                pill.CheckedChanged += delegate {
                    pill.Invalidate();
                    if (pill.Checked && SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
                };
                Controls.Add(pill);
            }
        } finally { ResumeLayout(true); }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int count = Controls.Count;
        if (count == 0) return;
        int gap = Math.Max(4, Height / 5);
        int available = Math.Max(0, Width - (count - 1) * gap);
        for (int i = 0; i < count; i++) {
            int start = available * i / count;
            int end = available * (i + 1) / count;
            var button = Controls[i];
            int width = end - start;
            if (count == 1) width = Math.Min(width, TextRenderer.MeasureText(button.Text, button.Font).Width + Height);
            button.SetBounds(start + gap * i, 0, width, Height);
        }
    }
}

internal sealed class NightCard : Panel
{
    internal NightCard() { BackColor=Night.Surface; DoubleBuffered=true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias; using (var background = new SolidBrush(Parent.BackColor)) g.FillRectangle(background, ClientRectangle);
        var rect=new Rectangle(1,1,Width-3,Height-3);
        using(var path=Night.Shape(rect,15))
        using(var fill=new SolidBrush(BackColor))
        using(var pen=new Pen(Night.Line)) { g.FillPath(fill,path); g.DrawPath(pen,path); }
        base.OnPaint(e);
    }
}

// The native list retains its search, navigation and dropdown behavior.
internal sealed class NightChoice : ComboBox
{
    internal NightChoice()
    {
        DrawMode=DrawMode.OwnerDrawFixed; DropDownStyle=ComboBoxStyle.DropDownList;
        FlatStyle=FlatStyle.Flat; BackColor=Night.Field; ForeColor=Night.Text;
        ItemHeight=23;
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if(e.Index<0) return;
        bool on=(e.State & DrawItemState.Selected)!=0 && (e.State & DrawItemState.ComboBoxEdit)==0;
        using(var brush=new SolidBrush(on?Color.FromArgb(84,64,94):Night.Field)) e.Graphics.FillRectangle(brush,e.Bounds);
        var rect=e.Bounds;rect.X+=6;rect.Width-=6;
        TextRenderer.DrawText(e.Graphics,GetItemText(Items[e.Index]),Font,rect,Night.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    }
    void DrawFace(Graphics g)
    {
        var rect=ClientRectangle;
        if(rect.Width<12 || rect.Height<10) return;
        using (var background = new SolidBrush(Parent.BackColor)) g.FillRectangle(background, ClientRectangle); g.SmoothingMode=SmoothingMode.AntiAlias;
        rect.Inflate(-1,-1);
        using(var path=Night.Shape(rect,7))
        using(var fill=new SolidBrush(Night.Field))
        using(var pen=new Pen(Focused?Night.Lilac:Night.Line)) { g.FillPath(fill,path);g.DrawPath(pen,path); }
        var label=new Rectangle(8,0,Width-31,Height);
        TextRenderer.DrawText(g,Text,Font,label,Enabled?Night.Text:Night.Soft,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        if(Enabled) using(var p=new Pen(Night.Lilac,1.6f)) {
            int x=Width-17, y=Height/2-1;
            g.DrawLines(p,new[]{new Point(x-3,y),new Point(x,y+3),new Point(x+3,y)});
        }
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if(Parent==null || !IsHandleCreated) return;
        if(m.Msg==0x000F) using(var g=Graphics.FromHwnd(Handle)) DrawFace(g);
        else if((m.Msg==0x0318 || m.Msg==0x0317) && m.WParam!=IntPtr.Zero)
            using(var g=Graphics.FromHdc(m.WParam)) DrawFace(g);
    }
}

internal sealed class Horizon : Panel
{
    internal Horizon() { DoubleBuffered=true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        g.ScaleTransform(Width/840f,Height/114f);
        using(var sky=new LinearGradientBrush(new Rectangle(0,0,840,114),Color.FromArgb(39,28,57),Color.FromArgb(110,60,88),0f))
        using(var sun=new LinearGradientBrush(new Rectangle(0,16,1,65),Night.Apricot,Color.FromArgb(240,132,164),90f))
        using(var city=new SolidBrush(Color.FromArgb(54,39,64)))
        using(var water=new SolidBrush(Color.FromArgb(44,33,54)))
        using(var glint=new Pen(Color.FromArgb(135,92,128))) {
            g.FillRectangle(sky,0,0,840,114); g.FillEllipse(sun,642,13,71,71);
            int[] towers={13,9,21,31,16,42,34,55,27,18,32,10,23,16,13,29,18,7,15,10,6};
            for(int i=0;i<towers.Length;i++) {
                int x=467+i*18, h=towers[i]; g.FillRectangle(city,x,81-h,14,h);
                if(h>30) { g.FillRectangle(city,x+4,78-h,6,4); g.DrawLine(glint,x+3,86-h,x+8,86-h); }
            }
            g.FillRectangle(water,0,81,840,33);
            for(int i=0;i<9;i++) { int x=659+(i*13)%27; g.DrawLine(glint,x-i,84+3*i,x+30-i,84+3*i); }
            g.FillPolygon(city,new[]{new Point(0,65),new Point(178,66),new Point(307,79),new Point(446,75),new Point(565,83),new Point(0,99)});
            for(int i=0;i<3;i++) g.DrawBezier(glint,365+i*42,116,476+i*23,93,530+i*10,113,626+i*8,91);
        }
    }
}
