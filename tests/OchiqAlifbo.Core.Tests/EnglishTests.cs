using OchiqAlifbo.Core;
using Xunit;

namespace OchiqAlifbo.Core.Tests;

public class EnglishTests
{
    static string New(string s, ConvertOptions? o = null) => Converter.ToScript(s, Script.NewLatin, o);

    static string Type(string keys, TypingEngine? e = null)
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
        return screen.ToString();
    }

    [Theory]
    [InlineData("shop", "shop")]
    [InlineData("shopping", "shopping")]
    [InlineData("Shopping", "Shopping")]
    [InlineData("shops", "shops")]
    [InlineData("check", "check")]
    [InlineData("chat", "chat")]
    [InlineData("changed", "changed")]
    [InlineData("watch", "watch")]
    [InlineData("teacher", "teacher")]
    [InlineData("English", "English")]
    [InlineData("screenshot", "screenshot")]
    public void English_Words_Stay(string input, string expected) => Assert.Equal(expected, New(input));

    [Theory]
    [InlineData("shahar", "şahar")]
    [InlineData("choy", "çoy")]
    [InlineData("chop", "çop")]
    [InlineData("chin", "çin")]
    [InlineData("ishchi", "işçi")]
    [InlineData("kelish", "keliş")]
    [InlineData("choying", "çoying")]
    [InlineData("bosh", "boş")]
    public void Uzbek_Words_Still_Convert(string input, string expected) => Assert.Equal(expected, New(input));

    [Fact]
    public void Mixed_Sentence()
    {
        Assert.Equal("Bugun shop ga bordim, şahar katta", New("Bugun shop ga bordim, shahar katta"));
    }

    [Fact]
    public void English_Line_Untouched()
    {
        Assert.Equal("I need to finish this shit for you", New("I need to finish this shit for you"));
        Assert.Equal("I wish you\nŞahar çiroyli", New("I wish you\nShahar chiroyli"));
    }

    [Fact]
    public void Ignore_Words_Option()
    {
        var o = new ConvertOptions { IgnoreWords = new HashSet<string> { "shoxrux" } };
        Assert.Equal("Shoxrux şahar", New("Shoxrux shahar", o));
    }

    [Fact]
    public void Typing_English_Words_Not_Replaced()
    {
        Assert.Equal("shop shopping check şahar ", Type("shop shopping check shahar "));
    }

    [Fact]
    public void Typing_English_Sentence_Context()
    {
        Assert.Equal("what do you think about Tashkent? ", Type("what do you think about Tashkent? "));
        Assert.Equal("can you send the cash ", Type("can you send the cash "));
    }

    [Fact]
    public void Typing_Uzbek_After_English_Sentence()
    {
        Assert.Equal("thank you for this. Çoy içamizmi? ", Type("thank you for this. Choy ichamizmi? "));
    }

    [Fact]
    public void Backspace_Undo_Raises_Event()
    {
        var e = new TypingEngine();
        string? rejected = null;
        e.WordRejected += w => rejected = w;
        Assert.Equal("Shoxrux ", Type("Shoxrux \b", e));
        Assert.Null(rejected); // bir marta — xato tuzatish bo'lishi mumkin
        Assert.Equal("Shoxrux ", Type("Shoxrux \b", e));
        Assert.Equal("Shoxrux", rejected);
    }
}
