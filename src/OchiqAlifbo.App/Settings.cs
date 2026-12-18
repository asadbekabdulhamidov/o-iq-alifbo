using System.Text.Json;
using OchiqAlifbo.Core;

namespace OchiqAlifbo.App;

internal sealed class Settings
{
    public bool Enabled { get; set; } = true;
    public Script Target { get; set; } = Script.NewLatin;
    public bool ReplaceWhileTyping { get; set; } = true;
    /// <summary>Sichqoncha bilan matn belgilanganda yonida "Yangi alifbo · Lotin · Kirill" tugmalari chiqadi.</summary>
    public bool ShowSelectionButtons { get; set; } = true;
    public bool RunAtStartup { get; set; }
    public bool StartMinimized { get; set; }
    public bool KeepTutuqAfterO { get; set; }
    public bool ConvertHashtags { get; set; }
    public List<string> ExcludedApps { get; set; } = new() { "notepad.exe", "code.exe", "devenv.exe", "windowsterminal.exe", "cmd.exe", "powershell.exe", "keepass.exe" };

    /// <summary>Hech qachon o'girilmaydigan so'zlar (Backspace bilan bekor qilinganlari ham shu yerga tushadi).</summary>
    public List<string> IgnoredWords { get; set; } = new();

    public ConvertOptions ToOptions() => new()
    {
        KeepTutuqAfterO = KeepTutuqAfterO,
        ConvertHashtags = ConvertHashtags,
        IgnoreWords = new HashSet<string>(IgnoredWords.Select(w => w.Trim().ToLowerInvariant()).Where(w => w.Length > 0)),
    };

    public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OchiqAlifbo");
    static string FilePath => Path.Combine(Dir, "settings.json");

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

    public static Settings Load()
    {
        try { if (File.Exists(FilePath)) return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Json) ?? new(); }
        catch { /* buzilgan fayl — standart sozlamalar */ }
        return new();
    }

    public void Save()
    {
        try { Directory.CreateDirectory(Dir); File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json)); }
        catch { /* yozib bo'lmasa, jim */ }
    }
}
