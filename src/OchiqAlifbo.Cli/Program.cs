using System.Text;
using OchiqAlifbo.Core;

// Foydalanish:
//   alifbo [--to yangi|eski|kirill] [--rtf] [fayl]
//   echo "O'zbekiston" | alifbo --to yangi
var target = Script.NewLatin;
bool rtf = false;
string? file = null;
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--to" or "-t" when i + 1 < args.Length:
            target = args[++i].ToLowerInvariant() switch
            {
                "yangi" or "new" => Script.NewLatin,
                "eski" or "old" or "lotin" => Script.OldLatin,
                "kirill" or "cyr" or "cyrillic" => Script.Cyrillic,
                var x => throw new ArgumentException($"Noma'lum yozuv: {x} (yangi | eski | kirill)"),
            };
            break;
        case "--rtf":
            rtf = true;
            break;
        case "-h" or "--help":
            Console.WriteLine("alifbo [--to yangi|eski|kirill] [--rtf] [fayl]\nFayl berilmasa, matn stdin'dan o'qiladi.");
            return 0;
        default:
            file = args[i];
            break;
    }
}

Console.OutputEncoding = new UTF8Encoding(false);
var input = file != null ? File.ReadAllText(file) : Console.In.ReadToEnd();
Console.Write(rtf ? RtfConverter.Convert(input, target) : Converter.ToScript(input, target));
return 0;
