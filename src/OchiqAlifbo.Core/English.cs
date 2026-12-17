namespace OchiqAlifbo.Core;

/// <summary>
/// Inglizcha so'zlarni tanish: shop, shopping, chat, check kabi so'zlar o'zbekcha sh/ch qoidasi bilan
/// buzilmasligi uchun. Faqat sh/ch/o'/g' bor so'zlar muhim — qolganlari baribir o'zgarmaydi.
/// </summary>
public static class English
{
    /// <summary>sh/ch bor ko'p ishlatiladigan inglizcha so'zlar (asosiy shakli).</summary>
    static readonly HashSet<string> Words = new(StringComparer.Ordinal)
    {
        // sh
        "shop", "shopping", "ship", "shipping", "share", "shared", "show", "shows", "showroom", "short", "shorts", "shot",
        "shoot", "shooting", "shoe", "shoes", "shirt", "shell", "shift", "shine", "shiny", "shock", "should", "shoulder",
        "shout", "shower", "shut", "shutdown", "shy", "she", "sheet", "shelf", "shield", "shape", "sharp", "sheep",
        "shadow", "shake", "shame", "shark", "shine", "shortcut", "shuffle", "shall", "shortly", "showcase",
        "fish", "fishing", "dish", "wish", "wash", "push", "rush", "brush", "crash", "cash", "flash", "fresh", "trash",
        "smash", "splash", "clash", "crush", "finish", "english", "british", "polish", "publish", "punish", "rubbish",
        "establish", "selfish", "foolish", "dash", "dashboard", "hash", "hashtag", "bash", "slash", "backslash",
        "splash", "refresh", "harsh", "marsh", "leash", "blush", "flush", "mesh", "posh", "lash", "rash", "sash",
        "shortlist", "sushi", "shampoo", "workshop", "fashion", "cushion", "friendship", "relationship", "membership",
        "leadership", "partnership", "championship", "internship", "ownership", "sponsorship", "scholarship",
        "worship", "flagship", "township", "hardship", "dealership", "citizenship", "shopify", "photoshop",
        "smartphone", "push-up", "shoutout", "shipment", "screenshot", "snapshot", "bullshit", "shit", "shitty",
        "mushroom", "washington", "ashamed", "fishes", "dishes", "wishes", "bushes", "shopper", "shopee",
        // ch
        "chat", "chatting", "chatbot", "chatgpt", "check", "checking", "checkout", "checklist", "checkbox", "checkpoint",
        "cheese", "cheap", "cheat", "chef", "chess", "chest", "chicken", "child", "children", "chill", "chip", "chips",
        "choice", "choose", "chose", "chosen", "chocolate", "church", "chart", "charts", "chance", "change", "changed",
        "changes", "changing", "channel", "channels", "chapter", "character", "charge", "charger", "charging", "charm",
        "chase", "chain", "chair", "chairman", "challenge", "champion", "chalk", "cheer", "cheers", "china",
        "chinese", "chrome", "chunk", "chuck", "chew", "chips",
        "much", "such", "each", "touch", "teach", "teacher", "reach", "beach", "peach", "search", "research", "match",
        "watch", "catch", "batch", "patch", "fetch", "sketch", "switch", "pitch", "stretch", "kitchen", "witch",
        "which", "rich", "lunch", "launch", "bunch", "punch", "crunch", "brunch", "branch", "bench", "french",
        "speech", "coach", "approach", "inch", "pinch", "church", "march", "arch", "porch", "torch", "couch",
        "pouch", "ouch", "lunchbox", "sandwich", "ostrich", "spinach", "attach", "detach", "beach", "breach",
        "preach", "roach", "poach", "reach", "speech", "screech", "starch", "parchment", "merchandise", "merchant",
        "purchase", "bachelor", "orchestra", "achieve", "achievement", "mechanic", "mechanical", "technical",
        "technology", "tech", "techno", "school", "schedule", "scheme", "chemistry", "chemical", "anchor", "echo",
        "ache", "headache", "stomach", "chaos", "chorus", "christmas", "christian", "chris", "charlie", "charles",
        "chelsea", "chicago", "michael", "rachel", "richard", "chuck", "chill", "chilling", "chilled", "nachos",
        "cappuccino", "machine", "chiffon", "chauffeur", "chef", "chic", "brochure", "parachute", "moustache",
        "cliche", "chandelier", "champagne", "chalet", "chute", "chiller", "challenger", "anarchy", "archive",
        "architect", "architecture", "psychology", "psycho", "psychic", "chrysler", "chevrolet", "porsche",
        "kinda", "gotcha", "ketchup", "matcha", "chill", "crutch", "clutch", "dutch", "hutch", "scratch", "stitch",
        "glitch", "itch", "ditch", "hitch", "notch", "botch", "latch", "hatch", "thatch", "snatch", "dispatch",
        "watching", "watched", "matched", "matches", "teaches", "touches", "searches", "chooses",
    };

    /// <summary>
    /// Inglizcha gapni bildiruvchi qisqa so'zlar. O'zbekchada ham uchraydiganlari (it, on, in, is, men, bor, u, a…)
    /// ataylab kiritilmagan.
    /// </summary>
    static readonly HashSet<string> Stopwords = new(StringComparer.Ordinal)
    {
        "the", "and", "you", "your", "are", "for", "with", "this", "that", "have", "has", "what", "how",
        "why", "where", "when", "will", "would", "could", "should", "can", "please", "thanks", "thank", "hello",
        "hi", "yes", "not", "they", "them", "their", "there", "here", "from", "about", "just", "like", "get",
        "got", "want", "need", "know", "think", "make", "very", "some", "any", "all", "was", "were", "been",
        "being", "my", "me", "we", "our", "of", "to", "be", "do", "does", "did", "don't", "it's", "i'm", "i",
        "let's", "if", "so", "an", "by", "no", "yeah", "okay", "ok", "who", "which", "best", "cheap",
        "buy", "sale", "online", "free", "new", "good", "great", "love", "go", "going", "see", "look",
    };

    /// <summary>So'z inglizcha ekani aniq bo'lsa — true.</summary>
    public static bool IsEnglishWord(string word)
    {
        var w = Clean(word);
        if (w.Length < 2) return false;
        if (Words.Contains(w)) return true;
        foreach (var stem in Stems(w))
            if (Words.Contains(stem)) return true;
        return LooksEnglishByShape(w);
    }

    /// <summary>So'z inglizcha gapga ishora qiladimi (the, and, you, for…).</summary>
    public static bool IsEnglishStopword(string word) => Stopwords.Contains(Clean(word));

    /// <summary>Matnda (bir qatorda) inglizcha so'zlar ko'pmi.</summary>
    public static bool IsEnglishText(IReadOnlyList<string> words)
    {
        int en = 0, total = 0;
        foreach (var w in words)
        {
            if (w.Length == 0) continue;
            total++;
            if (IsEnglishStopword(w)) en++; // faqat yordamchi so'zlar: "shop shahar" inglizcha gap emas
        }
        return en >= 2 && en * 5 >= total * 2; // kamida 2 ta va 40% dan ko'p
    }

    static string Clean(string word)
    {
        var a = new System.Text.StringBuilder(word.Length);
        foreach (var c in word)
            a.Append(Chars.IsApostrophe(c) ? '\'' : char.ToLowerInvariant(c));
        return a.ToString();
    }

    /// <summary>shopping → shopp → shop; shops → shop; changed → change.</summary>
    static IEnumerable<string> Stems(string w)
    {
        foreach (var suf in new[] { "ing", "ed", "er", "ers", "es", "s", "ly", "'s", "y" })
        {
            if (w.Length <= suf.Length + 1 || !w.EndsWith(suf, StringComparison.Ordinal)) continue;
            var stem = w[..^suf.Length];
            yield return stem;
            yield return stem + "e"; // chang(ed) → change
            if (stem.Length >= 3 && stem[^1] == stem[^2]) yield return stem[..^1]; // shopp → shop
        }
    }

    /// <summary>O'zbekchada deyarli uchramaydigan harf birikmalari (sh/ch bilan birga).</summary>
    static bool LooksEnglishByShape(string w)
    {
        if (!w.Contains("sh") && !w.Contains("ch")) return false;
        if (w.EndsWith("tch") || w.EndsWith("tches") || w.EndsWith("tching") || w.EndsWith("tched")) return true;
        foreach (var p in new[] { "ee", "oo", "ck", "th", "ph", "chr", "sch" })
            if (w.Contains(p)) return true;
        return false;
    }
}
