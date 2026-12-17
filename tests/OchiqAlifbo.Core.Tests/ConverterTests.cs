using OchiqAlifbo.Core;
using Xunit;

namespace OchiqAlifbo.Core.Tests;

public class ConverterTests
{
    static string New(string s) => Converter.ToScript(s, Script.NewLatin);
    static string Old(string s) => Converter.ToScript(s, Script.OldLatin);
    static string Cyr(string s) => Converter.ToScript(s, Script.Cyrillic);

    [Theory]
    [InlineData("o'zbek", "özbek")]
    [InlineData("Oʻzbekiston", "Özbekiston")]
    [InlineData("O‘ZBEKISTON", "ÖZBEKISTON")]
    [InlineData("tog'", "toğ")]
    [InlineData("shahar", "şahar")]
    [InlineData("Shahar", "Şahar")]
    [InlineData("SHAHAR", "ŞAHAR")]
    [InlineData("choy", "çoy")]
    [InlineData("Chorshanba", "Çorşanba")]
    [InlineData("AQSh", "AQŞ")]
    [InlineData("MChJ", "MÇJ")]
    [InlineData("o'g'il", "öğil")]
    [InlineData("ma'no", "maʼno")]
    [InlineData("Is'hoq", "Ishoq")]
    [InlineData("Ishoq", "Ishoq")]
    [InlineData("mo‘’tabar", "mötabar")]
    [InlineData("yo'l", "yöl")]
    [InlineData("ng", "ng")]
    [InlineData("ó'zbek", "özbek")]
    [InlineData("ózbek", "özbek")]
    [InlineData("ǵoya", "ğoya")]
    public void OldLatin_To_New(string input, string expected) => Assert.Equal(expected, New(input));

    [Theory]
    [InlineData("özbek", "oʻzbek")]
    [InlineData("Şahar", "Shahar")]
    [InlineData("ŞAHAR", "SHAHAR")]
    [InlineData("çoy", "choy")]
    [InlineData("toğ", "togʻ")]
    [InlineData("Ishoq", "Isʼhoq")]
    [InlineData("o'zbek", "oʻzbek")]
    public void To_OldLatin(string input, string expected) => Assert.Equal(expected, Old(input));

    [Theory]
    [InlineData("Ўзбекистон", "Özbekiston")]
    [InlineData("шаҳар", "şahar")]
    [InlineData("ЧОРШАНБА", "ÇORŞANBA")]
    [InlineData("ер", "yer")]
    [InlineData("поезд", "poyezd")]
    [InlineData("театр", "teatr")]
    [InlineData("маъно", "maʼno")]
    [InlineData("мўътабар", "mötabar")]
    [InlineData("цирк", "sirk")]
    [InlineData("революция", "revolyutsiya")]
    [InlineData("станция", "stansiya")]
    [InlineData("объект", "obyekt")]
    [InlineData("сентябрь", "sentabr")]
    [InlineData("бульон", "bulyon")]
    [InlineData("Юсуф", "Yusuf")]
    [InlineData("Ёқуб", "Yoqub")]
    [InlineData("абзац", "abzas")]
    [InlineData("Исҳоқ", "Ishoq")]
    public void Cyrillic_To_New(string input, string expected) => Assert.Equal(expected, New(input));

    [Theory]
    [InlineData("Ўзбекистон", "Oʻzbekiston")]
    [InlineData("Исҳоқ", "Isʼhoq")]
    [InlineData("мўътабар", "moʻʼtabar")]
    public void Cyrillic_To_Old(string input, string expected) => Assert.Equal(expected, Old(input));

    [Theory]
    [InlineData("Oʻzbekiston", "Ўзбекистон")]
    [InlineData("Özbekiston", "Ўзбекистон")]
    [InlineData("şahar", "шаҳар")]
    [InlineData("yer", "ер")]
    [InlineData("poyezd", "поезд")]
    [InlineData("aeroport", "аэропорт")]
    [InlineData("ekran", "экран")]
    [InlineData("yanvar", "январь")]
    [InlineData("yanvarda", "январда")]
    [InlineData("sirk", "цирк")]
    [InlineData("revolyutsiya", "революция")]
    [InlineData("ma'no", "маъно")]
    [InlineData("mo'tabar", "мўътабар")]
    [InlineData("Yoqub", "Ёқуб")]
    [InlineData("yo'l", "йўл")]
    [InlineData("XIX", "XIX")]
    [InlineData("Windows", "Windows")]
    [InlineData("ŞAHAR", "ШАҲАР")]
    public void To_Cyrillic(string input, string expected) => Assert.Equal(expected, Cyr(input));

    [Fact]
    public void Sentence_Roundtrip()
    {
        var cyr = "Тошкент — Ўзбекистон пойтахти. Бу ерда кўп одамлар яшайди.";
        var nw = New(cyr);
        Assert.Equal("Toşkent — Özbekiston poytaxti. Bu yerda köp odamlar yaşaydi.", nw);
        Assert.Equal(cyr, Cyr(nw));
        Assert.Equal("Toshkent — Oʻzbekiston poytaxti. Bu yerda koʻp odamlar yashaydi.", Old(cyr));
    }

    [Theory]
    [InlineData("https://shop.uz/choy", "https://shop.uz/choy")]
    [InlineData("pochta: ali.shoh@mail.uz", "poçta: ali.shoh@mail.uz")]
    [InlineData("@shohruh salom", "@shohruh salom")]
    [InlineData("#choy bor", "#choy bor")]
    [InlineData("`shell` choy", "`shell` çoy")]
    [InlineData("iPhone shahar", "iPhone şahar")]
    [InlineData("var_sh", "var_sh")]
    [InlineData("check", "check")]
    public void Protected(string input, string expected) => Assert.Equal(expected, New(input));

    [Fact]
    public void Quote_Heuristic()
    {
        Assert.Equal("U 'kitob' dedi", New("U 'kitob' dedi"));
        Assert.Equal("Bu 'tog' edi", New("Bu 'tog' edi"));
        Assert.Equal("Baland toğ.", New("Baland tog'."));
    }

    [Fact]
    public void Russian_Text_Is_Left_Alone()
    {
        var ru = "Привет, как дела? Это очень хорошо.";
        Assert.Equal(ru, New(ru));
        Assert.Equal("Salom, qalaysiz?", New("Салом, қалайсиз?"));
    }

    [Fact]
    public void Hashtags_Can_Be_Converted()
    {
        var o = new ConvertOptions { ConvertHashtags = true };
        Assert.Equal("#çoy", Converter.ToScript("#choy", Script.NewLatin, o));
    }

    [Fact]
    public void Plain_Apostrophe_Options()
    {
        var o = new ConvertOptions { OkinaChar = '\'', TutuqChar = '\'' };
        Assert.Equal("o'zbek ma'no", Converter.ToScript("özbek maʼno", Script.OldLatin, o));
    }
}
