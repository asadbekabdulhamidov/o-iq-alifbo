using System.Diagnostics;
using System.Text;
using OchiqAlifbo.Core;
using static OchiqAlifbo.App.Native;

namespace OchiqAlifbo.App;

/// <summary>
/// Global klaviatura kuzatuvchisi. Faqat so'z tugaganda (probel, tinish belgisi, Enter) so'zni almashtiradi.
/// Yozganingiz hech qayerga yuborilmaydi va saqlanmaydi: so'z faqat xotirada, so'z tugaguncha turadi.
/// </summary>
internal sealed class KeyboardWatcher : IDisposable
{
    readonly Settings _settings;
    readonly TypingEngine _engine = new();
    readonly HookProc _proc; // GC yig'maslik uchun maydonda turadi
    IntPtr _hook;
    IntPtr _lastWindow;
    readonly int _ownPid = Environment.ProcessId;

    public KeyboardWatcher(Settings s)
    {
        _settings = s;
        _proc = Callback;
        _engine.WordRejected += w => WordRejected?.Invoke(w);
    }

    /// <summary>Foydalanuvchi almashtirishni Backspace bilan bekor qildi.</summary>
    public event Action<string>? WordRejected;

    /// <summary>Foydalanuvchi biror tugmani bosdi (o'zimiz yuborganlari hisobga kirmaydi).</summary>
    public event Action? UserKeyDown;

    public bool Start()
    {
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        return _hook != IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero) UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }

    IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code < 0) return CallNextHookEx(_hook, code, wParam, lParam);
        try
        {
            if (Handle(wParam, Marshal(lParam))) return (IntPtr)1;
        }
        catch { _engine.Reset(); }
        return CallNextHookEx(_hook, code, wParam, lParam);
    }

    static KBDLLHOOKSTRUCT Marshal(IntPtr p) => System.Runtime.InteropServices.Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(p);

    /// <summary>true — tugma yutiladi (o'rniga almashtirish yuboriladi).</summary>
    bool Handle(IntPtr wParam, KBDLLHOOKSTRUCT k)
    {
        int msg = (int)wParam;
        if (msg != WM_KEYDOWN && msg != WM_SYSKEYDOWN) return false;
        if (k.dwExtraInfo == InputSender.Magic) return false; // o'zimiz yuborganmiz
        UserKeyDown?.Invoke();

        int vk = (int)k.vkCode;
        if (vk is InputSender.VK_SHIFT or InputSender.VK_LSHIFT or InputSender.VK_RSHIFT or InputSender.VK_CAPITAL) return false;
        if (vk is InputSender.VK_CONTROL or InputSender.VK_LCONTROL or InputSender.VK_RCONTROL
            or InputSender.VK_MENU or InputSender.VK_LMENU or InputSender.VK_RMENU
            or InputSender.VK_LWIN or InputSender.VK_RWIN) return false;

        if (!_settings.Enabled || !_settings.ReplaceWhileTyping || !ActiveContextAllowed())
        {
            _engine.Reset();
            return false;
        }

        // Ctrl/Alt/Win bilan birikma — bu matn yozish emas.
        bool ctrl = IsDown(InputSender.VK_CONTROL), alt = IsDown(InputSender.VK_MENU);
        if ((ctrl && !alt) || IsDown(InputSender.VK_LWIN) || IsDown(InputSender.VK_RWIN))
        {
            _engine.Reset();
            return false;
        }

        _engine.Target = _settings.Target;
        _engine.Options = _settings.ToOptions();

        if (vk == InputSender.VK_BACK)
        {
            var back = _engine.OnBackspace();
            if (back == null) return false;
            InputSender.Replace(back.Backspaces, back.Text, null);
            return true;
        }

        var ch = Translate(k);
        if (ch == null)
        {
            _engine.Reset(); // strelkalar, Home/End, F-tugmalar va h.k.
            return false;
        }

        var action = _engine.OnChar(ch.Value);
        if (action == null) return false;
        return InputSender.Replace(action.Backspaces, action.Text, action.Terminator);
    }

    /// <summary>Tugmani joriy klaviatura tartibida belgiga aylantiradi (holatni buzmasdan).</summary>
    static char? Translate(KBDLLHOOKSTRUCT k)
    {
        if (k.vkCode == InputSender.VK_RETURN) return '\r';
        if (k.vkCode == InputSender.VK_TAB) return '\t';
        if (k.vkCode == 0x20) return ' ';

        var hwnd = GetForegroundWindow();
        uint tid = GetWindowThreadProcessId(hwnd, out _);
        var hkl = GetKeyboardLayout(tid);

        var state = new byte[256];
        if (IsDown(InputSender.VK_SHIFT)) state[InputSender.VK_SHIFT] = 0x80;
        if ((GetKeyState(InputSender.VK_CAPITAL) & 1) != 0) state[InputSender.VK_CAPITAL] = 1;
        if (IsDown(InputSender.VK_RMENU) && IsDown(InputSender.VK_LCONTROL)) { state[InputSender.VK_CONTROL] = 0x80; state[InputSender.VK_MENU] = 0x80; }

        var sb = new StringBuilder(8);
        // 4-bayroq: o'lik tugma holatini o'zgartirmaydi (Windows 10 1607+).
        int n = ToUnicodeEx(k.vkCode, k.scanCode, state, sb, sb.Capacity, 4, hkl);
        if (n != 1) return null;
        char c = sb[0];
        return char.IsControl(c) ? null : c;
    }

    // ---- Qaysi dasturda yozilayotganini tekshirish ----

    IntPtr _cachedHwnd;
    bool _cachedAllowed;
    long _cachedAt;

    bool ActiveContextAllowed()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return false;

        long now = Environment.TickCount64;
        if (hwnd != _cachedHwnd || now - _cachedAt > 1000)
        {
            _cachedHwnd = hwnd;
            _cachedAt = now;
            _cachedAllowed = CheckWindow(hwnd);
            if (hwnd != _lastWindow) { _engine.Reset(); _lastWindow = hwnd; }
        }
        return _cachedAllowed && !FocusIsPassword(hwnd);
    }

    bool CheckWindow(IntPtr hwnd)
    {
        GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == _ownPid) return true; // o'zimizning oyna: sinash uchun
        try
        {
            using var p = Process.GetProcessById((int)pid);
            var name = (p.ProcessName + ".exe").ToLowerInvariant();
            return !_settings.ExcludedApps.Any(e => string.Equals(e.Trim(), name, StringComparison.OrdinalIgnoreCase));
        }
        catch { return true; }
    }

    static bool FocusIsPassword(IntPtr hwnd)
    {
        var info = new GUITHREADINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<GUITHREADINFO>() };
        uint tid = GetWindowThreadProcessId(hwnd, out _);
        if (!GetGUIThreadInfo(tid, ref info) || info.hwndFocus == IntPtr.Zero) return false;
        return (GetWindowLong(info.hwndFocus, GWL_STYLE) & ES_PASSWORD) != 0;
    }
}
