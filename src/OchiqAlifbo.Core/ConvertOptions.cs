namespace OchiqAlifbo.Core;

public sealed class ConvertOptions
{
    /// <summary>Eski lotinda oʻ / gʻ uchun belgi. Rasmiysi: ʻ (U+02BB).</summary>
    public char OkinaChar { get; set; } = '\u02BB';

    /// <summary>Tutuq belgisi (ayirish belgisi). Rasmiysi: ʼ (U+02BC).</summary>
    public char TutuqChar { get; set; } = '\u02BC';

    /// <summary>Yangi alifboda ö dan keyingi tutuqni saqlash (moʻʼtabar → möʼtabar). Odatda tushiriladi: mötabar.</summary>
    public bool KeepTutuqAfterO { get; set; }

    /// <summary>Yangi alifboda s'h ni saqlash (Is'hoq → Is'hoq). Odatda: Ishoq, chunki sh endi ş emas.</summary>
    public bool KeepSTutuqH { get; set; }

    /// <summary>Kirilldan lotinga: сентябрь → sentabr, октябрь → oktabr (rasmiy imlo).</summary>
    public bool OfficialMonths { get; set; } = true;

    /// <summary>#heshteglarni ham o'girish.</summary>
    public bool ConvertHashtags { get; set; }

    /// <summary>`kod` ichidagi matnga tegmaslik.</summary>
    public bool SkipBacktickCode { get; set; } = true;

    /// <summary>So'z oxiridagi ' yopuvchi qo'shtirnoq bo'lishi mumkinligini hisobga olish ('tog' → 'tog').</summary>
    public bool QuoteHeuristic { get; set; } = true;

    /// <summary>camelCase / iPhone kabi so'zlarga tegmaslik.</summary>
    public bool SkipCamelCase { get; set; } = true;

    /// <summary>2021-yilgi loyiha harflarini (ó, ǵ) ham yangi harflarga keltirish.</summary>
    public bool NormalizeDraftLetters { get; set; } = true;

    /// <summary>Kirill matn ruscha bo'lsa, unga tegmaslik.</summary>
    public bool DetectRussian { get; set; } = true;

    /// <summary>Inglizcha so'z va gaplarga tegmaslik (shop, shopping, check…).</summary>
    public bool SkipEnglish { get; set; } = true;

    /// <summary>Hech qachon o'girilmaydigan so'zlar (kichik harfda).</summary>
    public ISet<string>? IgnoreWords { get; set; }

    /// <summary>Bir martada o'giriladigan eng ko'p belgi soni (0 = cheklovsiz).</summary>
    public int MaxInput { get; set; } = 2_000_000;

    public static ConvertOptions Default => new();

    public ConvertOptions Clone() => (ConvertOptions)MemberwiseClone();
}
