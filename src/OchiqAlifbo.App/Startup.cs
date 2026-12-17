using Microsoft.Win32;

namespace OchiqAlifbo.App;

internal static class Startup
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static void Set(bool on)
    {
        using var k = Registry.CurrentUser.OpenSubKey(Key, true);
        if (k == null) return;
        if (on) k.SetValue("OchiqAlifbo", $"\"{Environment.ProcessPath}\" --tray");
        else k.DeleteValue("OchiqAlifbo", false);
    }
}
