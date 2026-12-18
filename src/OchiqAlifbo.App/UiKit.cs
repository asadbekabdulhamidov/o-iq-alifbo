using System.Drawing.Drawing2D;

namespace OchiqAlifbo.App;

/// <summary>Oynaning ranglari va shriftlari — bitta joyda.</summary>
internal static class Theme
{
    public static readonly Color Back = Color.FromArgb(243, 244, 248);
    public static readonly Color Card = Color.White;
    public static readonly Color Border = Color.FromArgb(226, 228, 236);
    public static readonly Color Accent = Color.FromArgb(67, 56, 202);
    public static readonly Color AccentDark = Color.FromArgb(55, 45, 175);
    public static readonly Color AccentSoft = Color.FromArgb(238, 236, 253);
    public static readonly Color Text = Color.FromArgb(24, 24, 36);
    public static readonly Color Muted = Color.FromArgb(108, 112, 128);
    public static readonly Color Green = Color.FromArgb(22, 163, 74);
    public static readonly Color GreenSoft = Color.FromArgb(220, 246, 230);
    public static readonly Color Gray = Color.FromArgb(156, 160, 172);
    public static readonly Color GraySoft = Color.FromArgb(232, 233, 238);

    public static Font F(float size, FontStyle style = FontStyle.Regular) => new("Segoe UI", size, style);
    public static Font Semi(float size) => new("Segoe UI Semibold", size);

    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var p = new GraphicsPath();
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static float Scale(Control c) => c.DeviceDpi / 96f;
}

/// <summary>Oq, yumaloq burchakli karta.</summary>
internal sealed class Card : Panel
{
    public Card()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Theme.Card;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Back);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Theme.Scale(this);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.Rounded(r, 14 * s);
        using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, path);
        using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, path);
    }
}

/// <summary>Yumaloq tugma: asosiy (to'ldirilgan) yoki oddiy (chegarali).</summary>
internal sealed class RoundButton : Control
{
    bool _hover, _down;
    public bool Primary { get; set; }

    public RoundButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        Cursor = Cursors.Hand;
        Font = Theme.Semi(10.5f);
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Back);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Theme.Scale(this);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.Rounded(r, 10 * s);
        Color back = Primary ? (_down || _hover ? Theme.AccentDark : Theme.Accent) : (_hover ? Theme.AccentSoft : Color.White);
        using (var b = new SolidBrush(back)) g.FillPath(b, path);
        if (!Primary) using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, path);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Primary ? Color.White : Theme.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Alifbo tanlash tugmasi: katta sarlavha va kichik misol.</summary>
internal sealed class ChoiceButton : Control
{
    bool _hover, _selected;
    public string Title { get; set; } = "";
    public string Sample { get; set; } = "";
    public bool Selected { get => _selected; set { _selected = value; Invalidate(); } }

    public ChoiceButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Card);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Theme.Scale(this);
        var r = new RectangleF(1, 1, Width - 2.5f, Height - 2.5f);
        using var path = Theme.Rounded(r, 12 * s);
        Color back = _selected ? Theme.Accent : (_hover ? Theme.AccentSoft : Color.FromArgb(248, 248, 251));
        using (var b = new SolidBrush(back)) g.FillPath(b, path);
        if (!_selected) using (var pen = new Pen(_hover ? Theme.Accent : Theme.Border, 1.2f * s)) g.DrawPath(pen, path);

        using var titleFont = Theme.Semi(12f);
        using var sampleFont = Theme.F(9.5f);
        int h = Height;
        var top = new Rectangle(0, (int)(h * 0.16f), Width, (int)(h * 0.42f));
        var bottom = new Rectangle(0, (int)(h * 0.55f), Width, (int)(h * 0.32f));
        TextRenderer.DrawText(g, Title, titleFont, top, _selected ? Color.White : Theme.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, Sample, sampleFont, bottom, _selected ? Color.FromArgb(222, 220, 255) : Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Chiroyli o'chirgich (CheckBox o'rnida): chapda matn, o'ngda tugma.</summary>
internal sealed class Switch : CheckBox
{
    public Switch()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        AutoSize = false;
        Cursor = Cursors.Hand;
        Font = Theme.F(10.5f);
    }

    protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Card);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Theme.Scale(this);
        float sw = 44 * s, sh = 24 * s;
        var track = new RectangleF(Width - sw - 2 * s, (Height - sh) / 2, sw, sh);
        using (var path = Theme.Rounded(track, sh / 2))
        using (var b = new SolidBrush(Checked ? Theme.Accent : Theme.GraySoft))
            g.FillPath(b, path);
        float k = sh - 6 * s;
        float kx = Checked ? track.Right - k - 3 * s : track.X + 3 * s;
        using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, kx, track.Y + 3 * s, k, k);

        var textRect = new Rectangle(0, 0, (int)(track.X - 10 * s), Height);
        TextRenderer.DrawText(g, Text, Font, textRect, Enabled ? Theme.Text : Theme.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g, new Rectangle(0, 0, Width, Height));
    }
}

/// <summary>Raqamli qadam: doira ichida raqam, yonida sarlavha va izoh.</summary>
internal sealed class Step : Control
{
    public int Number { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";

    public Step()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Card);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Theme.Scale(this);
        float d = 30 * s;
        using (var b = new SolidBrush(Theme.AccentSoft)) g.FillEllipse(b, 0, 2 * s, d, d);
        using var numFont = Theme.Semi(11f);
        TextRenderer.DrawText(g, Number.ToString(), numFont, new Rectangle(0, (int)(2 * s), (int)d, (int)d), Theme.Accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        int x = (int)(d + 14 * s);
        using var titleFont = Theme.Semi(11f);
        using var bodyFont = Theme.F(9.75f);
        var titleSize = TextRenderer.MeasureText(Title, titleFont);
        TextRenderer.DrawText(g, Title, titleFont, new Point(x, (int)(2 * s)), Theme.Text, TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, Body, bodyFont, new Rectangle(x, (int)(4 * s) + titleSize.Height, Width - x, Height), Theme.Muted,
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Holat belgisi: "Yoqilgan" (yashil) yoki "O'chirilgan" (kulrang).</summary>
internal sealed class StatusPill : Control
{
    bool _on;
    public bool On { get => _on; set { _on = value; Invalidate(); } }

    public StatusPill()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Font = Theme.Semi(10.5f);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Back);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Theme.Scale(this);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = Theme.Rounded(r, Height / 2f))
        using (var b = new SolidBrush(_on ? Theme.GreenSoft : Theme.GraySoft))
            g.FillPath(b, path);
        float dot = 9 * s;
        string text = _on ? "Yoqilgan" : "O'chirilgan";
        var ts = TextRenderer.MeasureText(text, Font);
        float total = dot + 8 * s + ts.Width;
        float x = (Width - total) / 2;
        using (var b = new SolidBrush(_on ? Theme.Green : Theme.Gray)) g.FillEllipse(b, x, (Height - dot) / 2, dot, dot);
        TextRenderer.DrawText(g, text, Font, new Point((int)(x + dot + 8 * s), (Height - ts.Height) / 2), _on ? Color.FromArgb(21, 128, 61) : Theme.Muted);
    }
}
