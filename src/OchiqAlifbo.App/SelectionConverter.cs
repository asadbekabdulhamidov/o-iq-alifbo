using OchiqAlifbo.Core;
using static OchiqAlifbo.App.Native;

namespace OchiqAlifbo.App;

/// <summary>Belgilangan matnni (yoki kursordan oldingi so'zni) almashtiradi. Format (Word) saqlanadi.</summary>
internal static class SelectionConverter
{
    public static async Task ConvertSelectionAsync(Script target, ConvertOptions options, bool selectWordIfEmpty = true)
    {
        // Hotkey'ni bosgan tugmalar qo'yib yuborilishini kutamiz.
        for (int i = 0; i < 30 && InputSender.AnyModifierDown(); i++) await Task.Delay(20);
        InputSender.ReleaseModifiers();

        var backup = Snapshot();
        try
        {
            if (!await CopyAsync())
            {
                if (!selectWordIfEmpty) return;
                // Belgilangan matn yo'q: kursordan oldingi so'zni belgilaymiz.
                InputSender.Combo((ushort)InputSender.VK_CONTROL, (ushort)InputSender.VK_SHIFT, (ushort)InputSender.VK_LEFT);
                await Task.Delay(40);
                if (!await CopyAsync()) return;
            }

            var data = Clipboard.GetDataObject();
            if (data == null) return;
            var outData = new DataObject();
            bool changed = false;

            if (data.GetData(DataFormats.Rtf) is string rtf)
            {
                var c = RtfConverter.Convert(rtf, target, options);
                outData.SetData(DataFormats.Rtf, c);
                changed |= c != rtf;
            }
            if (data.GetData(DataFormats.Html) is string html)
            {
                var c = HtmlClipboard.ConvertClipboardHtml(html, target, options);
                outData.SetData(DataFormats.Html, c);
                changed |= c != html;
            }
            string text = data.GetData(DataFormats.UnicodeText) as string ?? "";
            var ct = Converter.Convert(text, target, options);
            outData.SetData(DataFormats.UnicodeText, ct.Text);
            changed |= ct.Changed;
            if (!changed) return;

            Clipboard.SetDataObject(outData, true, 5, 50);
            await Task.Delay(30);
            InputSender.Combo((ushort)InputSender.VK_CONTROL, (ushort)'V');
            await Task.Delay(250); // dastur buferni o'qib olguncha
        }
        catch { /* bufer band bo'lsa — jim */ }
        finally { Restore(backup); }
    }

    static async Task<bool> CopyAsync()
    {
        uint before = GetClipboardSequenceNumber();
        InputSender.Combo((ushort)InputSender.VK_CONTROL, (ushort)'C');
        for (int i = 0; i < 25; i++)
        {
            await Task.Delay(20);
            if (GetClipboardSequenceNumber() != before) return true;
        }
        return false;
    }

    sealed record Backup(string? Text, string? Rtf, string? Html);

    static Backup? Snapshot()
    {
        try
        {
            var d = Clipboard.GetDataObject();
            if (d == null) return null;
            return new Backup(d.GetData(DataFormats.UnicodeText) as string, d.GetData(DataFormats.Rtf) as string, d.GetData(DataFormats.Html) as string);
        }
        catch { return null; }
    }

    static void Restore(Backup? b)
    {
        if (b == null) return;
        try
        {
            var d = new DataObject();
            if (b.Text != null) d.SetData(DataFormats.UnicodeText, b.Text);
            if (b.Rtf != null) d.SetData(DataFormats.Rtf, b.Rtf);
            if (b.Html != null) d.SetData(DataFormats.Html, b.Html);
            if (b.Text == null && b.Rtf == null && b.Html == null) Clipboard.Clear();
            else Clipboard.SetDataObject(d, true, 5, 50);
        }
        catch { }
    }
}
