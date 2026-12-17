namespace OchiqAlifbo.Core;

internal static class Chars
{
    /// <summary>Ichki (kanonik) ko'rinishdagi tutuq belgisi.</summary>
    public const char Tutuq = '\u02BC';

    /// <summary>Odamlar oʻ / gʻ / tutuq uchun yozadigan barcha "apostrof"lar.</summary>
    public const string Apostrophes = "'`\u2018\u2019\u02BB\u02BC\u00B4\u2032\u201B\u02B9\u02BD\u02CA\u02CB\uFF07";

    public static bool IsApostrophe(char c) => Apostrophes.IndexOf(c) >= 0;

    public static bool IsCyrillic(char c) => c is >= '\u0400' and <= '\u04FF';

    public const string CyrVowels = "аеёиоуўэюяы";

    public static bool IsCyrVowel(char c) => CyrVowels.IndexOf(c) >= 0;

    public static bool IsCyrConsonant(char c) => IsCyrillic(c) && char.IsLetter(c) && !IsCyrVowel(c) && c != 'ъ' && c != 'ь';

    public const string LatVowels = "aeiouö";

    public static bool IsLatVowel(char c) => LatVowels.IndexOf(c) >= 0;

    /// <summary>Turkcha/nemischa va boshqa xorijiy harflar: bunday so'zga tegmaymiz.</summary>
    public const string ForeignLatin = "ıüâîûäßéèêàùñ";

    public static string Lower(string s)
    {
        var a = s.ToCharArray();
        for (int i = 0; i < a.Length; i++) a[i] = char.ToLowerInvariant(a[i]);
        return new string(a);
    }

    public static string Capitalize(string s) =>
        s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
