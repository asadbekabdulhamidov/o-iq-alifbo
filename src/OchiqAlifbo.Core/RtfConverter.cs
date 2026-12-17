using System.Text;

namespace OchiqAlifbo.Core;

/// <summary>
/// RTF (Word'dan nusxalangan matn) ichidagi faqat matnni o'giradi, formatga tegmaydi.
/// </summary>
public static class RtfConverter
{
    static readonly HashSet<string> SkipDestinations = new(StringComparer.Ordinal)
    {
        "fonttbl", "colortbl", "stylesheet", "info", "pict", "object", "objdata", "themedata", "colorschememapping",
        "latentstyles", "datastore", "listtable", "listoverridetable", "rsidtbl", "generator", "xmlnstbl", "mmathPr",
        "listtext", "pntext", "pntxta", "pntxtb", "shpinst", "nonshppict", "fldinst", "bkmkstart", "bkmkend",
        "annotation", "atnid", "atnauthor", "revtbl", "filetbl", "pgdsctbl", "template", "blipuid", "datafield",
        "falt", "panose", "fname", "wgrffmtfilter", "defchp", "defpap", "pgptbl", "protusertbl", "header", "footer",
    };

    static RtfConverter()
    {
        try { Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); } catch { /* ixtiyoriy */ }
    }

    public static string Convert(string rtf, Script target, ConvertOptions? options = null)
    {
        var o = options ?? ConvertOptions.Default;
        var output = new StringBuilder(rtf.Length + 256);
        var run = new StringBuilder();
        var groups = new Stack<(bool Skip, int Uc)>();
        bool skip = false;
        int uc = 1;
        int pendingSkip = 0; // \uN dan keyin tashlab yuboriladigan zaxira belgilar
        Encoding enc = GetEncoding(1252);
        bool destNext = false;

        void Flush()
        {
            if (run.Length == 0) return;
            var converted = Converter.Convert(run.ToString(), target, o).Text;
            run.Clear();
            output.Append(Encode(converted));
        }

        int i = 0;
        while (i < rtf.Length)
        {
            char c = rtf[i];
            if (c == '{')
            {
                Flush();
                groups.Push((skip, uc));
                output.Append(c);
                i++;
                destNext = true;
                continue;
            }
            if (c == '}')
            {
                Flush();
                if (groups.Count > 0) (skip, uc) = groups.Pop();
                output.Append(c);
                i++;
                destNext = false;
                continue;
            }
            if (c == '\\')
            {
                int s = i;
                i++;
                if (i >= rtf.Length) { output.Append('\\'); break; }
                char n = rtf[i];
                if (n == '\'' && i + 2 < rtf.Length)
                {
                    // \'hh — kod sahifasidagi belgi
                    var hex = rtf.Substring(i + 1, 2);
                    i += 3;
                    if (pendingSkip > 0) { pendingSkip--; continue; }
                    if (skip) { output.Append(rtf, s, i - s); continue; }
                    if (byte.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out var b))
                        run.Append(enc.GetString(new[] { b }));
                    continue;
                }
                if (!char.IsLetter(n))
                {
                    // \\ \{ \} \~ \- \* \n va boshqalar
                    i++;
                    if (n == '*') { destNext = false; Flush(); skip = true; output.Append("\\*"); continue; }
                    if (!skip && (n == '\\' || n == '{' || n == '}')) { run.Append(n); continue; }
                    if (!skip && n == '~') { run.Append('\u00A0'); continue; }
                    Flush();
                    output.Append(rtf, s, i - s);
                    continue;
                }

                int ws = i;
                while (i < rtf.Length && char.IsLetter(rtf[i])) i++;
                string word = rtf[ws..i];
                int ps = i;
                if (i < rtf.Length && (rtf[i] == '-' || char.IsDigit(rtf[i])))
                {
                    i++;
                    while (i < rtf.Length && char.IsDigit(rtf[i])) i++;
                }
                string param = rtf[ps..i];
                bool hadSpace = i < rtf.Length && rtf[i] == ' ';
                if (hadSpace) i++;

                bool isDest = destNext;
                destNext = false;

                if (word == "u" && param.Length > 0 && !skip)
                {
                    int code = int.Parse(param);
                    if (code < 0) code += 65536;
                    run.Append((char)code);
                    pendingSkip = uc;
                    continue;
                }

                if (word == "uc" && param.Length > 0) uc = int.Parse(param);
                if (word == "ansicpg" && int.TryParse(param, out var cp)) enc = GetEncoding(cp);
                if (isDest && SkipDestinations.Contains(word)) skip = true;

                // Matn ichidagi oddiy belgilar
                if (!skip)
                {
                    string? literal = word switch
                    {
                        "tab" => "\t",
                        "lquote" => "\u2018",
                        "rquote" => "\u2019",
                        "ldblquote" => "\u201C",
                        "rdblquote" => "\u201D",
                        "emdash" => "\u2014",
                        "endash" => "\u2013",
                        _ => null,
                    };
                    if (literal != null && word is "lquote" or "rquote")
                    {
                        // apostrof so'z ichida bo'lishi mumkin (o\rquote g) — shuning uchun run'ga qo'shamiz
                        run.Append(literal);
                        continue;
                    }
                }

                Flush();
                output.Append(rtf, s, i - s);
                continue;
            }

            if (c is '\r' or '\n')
            {
                output.Append(c);
                i++;
                continue;
            }

            if (pendingSkip > 0) { pendingSkip--; i++; continue; }

            destNext = false;
            if (skip) output.Append(c);
            else run.Append(c);
            i++;
        }
        Flush();
        return output.ToString();
    }

    static Encoding GetEncoding(int cp)
    {
        try { return Encoding.GetEncoding(cp); }
        catch { return Encoding.Latin1; }
    }

    static string Encode(string text)
    {
        var sb = new StringBuilder(text.Length + 16);
        foreach (var ch in text)
        {
            switch (ch)
            {
                case '\\': sb.Append("\\\\"); break;
                case '{': sb.Append("\\{"); break;
                case '}': sb.Append("\\}"); break;
                case '\t': sb.Append("\\tab "); break;
                case '\u00A0': sb.Append("\\~"); break;
                default:
                    if (ch < 128) sb.Append(ch);
                    else sb.Append("{\\uc1\\u").Append((short)ch).Append("?}");
                    break;
            }
        }
        return sb.ToString();
    }
}
