using System.Text;

namespace OchiqAlifbo.Core;

/// <summary>
/// Yozish paytida almashtirish uchun nima qilish kerakligini hisoblaydi.
/// Platformaga bog'liq emas: Windows qismi faqat tugmalarni yuboradi.
/// </summary>
public sealed record TypingAction(int Backspaces, string Text, char? Terminator)
{
    /// <summary>Asl tugma bosilishi o'tkazib yuborilmasin (biz o'zimiz qayta yuboramiz).</summary>
    public bool SwallowKey => true;
}

public sealed class TypingEngine
{
    readonly StringBuilder _word = new();
    bool _openedByQuote;
    char _prevChar = '\0';
    (string Original, string Converted, int Prefix, char Term)? _last;
    readonly HashSet<string> _ignored = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, int> _undoCounts = new();
    readonly List<string> _recent = new(); // oxirgi so'zlar: inglizcha gapni aniqlash uchun

    /// <summary>Foydalanuvchi almashtirishni Backspace bilan bekor qildi (so'zni eslab qolish uchun).</summary>
    public event Action<string>? WordRejected;

    public ConvertOptions Options { get; set; } = new();
    public Script Target { get; set; } = Script.NewLatin;

    /// <summary>Hozir yozilayotgan so'z.</summary>
    public string CurrentWord => _word.ToString();

    public void Reset()
    {
        _word.Clear();
        _openedByQuote = false;
        _prevChar = '\0';
        _last = null;
        _recent.Clear();
    }

    /// <summary>Foydalanuvchi bitta belgi yozdi.</summary>
    public TypingAction? OnChar(char c)
    {
        if (IsWordChar(c))
        {
            _last = null;
            if (_word.Length == 0 && Chars.IsApostrophe(c))
            {
                _openedByQuote = true;
                _prevChar = c;
                return null;
            }
            if (_word.Length == 0) _openedByQuote = Chars.IsApostrophe(_prevChar);
            _word.Append(c);
            _prevChar = c;
            return null;
        }

        // So'z tugadi.
        var action = Finish(c);
        _prevChar = c;
        return action;
    }

    /// <summary>Backspace bosildi. Almashtirishdan keyin darhol bosilsa — asl holiga qaytaradi.</summary>
    public TypingAction? OnBackspace()
    {
        if (_last is { } l)
        {
            _last = null;
            // Bir marta qaytarish ko'pincha xato tuzatish (bo'shliqni o'chirish) bo'ladi — faqat shu safar qaytaramiz.
            // Shu so'zni ikkinchi marta qaytarsa — demak, uni o'girmaslik kerak: eslab qolamiz.
            var key = l.Original.ToLowerInvariant();
            _undoCounts[key] = _undoCounts.GetValueOrDefault(key) + 1;
            if (_undoCounts[key] >= 2)
            {
                _ignored.Add(l.Original);
                WordRejected?.Invoke(l.Original);
            }
            _word.Clear();
            int back = l.Converted.Length - l.Prefix + 1;
            return new TypingAction(back, l.Original[l.Prefix..], l.Term);
        }
        if (_word.Length > 0) _word.Length--;
        _prevChar = _word.Length > 0 ? _word[^1] : '\0';
        return null;
    }

    /// <summary>Kursordan oldingi so'zni (masalan Ctrl+Shift+Y bosilganda) o'girish uchun.</summary>
    public string ConvertWordNow(string word) => Converter.ConvertWord(word, Target, Options);

    static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_' || Chars.IsApostrophe(c);

    TypingAction? Finish(char term)
    {
        var raw = _word.ToString();
        _word.Clear();
        _last = null;
        if (raw.Length == 0) return null;

        // Inglizcha gap yozilayotgan bo'lsa (oxirgi so'zlarning ko'pi inglizcha) — tegmaymiz.
        bool englishContext = false;
        if (Options.SkipEnglish)
        {
            _recent.Add(raw);
            if (_recent.Count > 5) _recent.RemoveAt(0);
            englishContext = English.IsEnglishText(_recent);
        }
        if (term is '.' or '!' or '?' or '\r') _recent.Clear(); // yangi gap
        if (englishContext) return null;

        // Faqat lotincha yozilganini o'giramiz: kirillcha (ruscha) yozuvga tegmaymiz.
        foreach (var ch in raw)
            if (Chars.IsCyrillic(ch)) return null;
        if (_ignored.Contains(raw)) return null;

        // Oxiridagi apostroflarni ajratib olamiz: Converter o'zi qaror qiladi (tog' yoki 'qo'shtirnoq').
        var context = (_openedByQuote ? "'" : "") + raw;
        var converted = Converter.Convert(context, Target, Options).Text;
        if (_openedByQuote) converted = converted[1..];
        if (converted == raw) return null;

        int prefix = 0;
        while (prefix < raw.Length && prefix < converted.Length && raw[prefix] == converted[prefix]) prefix++;

        _last = (raw, converted, prefix, term);
        return new TypingAction(raw.Length - prefix, converted[prefix..], term);
    }
}
