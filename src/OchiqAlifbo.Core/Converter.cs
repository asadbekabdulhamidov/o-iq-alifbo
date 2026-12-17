using System.Text;
using System.Text.RegularExpressions;

namespace OchiqAlifbo.Core;

/// <summary>Matnni yangi lotin, eski lotin yoki kirill yozuviga o'giradi.</summary>
public static partial class Converter
{
    public static ConvertResult Convert(string text, Script target, ConvertOptions? options = null)
    {
        var o = options ?? ConvertOptions.Default;
        bool truncated = false;
        if (o.MaxInput > 0 && text.Length > o.MaxInput)
        {
            text = text[..o.MaxInput];
            truncated = true;
        }

        var protectedMask = ProtectedSpans(text, o);
        var russianLines = target != Script.Cyrillic && o.DetectRussian ? RussianLineMask(text) : null;
        var englishLines = o.SkipEnglish ? EnglishLineMask(text) : null;

        var sb = new StringBuilder(text.Length + text.Length / 8);
        int i = 0;
        while (i < text.Length)
        {
            if (protectedMask[i] || !IsWordStart(text[i]))
            {
                sb.Append(text[i]);
                i++;
                continue;
            }

            int end = WordEnd(text, i, protectedMask, o);
            var word = text[i..end];
            bool russian = russianLines != null && russianLines[i];
            bool english = englishLines != null && englishLines[i];
            sb.Append(english && !HasCyrillic(word) ? word : ConvertWord(word, target, o, russian));
            i = end;
        }

        var result = sb.ToString();
        return new ConvertResult(result, target, !string.Equals(result, text, StringComparison.Ordinal), truncated);
    }

    /// <summary>Faqat matnni qaytaradi.</summary>
    public static string ToScript(string text, Script target, ConvertOptions? options = null) =>
        Convert(text, target, options).Text;

    static bool IsWordStart(char c) => char.IsLetterOrDigit(c) || c == '_';

    static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_' || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark;

    static int WordEnd(string t, int start, bool[] mask, ConvertOptions o)
    {
        int j = start;
        while (j < t.Length && !mask[j])
        {
            char c = t[j];
            if (IsWordChar(c)) { j++; continue; }
            if (Chars.IsApostrophe(c) && j > start && (char.IsLetter(t[j - 1]) || (Chars.IsApostrophe(t[j - 1]) && j + 1 < t.Length && char.IsLetter(t[j + 1]))))
            {
                bool nextIsLetter = j + 1 < t.Length && char.IsLetter(t[j + 1]) && !mask[j + 1];
                if (nextIsLetter) { j++; continue; }

                // So'z oxirida: faqat o' / g' bo'lsa (tog', bog') — so'zga qo'shamiz.
                char p = char.ToLowerInvariant(t[j - 1]);
                if (p is 'o' or 'g')
                {
                    bool openedByQuote = start > 0 && (Chars.IsApostrophe(t[start - 1]));
                    if (o.QuoteHeuristic && openedByQuote) break;
                    j++;
                    continue;
                }
                break;
            }
            break;
        }
        return j;
    }

    /// <summary>Bitta so'zni o'giradi (atrofidagi kontekstsiz).</summary>
    public static string ConvertWord(string word, Script target, ConvertOptions? options = null, bool russianContext = false)
    {
        var o = options ?? ConvertOptions.Default;
        if (word.Length == 0) return word;

        foreach (var c in word)
            if (char.IsDigit(c) || c == '_') return word;

        if (o.SkipCamelCase && IsCamelCase(word)) return word;
        if (o.IgnoreWords is { Count: > 0 } ign && ign.Contains(Chars.Lower(word))) return word;

        bool cyr = false;
        foreach (var c in word)
            if (Chars.IsCyrillic(c)) { cyr = true; break; }

        if (cyr)
        {
            if (target == Script.Cyrillic || russianContext) return word;
            var canon = Transliterator.CyrillicToCanon(word, o);
            return target == Script.NewLatin ? Transliterator.CanonToNew(canon, o) : Transliterator.CanonToOld(canon, o);
        }

        if (!LooksUzbekLatin(word)) return word;
        if (o.SkipEnglish && English.IsEnglishWord(word)) return word;

        var c2 = Transliterator.LatinToCanon(word, o);
        return target switch
        {
            Script.NewLatin => Transliterator.CanonToNew(c2, o),
            Script.OldLatin => Transliterator.CanonToOld(c2, o),
            _ => IsRomanNumeral(word) || ContainsForeign(c2) ? word : Transliterator.CanonToCyrillic(c2, o),
        };
    }

    static bool LooksUzbekLatin(string w)
    {
        var lower = Chars.Lower(w);
        for (int i = 0; i < lower.Length; i++)
        {
            char c = lower[i];
            if (Chars.ForeignLatin.IndexOf(c) >= 0) return false;
            if (c == 'w') return false;
            if (c == 'c' && (i + 1 >= lower.Length || (lower[i + 1] != 'h' && lower[i + 1] != '\u0327'))) return false;
        }
        return true;
    }

    static bool ContainsForeign(string canon)
    {
        foreach (var c in Chars.Lower(canon))
            if (c is 'c' or 'w') return true;
        return false;
    }

    static bool IsRomanNumeral(string w)
    {
        foreach (var c in w)
            if ("IVXLCDM".IndexOf(c) < 0) return false;
        return true;
    }

    /// <summary>iPhone, YouTube, camelCase — lekin AQSh, MChJ emas.</summary>
    static bool IsCamelCase(string w)
    {
        if (w.Length >= 2 && char.IsLower(w[0]) && char.IsUpper(w[1])) return true;
        int lowerRun = 0;
        foreach (var c in w)
        {
            if (char.IsLower(c)) lowerRun++;
            else if (char.IsUpper(c))
            {
                if (lowerRun >= 2) return true;
                lowerRun = 0;
            }
        }
        return false;
    }

    // -------- Himoyalangan joylar: havolalar, e-pochta, @username, #teg, `kod` --------

    [GeneratedRegex(@"(?:https?|ftp|tg)://\S+|www\.\S+|\b[\w.-]+\.(?:uz|com|ru|org|net|io|me|info|online|site|store|shop|link|news|app|dev|edu|gov)\b(?:/\S*)?", RegexOptions.IgnoreCase)]
    private static partial Regex UrlRegex();

    [GeneratedRegex(@"[\w.%+-]+@[\w-]+(?:\.[\w-]+)+")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?<![\w@])@\w+")]
    private static partial Regex MentionRegex();

    [GeneratedRegex(@"(?<![\w#&])#\w+")]
    private static partial Regex HashtagRegex();

    [GeneratedRegex(@"```[\s\S]*?```|`[^`\n]*`")]
    private static partial Regex CodeRegex();

    static bool[] ProtectedSpans(string text, ConvertOptions o)
    {
        var mask = new bool[text.Length];
        void Mark(Regex r)
        {
            foreach (Match m in r.Matches(text))
                for (int k = m.Index; k < m.Index + m.Length; k++) mask[k] = true;
        }
        Mark(UrlRegex());
        Mark(EmailRegex());
        Mark(MentionRegex());
        if (!o.ConvertHashtags) Mark(HashtagRegex());
        if (o.SkipBacktickCode) Mark(CodeRegex());
        return mask;
    }

    static bool HasCyrillic(string w)
    {
        foreach (var c in w) if (Chars.IsCyrillic(c)) return true;
        return false;
    }

    // -------- Inglizcha qatorlarni aniqlash --------

    static bool[]? EnglishLineMask(string text)
    {
        bool[]? mask = null;
        int lineStart = 0;
        for (int k = 0; k <= text.Length; k++)
        {
            if (k < text.Length && text[k] != '\n') continue;
            if (English.IsEnglishText(SplitWords(text, lineStart, k)))
            {
                mask ??= new bool[text.Length];
                for (int m = lineStart; m < k; m++) mask[m] = true;
            }
            lineStart = k + 1;
        }
        return mask;
    }

    static List<string> SplitWords(string t, int from, int to)
    {
        var list = new List<string>();
        int i = from;
        while (i < to)
        {
            while (i < to && !char.IsLetter(t[i])) i++;
            int s = i;
            while (i < to && (char.IsLetter(t[i]) || (Chars.IsApostrophe(t[i]) && i + 1 < to && char.IsLetter(t[i + 1])))) i++;
            if (i > s) list.Add(t[s..i]);
        }
        return list;
    }

    // -------- Ruscha matnni aniqlash (har bir qator bo'yicha) --------

    static bool[]? RussianLineMask(string text)
    {
        bool any = false;
        foreach (var c in text) if (Chars.IsCyrillic(c)) { any = true; break; }
        if (!any) return null;

        var mask = new bool[text.Length];
        int lineStart = 0;
        for (int k = 0; k <= text.Length; k++)
        {
            if (k < text.Length && text[k] != '\n') continue;
            var line = text[lineStart..k];
            if (IsRussian(line))
                for (int m = lineStart; m < k; m++) mask[m] = true;
            lineStart = k + 1;
        }
        return mask;
    }

    /// <summary>Kirill matn ruscha ekanini taxminlaydi.</summary>
    public static bool IsRussian(string text)
    {
        int ru = 0, uz = 0;
        var word = new StringBuilder();
        void Score()
        {
            if (word.Length == 0) return;
            var w = word.ToString();
            word.Clear();
            if (w.IndexOfAny(new[] { 'ў', 'қ', 'ғ', 'ҳ' }) >= 0) { uz += 3; return; }
            if (w.IndexOfAny(new[] { 'ы', 'щ' }) >= 0) ru += 2;
            if (Lexicon.RussianWords.Contains(w)) ru += 2;
            else if (Lexicon.UzbekWords.Contains(w)) uz += 2;
            else
            {
                if (w.Length > 4 && Lexicon.RussianEndings.Any(e => w.EndsWith(e, StringComparison.Ordinal))) ru++;
                if (w.Length > 3 && Lexicon.UzbekEndings.Any(e => w.EndsWith(e, StringComparison.Ordinal))) uz++;
            }
        }
        foreach (var ch in text)
        {
            char c = char.ToLowerInvariant(ch);
            if (Chars.IsCyrillic(c)) word.Append(c);
            else Score();
        }
        Score();
        return ru > uz;
    }
}
