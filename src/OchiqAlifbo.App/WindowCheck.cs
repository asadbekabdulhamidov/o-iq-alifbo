using System.Diagnostics;
using static OchiqAlifbo.App.Native;

namespace OchiqAlifbo.App;

/// <summary>Oynaning istisno dasturga tegishliligi va parol maydoni tekshiruvi.</summary>
internal static class WindowCheck
{
    static readonly int OwnPid = Environment.ProcessId;

    public static bool IsOwn(IntPtr hwnd)
    {
        GetWindowThreadProcessId(hwnd, out uint pid);
        return pid == OwnPid;
    }

    public static bool IsExcluded(IntPtr hwnd, Settings s)
    {
        GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == OwnPid) return false;
        try
        {
            using var p = Process.GetProcessById((int)pid);
            var name = (p.ProcessName + ".exe").ToLowerInvariant();
            return s.ExcludedApps.Any(e => string.Equals(e.Trim(), name, StringComparison.OrdinalIgnoreCase));
        }
        catch { return false; }
    }

    public static bool FocusIsPassword(IntPtr hwnd)
    {
        var info = new GUITHREADINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<GUITHREADINFO>() };
        uint tid = GetWindowThreadProcessId(hwnd, out _);
        if (!GetGUIThreadInfo(tid, ref info) || info.hwndFocus == IntPtr.Zero) return false;
        return (GetWindowLong(info.hwndFocus, GWL_STYLE) & ES_PASSWORD) != 0;
    }
}
