using OchiqAlifbo.Core;

namespace OchiqAlifbo.App;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        using var mutex = new Mutex(true, "Local\\OchiqAlifbo.Instance", out bool first);
        if (!first)
        {
            MessageBox.Show("Ochiq Alifbo allaqachon ishlayapti (soat yonidagi belgiga qarang).", "Ochiq Alifbo");
            return;
        }

        ApplicationConfiguration.Initialize();
        var settings = Settings.Load();
        bool tray = args.Contains("--tray") || settings.StartMinimized;
        Application.Run(new MainForm(settings, tray));
    }
}
