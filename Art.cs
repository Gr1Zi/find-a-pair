using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal enum Theme { Symbols, PlayingCards, Cats }

internal static class Art
{
    internal static readonly Color Paper = Color.FromArgb(250, 246, 231);
    internal static readonly Color Ink = Color.FromArgb(26, 54, 48);
    internal static readonly Color Gold = Color.FromArgb(242, 193, 103);
    static readonly string[] Symbols = { "★", "☀", "♫", "♥", "◆", "☂", "✿", "☾" };
    static readonly string[] Suits = { "♠", "♥", "♦", "♣" };
    static readonly string[] Fur = { "#E7974D", "#8399AE", "#E4C07E", "#AC8DBE", "#DC9593", "#86AAA0", "#A47B60", "#E1DAC7" };

    static void Glyph(Graphics g, string text, float size, Color color, float x, float y, float w, float h)
    {
        using (var font = new Font("Segoe UI Symbol", size, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(color))
        using (var align = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            g.DrawString(text, font, brush, new RectangleF(x,y,w,h), align);
    }

    internal static void Draw(Graphics g, Rectangle bounds, Theme theme, int id, bool hidden, bool found)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(bounds.X, bounds.Y);
        g.ScaleTransform(bounds.Width / 100f, bounds.Height / 100f);
        using (var bg = new SolidBrush(hidden ? Color.FromArgb(48, 98, 82) : found ? Color.FromArgb(202, 226, 194) : Paper))
            g.FillRectangle(bg, 0, 0, 100, 100);
        using (var edge = new Pen(hidden ? Color.FromArgb(109,157,130) : Color.FromArgb(174,171,146)))
            g.DrawRectangle(edge, 4, 4, 91, 91);
        if (hidden)
        {
            using (var line = new Pen(Color.FromArgb(142,183,148), 1.3f))
                for (int r=10; r<=34; r+=8)
                    g.DrawPolygon(line, new[] { new Point(50,50-r), new Point(50+r,50), new Point(50,50+r), new Point(50-r,50) });
        }
        else if (theme == Theme.Cats) DrawCat(g,id);
        else if (theme == Theme.Symbols) Glyph(g, Symbols[id], 56, Ink, 0, 0, 100, 100);
        else
        {
            int suit = id % 4;
            Color color = suit == 1 || suit == 2 ? Color.Firebrick : Ink;
            string rank = id < 4 ? "A" : "K";
            Glyph(g, rank, 17, color, 6, 3, 23, 23);
            Glyph(g, Suits[suit], 49, color, 0, 2, 100, 96);
            Glyph(g, rank, 17, color, 71, 74, 23, 23);
        }
        g.Restore(state);
    }

    static void DrawCat(Graphics g, int id)
    {
        using (var fur = new SolidBrush(ColorTranslator.FromHtml(Fur[id])))
        using (var line = new Pen(Ink, 2.2f))
        using (var ink = new SolidBrush(Ink))
        using (var ear = new SolidBrush(Color.FromArgb(220,150,146)))
        using (var shape = new GraphicsPath())
        {
            shape.AddLines(new[] {new Point(20,47),new Point(20,19),new Point(38,32)});
            shape.AddBezier(38,32,45,29,55,29,62,32);
            shape.AddLines(new[] {new Point(62,32),new Point(80,19),new Point(80,47)});
            shape.AddBezier(80,47,96,90,4,90,20,47);
            shape.CloseFigure();
            g.FillPath(fur,shape); g.DrawPath(line,shape);
            g.FillPolygon(ear,new[] {new Point(24,26),new Point(33,33),new Point(24,37)});
            g.FillPolygon(ear,new[] {new Point(76,26),new Point(67,33),new Point(76,37)});
            if ((id & 1) != 0) g.FillEllipse(Brushes.Ivory,26,39,22,23);
            if ((id & 2) != 0)
                for (int i=-1;i<=1;i++) g.DrawLine(line,50+6*i,34,50+4*i,41);
            if ((id & 4) != 0) g.FillEllipse(Brushes.Ivory,37,55,26,15);
            g.FillEllipse(ink,34,48,5,7); g.FillEllipse(ink,61,48,5,7);
            g.FillPolygon(ink,new[]{new Point(46,56),new Point(54,56),new Point(50,61)});
            g.DrawArc(line,42,57,8,8,0,150); g.DrawArc(line,50,57,8,8,30,150);
            g.DrawLine(line,29,58,12,54); g.DrawLine(line,29,62,12,65);
            g.DrawLine(line,71,58,88,54); g.DrawLine(line,71,62,88,65);
        }
    }
}

internal sealed class Card : Button
{
    internal Theme Theme;
    internal int Face;
    internal bool Revealed, Found;
    internal Card(Theme theme, int face)
    {
        Theme=theme; Face=face;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        AccessibleName="Закрытая карточка";
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Art.Draw(e.Graphics, ClientRectangle, Theme, Face, !Revealed, Found);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle,-7,-7), Art.Ink, Art.Paper);
    }
    internal void Display(bool open, bool found)
    {
        Revealed=open; Found=found;
        AccessibleName=open ? "Карточка " + (Face+1) + (found ? ", пара найдена" : "") : "Закрытая карточка";
        Invalidate();
    }
}
