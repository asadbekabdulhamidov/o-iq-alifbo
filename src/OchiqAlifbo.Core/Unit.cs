namespace OchiqAlifbo.Core;

/// <summary>Kirishdagi bir bo'lak (harf yoki harf birikmasi) va unga mos chiqish.</summary>
internal readonly record struct Unit(int Start, string Output);

internal static class Casing
{
    /// <summary>
    /// So'zni kichik harflarda o'giradi va asl so'zning bosh/kichik harflarini qayta tiklaydi.
    /// </summary>
    public static string Apply(string word, Func<string, List<Unit>> convert)
    {
        var lower = Chars.Lower(word);
        var units = convert(lower);

        int letters = 0, uppers = 0;
        foreach (var c in word)
        {
            if (!char.IsLetter(c)) continue;
            letters++;
            if (char.IsUpper(c)) uppers++;
        }
        bool allCaps = letters >= 2 && uppers == letters;

        var sb = new System.Text.StringBuilder(word.Length + 4);
        foreach (var u in units)
        {
            if (allCaps) sb.Append(u.Output.ToUpperInvariant());
            else if (u.Start < word.Length && char.IsUpper(word[u.Start])) sb.Append(Chars.Capitalize(u.Output));
            else sb.Append(u.Output);
        }
        return sb.ToString();
    }
}
