using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace OchiqAlifbo.Core;

/// <summary>Windows "HTML Format" buferidagi matnni o'giradi (teglarga tegmaydi).</summary>
public static partial class HtmlClipboard
{
    [GeneratedRegex(@"<(script|style)\b[\s\S]*?</\1\s*>|<!--[\s\S]*?-->|<[^>]+>", RegexOptions.IgnoreCase)]
    private static partial Regex TagRegex();

    /// <summary>Oddiy HTML matndagi teglardan tashqaridagi matnni o'giradi.</summary>
    public static string ConvertHtml(string html, Script target, ConvertOptions? options = null)
    {
        var sb = new StringBuilder(html.Length + 64);
        int pos = 0;
        foreach (Match m in TagRegex().Matches(html))
        {
            sb.Append(ConvertText(html[pos..m.Index], target, options));
            sb.Append(m.Value);
            pos = m.Index + m.Length;
        }
        sb.Append(ConvertText(html[pos..], target, options));
        return sb.ToString();
    }

    static string ConvertText(string encoded, Script target, ConvertOptions? o)
    {
        if (encoded.Length == 0) return encoded;
        var decoded = WebUtility.HtmlDecode(encoded);
        var converted = Converter.Convert(decoded, target, o).Text;
        if (converted == decoded) return encoded;
        return converted.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\u00A0", "&nbsp;");
    }

    /// <summary>CF_HTML (sarlavhali) ma'lumotni o'giradi va baytlar o'rnini qayta hisoblaydi.</summary>
    public static string ConvertClipboardHtml(string cfHtml, Script target, ConvertOptions? options = null)
    {
        int htmlStart = cfHtml.IndexOf('<');
        if (htmlStart < 0) return cfHtml;
        var body = cfHtml[htmlStart..];
        return Build(ConvertHtml(body, target, options));
    }

    /// <summary>HTML'dan CF_HTML sarlavhali satr yasaydi.</summary>
    public static string Build(string html)
    {
        const string startFrag = "<!--StartFragment-->";
        const string endFrag = "<!--EndFragment-->";
        if (!html.Contains(startFrag, StringComparison.OrdinalIgnoreCase))
        {
            if (!html.Contains("<html", StringComparison.OrdinalIgnoreCase))
                html = "<html><body>" + startFrag + html + endFrag + "</body></html>";
        }

        const string headerFmt = "Version:0.9\r\nStartHTML:{0:D10}\r\nEndHTML:{1:D10}\r\nStartFragment:{2:D10}\r\nEndFragment:{3:D10}\r\n";
        int headerLen = Encoding.UTF8.GetByteCount(string.Format(headerFmt, 0, 0, 0, 0));
        int sf = html.IndexOf(startFrag, StringComparison.OrdinalIgnoreCase);
        int ef = html.IndexOf(endFrag, StringComparison.OrdinalIgnoreCase);
        int startFragByte = sf >= 0 ? headerLen + Encoding.UTF8.GetByteCount(html[..(sf + startFrag.Length)]) : headerLen;
        int endFragByte = ef >= 0 ? headerLen + Encoding.UTF8.GetByteCount(html[..ef]) : headerLen + Encoding.UTF8.GetByteCount(html);
        int endHtml = headerLen + Encoding.UTF8.GetByteCount(html);
        return string.Format(headerFmt, headerLen, endHtml, startFragByte, endFragByte) + html;
    }
}
