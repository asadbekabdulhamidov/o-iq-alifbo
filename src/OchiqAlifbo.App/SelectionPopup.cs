using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using OchiqAlifbo.Core;
using static OchiqAlifbo.App.Native;

namespace OchiqAlifbo.App;

/// <summary>
/// Sichqoncha bilan matn belgilanganini kuzatadi (sudrab belgilash, ikki marta bosish, Shift+bosish)
/// va belgilangan joy yonida <see cref="SelectionPopup"/> ni ko'rsatadi. Matnni o'qimaydi va buferga tegmaydi —
/// buferdan faqat tugma bosilgandan keyin foydalaniladi.
/// </summary>
internal sealed class SelectionWatcher : IDisposable
{
    readonly Settings _s;
    readonly SelectionPopup _popup;
    readonly HookProc _proc; // GC yig'maslik uchun
    readonly System.Windows.Forms.Timer _delay = new() { Interval = 160 };
    IntPtr _hook;
    IntPtr _ibeam;

    POINT _downPt, _lastUpPt, _pendingPt;
    bool _downIBeam;
    long _lastUpAt;

    public SelectionWatcher(Settings s, SelectionPopup popup)
    {
        _s = s;
        _popup = popup;
        _proc = Callback;
        _delay.Tick += (_, _) => { _delay.Stop(); TryShow(); };
    }

    public bool Start()
    {
        _ibeam = LoadCursor(IntPtr.Zero, IDC_IBEAM);
        _hook = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        return _hook != IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero) UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
        _delay.Dispose();
    }

    IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            try { OnMouse((int)wParam, Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam).pt); }
            catch { }
        }
        return CallNextHookEx(_hook, code, wParam, lParam);
    }

    bool CursorIsIBeam()
    {
        var ci = new CURSORINFO { cbSize = Marshal.SizeOf<CURSORINFO>() };
        return GetCursorInfo(ref ci) && ci.hCursor == _ibeam;
    }

    void OnMouse(int msg, POINT pt)
    {
        bool onPopup = _popup.Visible && _popup.Bounds.Contains(pt.X, pt.Y);

        if (msg is WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN)
        {
            if (onPopup) return;
            _delay.Stop();
            if (_popup.Visible) _popup.BeginInvoke(_popup.HideNow);
            if (msg == WM_LBUTTONDOWN)
            {
                _downPt = pt;
                _downIBeam = CursorIsIBeam();
            }
            return;
        }

        if (msg != WM_LBUTTONUP || onPopup) return;
        if (!_s.Enabled || !_s.ShowSelectionButtons) return;

        long now = Environment.TickCount64;
        int dragX = Math.Max(4, GetSystemMetrics(68 /*SM_CXDRAG*/)), dragY = Math.Max(4, GetSystemMetrics(69 /*SM_CYDRAG*/));
        bool dragged = Math.Abs(pt.X - _downPt.X) > dragX || Math.Abs(pt.Y - _downPt.Y) > dragY;
        bool doubleClick = now - _lastUpAt <= GetDoubleClickTime()
                           && Math.Abs(pt.X - _lastUpPt.X) <= dragX * 2 && Math.Abs(pt.Y - _lastUpPt.Y) <= dragY * 2;
        bool shiftClick = IsDown(InputSender.VK_SHIFT);
        _lastUpAt = now;
        _lastUpPt = pt;

        if ((dragged || doubleClick || shiftClick) && (_downIBeam || CursorIsIBeam()))
        {
            _pendingPt = pt;
            _delay.Stop();
            _delay.Start(); // dastur belgilashni tugatib olsin
        }
    }

    void TryShow()
    {
        if (!_s.Enabled || !_s.ShowSelectionButtons) return;
        if (IsDown(0x01 /*VK_LBUTTON*/)) return; // yana bosib turibdi
        var fg = GetForegroundWindow();
        if (fg == IntPtr.Zero || fg == _popup.Handle) return;
        if (WindowCheck.IsExcluded(fg, _s) || WindowCheck.FocusIsPassword(fg)) return;
        _popup.ShowAt(new Point(_pendingPt.X, _pendingPt.Y), fg, _s.Target);
    }
}

/// <summary>Fokusni olmaydigan kichik suzuvchi panel: Yangi alifbo · Lotin · Kirill.</summary>
internal sealed class SelectionPopup : Form
{
    static readonly (string Text, Script Target)[] Items =
    {
        ("Yangi alifbo", Script.NewLatin),
        ("Lotin", Script.OldLatin),
        ("Kirill", Script.Cyrillic),
    };

    static readonly Color Accent = Color.FromArgb(67, 56, 202);
    static readonly Color AccentHover = Color.FromArgb(55, 45, 175);
    static readonly Color Border = Color.FromArgb(214, 214, 224);
    static readonly Color ItemBack = Color.FromArgb(244, 244, 250);
    static readonly Color ItemHover = Color.FromArgb(228, 226, 252);

    const int WM_DPICHANGED = 0x02E0, CS_DROPSHADOW = 0x20000;
    const int AutoHideMs = 7000;

    readonly System.Windows.Forms.Timer _tick = new() { Interval = 150 };
    readonly Rectangle[] _rects = new Rectangle[Items.Length];
    Font _font = new("Segoe UI", 12f, GraphicsUnit.Pixel);
    float _scale = 1f;
    int _hover = -1, _pressed = -1;
    Script _current;
    IntPtr _owner;
    long _shownAt;
    string? _note;
    int _hideAfterMs = AutoHideMs;

    /// <summary>Foydalanuvchi alifboni tanladi.</summary>
    public event Action<Script>? Picked;

    public SelectionPopup()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        DoubleBuffered = true;
        Text = "Ochiq Alifbo";
        _tick.Tick += (_, _) => OnTick();
        CreateHandle();
        TryRoundCorners();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_TOOLWINDOW;
            cp.ClassStyle |= CS_DROPSHADOW;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)MA_NOACTIVATE; return; }
        if (m.Msg == WM_DPICHANGED) { m.Result = IntPtr.Zero; return; } // o'lchamni o'zimiz hisoblaymiz
        base.WndProc(ref m);
    }

    public void ShowAt(Point p, IntPtr owner, Script current)
    {
        _owner = owner;
        _current = current;
        _note = null;
        _hideAfterMs = AutoHideMs;
        _hover = _pressed = -1;
        DoLayout(DpiScaleAt(p));

        var wa = Screen.FromPoint(p).WorkingArea;
        int gap = S(14);
        int x = p.X - Width / 2, y = p.Y + gap;
        if (y + Height > wa.Bottom) y = p.Y - gap - Height;
        x = Math.Clamp(x, wa.Left + 2, Math.Max(wa.Left + 2, wa.Right - Width - 2));
        y = Math.Clamp(y, wa.Top + 2, Math.Max(wa.Top + 2, wa.Bottom - Height - 2));
        Location = new Point(x, y);

        _shownAt = Environment.TickCount64;
        if (!Visible) Show();
        SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        Invalidate();
        _tick.Start();
    }

    /// <summary>Panel o'rnida qisqa xabar ko'rsatadi (masalan, "Nusxalandi").</summary>
    public void ShowNote(string text)
    {
        _note = text;
        _hover = _pressed = -1;
        Cursor = Cursors.Default;
        var anchor = Location;
        int w = TextRenderer.MeasureText(text, _font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width + S(28);
        var wa = Screen.FromPoint(anchor).WorkingArea;
        int x = Math.Clamp(anchor.X, wa.Left + 2, Math.Max(wa.Left + 2, wa.Right - w - 2));
        Bounds = new Rectangle(x, anchor.Y, w, S(28) + S(5) * 2);
        _hideAfterMs = 3500;
        _shownAt = Environment.TickCount64;
        if (!Visible) Show();
        SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        Invalidate();
        _tick.Start();
    }

    public void HideNow()
    {
        _tick.Stop();
        if (Visible) Hide();
    }

    void OnTick()
    {
        if (!Visible) { _tick.Stop(); return; }
        if (GetForegroundWindow() != _owner) { HideNow(); return; }
        bool hovered = Bounds.Contains(Cursor.Position);
        if (hovered) _shownAt = Environment.TickCount64;
        else if (Environment.TickCount64 - _shownAt > _hideAfterMs) HideNow();
    }

    int S(int v) => (int)Math.Round(v * _scale);

    void DoLayout(float scale)
    {
        _scale = scale;
        _font.Dispose();
        _font = new Font("Segoe UI Semibold", 12.5f * scale, GraphicsUnit.Pixel);
        int pad = S(5), gap = S(4), h = S(28), x = pad;
        for (int i = 0; i < Items.Length; i++)
        {
            int w = TextRenderer.MeasureText(Items[i].Text, _font).Width + S(22);
            _rects[i] = new Rectangle(x, pad, w, h);
            x += w + gap;
        }
        Size = new Size(x - gap + pad, h + pad * 2);
    }

    static float DpiScaleAt(Point p)
    {
        try
        {
            var mon = MonitorFromPoint(new POINT { X = p.X, Y = p.Y }, 2 /*MONITOR_DEFAULTTONEAREST*/);
            if (GetDpiForMonitor(mon, 0, out uint dx, out _) == 0 && dx > 0) return dx / 96f;
        }
        catch { }
        return 1f;
    }

    void TryRoundCorners()
    {
        try { int pref = 2; DwmSetWindowAttribute(Handle, 33 /*DWMWA_WINDOW_CORNER_PREFERENCE*/, ref pref, sizeof(int)); }
        catch { /* Windows 10 — oddiy burchaklar */ }
    }

    int HitTest(Point p)
    {
        if (_note != null) return -1;
        for (int i = 0; i < _rects.Length; i++) if (_rects[i].Contains(p)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int h = HitTest(e.Location);
        if (h != _hover) { _hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = -1; _pressed = -1; Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { _pressed = HitTest(e.Location); Invalidate(); }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        int i = HitTest(e.Location);
        bool same = i >= 0 && i == _pressed;
        _pressed = -1;
        if (!same) { Invalidate(); return; }
        HideNow();
        Picked?.Invoke(Items[i].Target);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        using (var pen = new Pen(Border, 1)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);

        if (_note != null)
        {
            TextRenderer.DrawText(g, _note, _font, ClientRectangle, Color.FromArgb(30, 27, 75),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            return;
        }

        for (int i = 0; i < Items.Length; i++)
        {
            var r = _rects[i];
            bool current = Items[i].Target == _current;
            Color back = current ? (_hover == i ? AccentHover : Accent) : (_hover == i ? ItemHover : ItemBack);
            Color fore = current ? Color.White : Color.FromArgb(30, 27, 75);
            using (var path = Rounded(r, S(7)))
            using (var b = new SolidBrush(back))
                g.FillPath(b, path);
            TextRenderer.DrawText(g, Items[i].Text, _font, r, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    static GraphicsPath Rounded(Rectangle r, int radius)
    {
        int d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _tick.Dispose(); _font.Dispose(); }
        base.Dispose(disposing);
    }
}
