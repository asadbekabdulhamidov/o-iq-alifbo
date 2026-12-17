namespace OchiqAlifbo.Core;

/// <summary>Umumiy qoidaga bo'ysunmaydigan so'zlar (asosan ruscha o'zlashmalar).</summary>
internal static class Lexicon
{
    // Kanonik lotin (ö ğ ş ç) → kirill.
    public static readonly (string Lat, string Cyr)[] LatToCyr =
    {
        ("yanvar", "январь"), ("fevral", "февраль"), ("aprel", "апрель"), ("iyun", "июнь"), ("iyul", "июль"),
        ("sentabr", "сентябрь"), ("sentyabr", "сентябрь"), ("oktabr", "октябрь"), ("oktyabr", "октябрь"),
        ("noyabr", "ноябрь"), ("dekabr", "декабрь"),
        ("medal", "медаль"), ("rol", "роль"), ("model", "модель"), ("natalya", "наталья"), ("albom", "альбом"),
        ("palto", "пальто"), ("film", "фильм"), ("kompyuter", "компьютер"), ("poçtalyon", "почтальон"),
        ("bulyon", "бульон"), ("kalsiy", "кальций"), ("sirk", "цирк"), ("sement", "цемент"), ("sentr", "центр"),
        ("sentner", "центнер"), ("senzura", "цензура"), ("sitata", "цитата"), ("sivilizatsiya", "цивилизация"),
        ("sikl", "цикл"), ("silindr", "цилиндр"), ("sitrus", "цитрус"), ("konsert", "концерт"), ("aksent", "акцент"),
        ("stansiya", "станция"), ("instansiya", "инстанция"), ("distansiya", "дистанция"), ("fransiya", "франция"),
        ("abzas", "абзац"), ("pitsa", "пицца"), ("litsey", "лицей"), ("dotsent", "доцент"), ("protsent", "процент"),
        ("obyekt", "объект"), ("subyekt", "субъект"), ("inyeksiya", "инъекция"), ("syezd", "съезд"),
        ("adyutant", "адъютант"), ("mötabar", "мўътабар"), ("mötadil", "мўътадил"), ("möjiza", "мўъжиза"),
        ("mötarif", "мўътариф"), ("aksiya", "акция"), ("seh", "цех"),
    };

    // Kirill → kanonik lotin (faqat umumiy qoida xato beradigan so'zlar).
    public static readonly (string Cyr, string Lat)[] CyrToLat =
    {
        ("абзац", "abzas"), ("пицца", "pitsa"), ("акция", "aksiya"), ("цех", "seh"),
    };

    public static readonly string[] LatAffixes =
    {
        "lar", "ga", "ka", "qa", "da", "ta", "dan", "tan", "ni", "ning", "i", "im", "ing", "si", "lik", "li",
        "siz", "çi", "dek", "day", "ça", "mi", "ku", "u", "dir", "ya", "yu", "m", "ng", "miz", "ngiz",
    };

    public static readonly string[] CyrAffixes =
    {
        "лар", "га", "ка", "қа", "да", "та", "дан", "тан", "ни", "нинг", "и", "им", "инг", "си", "лик", "ли",
        "сиз", "чи", "дек", "дай", "ча", "ми", "ку", "у", "дир", "я", "ю", "м", "нг", "миз", "нгиз",
    };

    /// <summary>
    /// So'z boshida lug'atdagi so'z bo'lsa va qolgan qismi qo'shimcha bo'lsa, eng uzun mosini qaytaradi.
    /// </summary>
    public static bool TryMatch(string lowerWord, IEnumerable<(string Key, string Value)> entries, string[] affixes,
        out string key, out string value)
    {
        key = value = "";
        foreach (var (k, v) in entries)
        {
            if (k.Length <= key.Length || !lowerWord.StartsWith(k, StringComparison.Ordinal)) continue;
            var rest = lowerWord[k.Length..];
            if (rest.Length > 0 && !affixes.Any(a => rest.StartsWith(a, StringComparison.Ordinal))) continue;
            key = k;
            value = v;
        }
        return key.Length > 0;
    }

    // Ruscha matnni aniqlash uchun belgilar.
    public static readonly HashSet<string> RussianWords = new(StringComparer.Ordinal)
    {
        "не", "на", "что", "это", "как", "но", "по", "из", "за", "для", "был", "была", "были", "есть", "очень",
        "спасибо", "привет", "когда", "тоже", "уже", "если", "только", "все", "всё", "мне", "вы", "ты", "мы", "его",
        "её", "они", "так", "вот", "чтобы", "нет", "же", "бы", "при", "со", "от", "до", "в", "с", "к", "о",
        "и", "а", "он", "она", "я", "меня", "тебя", "здравствуйте", "пожалуйста", "можно", "надо", "где", "почему",
    };

    public static readonly string[] RussianEndings =
    {
        "ться", "ется", "ются", "ость", "ение", "ание", "ский", "ская", "ское", "ские", "ного", "ному", "ный",
        "ная", "ное", "ные", "ого", "ему", "ому", "ать", "ять", "ить", "еть", "ешь", "ает", "тся", "ая", "яя",
        "ой", "ый", "ий",
    };

    public static readonly HashSet<string> UzbekWords = new(StringComparer.Ordinal)
    {
        "ва", "бу", "билан", "учун", "ҳам", "хам", "эмас", "деб", "эди", "бор", "йўқ", "йук", "керак", "мен",
        "сен", "биз", "сиз", "нима", "қандай", "кандай", "яхши", "рахмат", "раҳмат", "салом", "ҳақида", "лекин",
        "ҳамда", "ёки", "жуда", "энди", "шу", "ҳозир", "бугун", "эртага", "қилиб", "бўлиб", "булиб", "ҳар", "хар",
        "шунинг", "менга", "сизга", "у", "бир", "ҳеч", "кейин", "олдин", "мана", "ана",
    };

    public static readonly string[] UzbekEndings =
    {
        "ларни", "ларга", "лардан", "ларда", "нинг", "лар", "дан", "ган", "моқ", "миз", "япти", "лик", "ди",
        "га", "да", "ни", "чи", "сиз", "гиз", "дир", "моқда", "япман", "дим", "ман",
    };
}
