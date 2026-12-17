using System.Text;

namespace OchiqAlifbo.Core;

/// <summary>
/// Bitta so'zni o'giradi. Ichkarida hamma narsa avval "kanonik" ko'rinishga keltiriladi:
/// yangi lotin (ö ğ ş ç) + tutuq (ʼ). "s" va "h" ketma-ket kelsa — bu haqiqiy s+h (Is'hoq).
/// </summary>
internal static class Transliterator
{
    const char T = Chars.Tutuq;
    const char A = '\''; // kirishdagi barcha apostroflar shu belgiga keltiriladi

    static readonly string[] ShStems = { "ishoq", "ashob", "mushaf", "ishol", "ashobul" };

    // ---------------- Lotin (eski yoki yangi) → kanonik ----------------

    public static string LatinToCanon(string word, ConvertOptions o) => Casing.Apply(word, lower => LatinToCanonUnits(lower, o));

    static List<Unit> LatinToCanonUnits(string w, ConvertOptions o)
    {
        var s = new StringBuilder(w.Length);
        foreach (var ch in w) s.Append(Chars.IsApostrophe(ch) ? A : ch);
        w = s.ToString();

        int shKeep = -1;
        var plain = w.Replace("'", "");
        foreach (var stem in ShStems)
            if (plain.StartsWith(stem, StringComparison.Ordinal))
            {
                // "sh" ning so'zdagi o'rni (apostroflarsiz hisobda bir xil, chunki stem boshida apostrof yo'q)
                shKeep = stem.IndexOf("sh", StringComparison.Ordinal);
                break;
            }

        var u = new List<Unit>(w.Length);
        for (int i = 0; i < w.Length; i++)
        {
            char c = w[i];
            char n = i + 1 < w.Length ? w[i + 1] : '\0';
            char n2 = i + 2 < w.Length ? w[i + 2] : '\0';
            switch (c)
            {
                case 'o' when n == A:
                    u.Add(new(i, "ö")); i++;
                    continue;
                case 'g' when n == A:
                    u.Add(new(i, "ğ")); i++;
                    continue;
                case 's' when n == 'h' && i != shKeep:
                    u.Add(new(i, "ş")); i++;
                    continue;
                case 's' when n == A && n2 == 'h':
                    u.Add(new(i, "s")); u.Add(new(i + 1, T.ToString()));
                    i++;
                    continue;
                case 'c' when n == 'h':
                    u.Add(new(i, "ç")); i++;
                    continue;
                case A:
                    u.Add(new(i, T.ToString()));
                    continue;
                case 'ó' when o.NormalizeDraftLetters:
                    u.Add(new(i, "ö"));
                    continue;
                case 'ǵ' when o.NormalizeDraftLetters:
                    u.Add(new(i, "ğ"));
                    continue;
                case 'o' when n == '\u0301' && o.NormalizeDraftLetters:
                case 'o' when n == '\u0308':
                    u.Add(new(i, "ö")); i++;
                    continue;
                case 'g' when n == '\u0306' || (n == '\u0301' && o.NormalizeDraftLetters):
                    u.Add(new(i, "ğ")); i++;
                    continue;
                case 's' when n == '\u0327':
                    u.Add(new(i, "ş")); i++;
                    continue;
                case 'c' when n == '\u0327':
                    u.Add(new(i, "ç")); i++;
                    continue;
                default:
                    u.Add(new(i, c.ToString()));
                    continue;
            }
        }
        return u;
    }

    // ---------------- Kirill → kanonik ----------------

    public static string CyrillicToCanon(string word, ConvertOptions o) => Casing.Apply(word, lower => CyrToCanonUnits(lower, o));

    static List<Unit> CyrToCanonUnits(string w, ConvertOptions o)
    {
        var u = new List<Unit>(w.Length + 2);
        int start = 0;
        char prev = '\0';

        var entries = Lexicon.CyrToLat.Select(e => (e.Cyr, e.Lat)).ToList();
        if (o.OfficialMonths)
        {
            entries.Add(("сентябрь", "sentabr"));
            entries.Add(("октябрь", "oktabr"));
        }
        if (Lexicon.TryMatch(w, entries, Lexicon.CyrAffixes, out var key, out var val))
        {
            u.Add(new(0, val));
            start = key.Length;
            prev = key[^1];
        }

        for (int i = start; i < w.Length; i++)
        {
            char c = w[i];
            char n = i + 1 < w.Length ? w[i + 1] : '\0';
            bool atStart = i == 0 || !char.IsLetter(w[i - 1]) && !Chars.IsApostrophe(w[i - 1]);
            string r = c switch
            {
                'а' => "a", 'б' => "b", 'в' => "v", 'г' => "g", 'д' => "d",
                'е' => atStart || Chars.IsCyrVowel(prev) || prev is 'ъ' or 'ь' ? "ye" : "e",
                'ё' => "yo", 'ж' => "j", 'з' => "z", 'и' => "i", 'й' => "y", 'к' => "k", 'л' => "l",
                'м' => "m", 'н' => "n", 'о' => "o", 'п' => "p", 'р' => "r", 'с' => "s", 'т' => "t",
                'у' => "u", 'ф' => "f", 'х' => "x",
                'ц' => !atStart && Chars.IsCyrVowel(prev) ? "ts" : "s",
                'ч' => "ç", 'ш' => "ş", 'щ' => "şç",
                'ъ' => n is 'е' or 'ё' or 'ю' or 'я' ? "" : T.ToString(),
                'ы' => "i",
                'ь' => n == 'о' ? "y" : "",
                'э' => "e", 'ю' => "yu", 'я' => "ya", 'ў' => "ö", 'қ' => "q", 'ғ' => "ğ", 'ҳ' => "h",
                _ when Chars.IsApostrophe(c) => T.ToString(),
                _ => c.ToString(),
            };
            u.Add(new(i, r));
            prev = c;
        }
        return u;
    }

    // ---------------- Kanonik → yangi lotin ----------------

    public static string CanonToNew(string canon, ConvertOptions o)
    {
        var sb = new StringBuilder(canon.Length);
        for (int i = 0; i < canon.Length; i++)
        {
            char c = canon[i];
            if (c == T)
            {
                char p = i > 0 ? char.ToLowerInvariant(canon[i - 1]) : '\0';
                char n = i + 1 < canon.Length ? char.ToLowerInvariant(canon[i + 1]) : '\0';
                if (p == 'ö' && !o.KeepTutuqAfterO) continue;
                if (p == 's' && n == 'h' && !o.KeepSTutuqH) continue;
                sb.Append(o.TutuqChar);
                continue;
            }
            sb.Append(c);
        }
        return sb.ToString();
    }

    // ---------------- Kanonik → eski lotin ----------------

    public static string CanonToOld(string canon, ConvertOptions o) => Casing.Apply(canon, w =>
    {
        var u = new List<Unit>(w.Length + 4);
        for (int i = 0; i < w.Length; i++)
        {
            char c = w[i];
            char n = i + 1 < w.Length ? w[i + 1] : '\0';
            string r = c switch
            {
                'ö' => "o" + o.OkinaChar,
                'ğ' => "g" + o.OkinaChar,
                'ş' => "sh",
                'ç' => "ch",
                T => o.TutuqChar.ToString(),
                's' when n == 'h' => "s" + o.TutuqChar,
                _ => c.ToString(),
            };
            u.Add(new(i, r));
        }
        return u;
    });

    // ---------------- Kanonik → kirill ----------------

    public static string CanonToCyrillic(string canon, ConvertOptions o) => Casing.Apply(canon, w =>
    {
        var u = new List<Unit>(w.Length);
        int start = 0;
        char prev = '\0';
        if (Lexicon.TryMatch(w, Lexicon.LatToCyr.Select(e => (e.Lat, e.Cyr)), Lexicon.LatAffixes, out var key, out var val))
        {
            if (key.Length < w.Length && val.EndsWith('ь')) val = val[..^1];
            u.Add(new(0, val));
            start = key.Length;
            prev = key[^1];
        }

        for (int i = start; i < w.Length; i++)
        {
            char c = w[i];
            char n = i + 1 < w.Length ? w[i + 1] : '\0';
            bool atStart = i == 0;
            string rest = w[i..];

            if (c == 'y' && n is 'o' or 'u' or 'a' or 'e')
            {
                u.Add(new(i, n switch { 'o' => "ё", 'u' => "ю", 'a' => "я", _ => "е" }));
                prev = n; i++;
                continue;
            }
            if (c == 't' && n == 's' && (rest.StartsWith("tsiya", StringComparison.Ordinal) || rest.StartsWith("tsion", StringComparison.Ordinal)))
            {
                u.Add(new(i, "ц"));
                prev = 's'; i++;
                continue;
            }
            if (c == 'ş' && n == 'ç')
            {
                u.Add(new(i, "щ"));
                prev = 'ç'; i++;
                continue;
            }
            string r = c switch
            {
                'a' => "а", 'b' => "б", 'd' => "д", 'e' => atStart || Chars.IsLatVowel(prev) ? "э" : "е",
                'f' => "ф", 'g' => "г", 'h' => "ҳ", 'i' => "и", 'j' => "ж", 'k' => "к", 'l' => "л", 'm' => "м",
                'n' => "н", 'o' => "о", 'p' => "п", 'q' => "қ", 'r' => "р", 's' => "с", 't' => "т", 'u' => "у",
                'v' => "в", 'x' => "х", 'y' => "й", 'z' => "з", 'ö' => "ў", 'ğ' => "ғ", 'ş' => "ш", 'ç' => "ч",
                T => "ъ",
                _ => c.ToString(),
            };
            u.Add(new(i, r));
            prev = c;
        }
        return u;
    });
}
