using OchiqAlifbo.Core;
using Xunit;

namespace OchiqAlifbo.Core.Tests;

public class TypingEngineTests
{
    static (string screen, TypingEngine engine) Type(string keys, TypingEngine? e = null)
    {
        e ??= new TypingEngine();
        var screen = new System.Text.StringBuilder();
        foreach (var k in keys)
        {
            TypingAction? a = k == '\b' ? e.OnBackspace() : e.OnChar(k);
            if (a == null)
            {
                if (k == '\b') { if (screen.Length > 0) screen.Length--; }
                else screen.Append(k);
                continue;
            }
            screen.Length -= Math.Min(a.Backspaces, screen.Length);
            screen.Append(a.Text);
            if (a.Terminator is { } t) screen.Append(t);
        }
        return (screen.ToString(), e);
    }

    [Fact]
    public void Converts_When_Word_Ends()
    {
        Assert.Equal("Salom dösim, çoy içamizmi? ", Type("Salom do'sim, choy ichamizmi? ").screen);
    }

    [Fact]
    public void Minimal_Backspaces()
    {
        var e = new TypingEngine();
        foreach (var c in "kitoblarimiz") e.OnChar(c);
        Assert.Null(e.OnChar(' '));
        foreach (var c in "shahar") e.OnChar(c);
        var a = e.OnChar(' ')!;
        Assert.Equal(6, a.Backspaces);
        Assert.Equal("şahar", a.Text);
    }

    [Fact]
    public void Backspace_Right_After_Undoes()
    {
        var (screen, e) = Type("Shoxrux \b");
        Assert.Equal("Shoxrux ", screen);
        // bir marta qaytarish — faqat shu safar; keyingisi yana o'giriladi
        Assert.Equal("Şoxrux ", Type("Shoxrux ", e).screen);
        // ikkinchi marta qaytarsa — eslab qolinadi, keyin o'girilmaydi
        Assert.Equal("Shoxrux ", Type("Shoxrux \b", e).screen);
        Assert.Equal("Shoxrux ", Type("Shoxrux ", e).screen);
    }

    [Fact]
    public void Cyrillic_Typing_Not_Touched() => Assert.Equal("шаҳар ", Type("шаҳар ").screen);

    [Fact]
    public void Backspace_Edits_Buffer() => Assert.Equal("şahar ", Type("shaxx\b\bhar ").screen);
}

public class FormatTests
{
    [Fact]
    public void Rtf_Text_Converted_Format_Kept()
    {
        var rtf = @"{\rtf1\ansi\ansicpg1252{\fonttbl{\f0 Calibri;}}\f0 {\b Shahar} va o\rquote zbek\par}";
        var outRtf = RtfConverter.Convert(rtf, Script.NewLatin);
        Assert.Contains(@"{\fonttbl{\f0 Calibri;}}", outRtf);
        Assert.Contains(@"{\b {\uc1\u350?}ahar}", outRtf);
        Assert.Contains(@"{\uc1\u246?}zbek", outRtf);
    }

    [Fact]
    public void Rtf_Unicode_Cyrillic()
    {
        var rtf = @"{\rtf1\uc1 \u1096?\u1072?\u1203?\u1072?\u1088?}";
        var outRtf = RtfConverter.Convert(rtf, Script.NewLatin);
        Assert.Contains(@"{\uc1\u351?}ahar", outRtf);
    }

    [Fact]
    public void Html_Tags_Kept()
    {
        var html = "<p class=\"shahar\"><b>Shahar</b> &amp; choy</p>";
        Assert.Equal("<p class=\"shahar\"><b>Şahar</b> &amp; çoy</p>", HtmlClipboard.ConvertHtml(html, Script.NewLatin));
    }

    [Fact]
    public void CfHtml_Offsets()
    {
        var cf = HtmlClipboard.Build("<html><body><!--StartFragment--><b>Şahar</b><!--EndFragment--></body></html>");
        var bytes = System.Text.Encoding.UTF8.GetBytes(cf);
        int Get(string k)
        {
            var i = cf.IndexOf(k + ":", StringComparison.Ordinal) + k.Length + 1;
            return int.Parse(cf.Substring(i, 10));
        }
        var frag = System.Text.Encoding.UTF8.GetString(bytes, Get("StartFragment"), Get("EndFragment") - Get("StartFragment"));
        Assert.Equal("<b>Şahar</b>", frag);
    }

    [Fact]
    public void GoogleDocs_Markers_Removed_So_Converted_Text_Is_Pasted()
    {
        var docs = "<html><body><!--StartFragment--><meta charset=\"utf-8\"><b style=\"font-weight:normal;\" id=\"docs-internal-guid-1a2b3c\"><span style=\"font-size:11pt\">salom shahar</span></b><!--EndFragment--></body></html>";
        var cf = HtmlClipboard.ConvertClipboardHtml(HtmlClipboard.Build(docs), Script.Cyrillic);
        Assert.DoesNotContain("docs-internal-guid", cf);
        Assert.Contains("салом шаҳар", cf);
        Assert.Contains("style=\"font-weight:normal;\"", cf);

        var sheets = "<google-sheets-html-origin><table><tr><td data-sheets-value=\"{&quot;1&quot;:2,&quot;2&quot;:&quot;choy&quot;}\" style=\"x\">choy</td></tr></table></google-sheets-html-origin>";
        var s = HtmlClipboard.StripAppMarkers(HtmlClipboard.ConvertHtml(sheets, Script.Cyrillic));
        Assert.Equal("<table><tr><td style=\"x\">чой</td></tr></table>", s);
    }
}
