using System.Runtime.InteropServices;
using static OchiqAlifbo.App.Native;

namespace OchiqAlifbo.App;

/// <summary>Tugma bosishlarini Windows'ga yuboradi. O'zimiz yuborganini belgi bilan ajratamiz.</summary>
internal static class InputSender
{
    /// <summary>O'zimiz yuborgan hodisalarni hook'da tanib olish uchun belgi.</summary>
    public static readonly IntPtr Magic = new(0x0A1F_B0C0);

    public const int VK_BACK = 0x08, VK_TAB = 0x09, VK_RETURN = 0x0D, VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12,
        VK_CAPITAL = 0x14, VK_LEFT = 0x25, VK_LWIN = 0x5B, VK_RWIN = 0x5C, VK_LSHIFT = 0xA0, VK_RSHIFT = 0xA1,
        VK_LCONTROL = 0xA2, VK_RCONTROL = 0xA3, VK_LMENU = 0xA4, VK_RMENU = 0xA5, VK_PACKET = 0xE7;

    static INPUT Key(ushort vk, bool up, bool extended = false) => new()
    {
        type = INPUT_KEYBOARD,
        // Skan-kod ham kerak: Qt (Telegram) kabi dasturlar Ctrl+C/Ctrl+V ni faqat skan-kod bilan taniydi.
        U = new InputUnion { ki = new KEYBDINPUT { wVk = vk, wScan = (ushort)MapVirtualKey(vk, 0 /*MAPVK_VK_TO_VSC*/), dwFlags = (up ? KEYEVENTF_KEYUP : 0) | (extended ? KEYEVENTF_EXTENDEDKEY : 0), dwExtraInfo = Magic } },
    };

    static INPUT Unicode(char c, bool up) => new()
    {
        type = INPUT_KEYBOARD,
        U = new InputUnion { ki = new KEYBDINPUT { wScan = c, dwFlags = KEYEVENTF_UNICODE | (up ? KEYEVENTF_KEYUP : 0), dwExtraInfo = Magic } },
    };

    public static bool Send(List<INPUT> list)
    {
        if (list.Count == 0) return true;
        var arr = list.ToArray();
        return SendInput((uint)arr.Length, arr, Marshal.SizeOf<INPUT>()) == arr.Length;
    }

    /// <summary>N marta Backspace, keyin matn, keyin (ixtiyoriy) so'zni tugatgan belgi.</summary>
    public static bool Replace(int backspaces, string text, char? terminator)
    {
        var l = new List<INPUT>(backspaces * 2 + text.Length * 2 + 2);
        for (int i = 0; i < backspaces; i++) { l.Add(Key(VK_BACK, false)); l.Add(Key(VK_BACK, true)); }
        foreach (var c in text) { l.Add(Unicode(c, false)); l.Add(Unicode(c, true)); }
        if (terminator is { } t)
        {
            switch (t)
            {
                case '\r': l.Add(Key(VK_RETURN, false)); l.Add(Key(VK_RETURN, true)); break;
                case '\t': l.Add(Key(VK_TAB, false)); l.Add(Key(VK_TAB, true)); break;
                default: l.Add(Unicode(t, false)); l.Add(Unicode(t, true)); break;
            }
        }
        return Send(l);
    }

    /// <summary>Ctrl+C, Ctrl+V, Ctrl+Shift+Left kabi birikma.</summary>
    public static void Combo(params ushort[] keys)
    {
        var l = new List<INPUT>();
        foreach (var k in keys) l.Add(Key(k, false, IsExtended(k)));
        for (int i = keys.Length - 1; i >= 0; i--) l.Add(Key(keys[i], true, IsExtended(keys[i])));
        Send(l);
    }

    static bool IsExtended(ushort vk) => vk is >= 0x21 and <= 0x2E; // strelkalar, Home/End, Insert/Delete

    static readonly int[] Modifiers = { VK_LSHIFT, VK_RSHIFT, VK_LCONTROL, VK_RCONTROL, VK_LMENU, VK_RMENU, VK_LWIN, VK_RWIN };

    public static bool AnyModifierDown() => Modifiers.Any(IsDown);

    /// <summary>Foydalanuvchi hali bosib turgan Ctrl/Shift/Alt/Win tugmalarini qo'yib yuboradi.</summary>
    public static void ReleaseModifiers()
    {
        var l = new List<INPUT>();
        foreach (var vk in Modifiers)
            if (IsDown(vk)) l.Add(Key((ushort)vk, true, vk is VK_RCONTROL or VK_RMENU));
        Send(l);
    }
}
