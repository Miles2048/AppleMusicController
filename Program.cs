using System.Text;

namespace AppleMusicController;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("--diagnose"))
        {
            Console.OutputEncoding = Encoding.UTF8;
            try { Console.WriteLine("Apple Music session volume (-1 = unavailable): " + MusicVolume.ReadOrStep(0)); Console.WriteLine(Player.Run(null).WaitAsync(TimeSpan.FromSeconds(8)).GetAwaiter().GetResult()); return 0; }
            catch (Exception ex) { Console.WriteLine(ex.Message); return 1; }
        }
        ApplicationConfiguration.Initialize();
        if (args.Contains("--self-test")) return Checks.Run();
        using var mutex = new Mutex(true, @"Local\Miles.AppleMusicController", out var first);
        if (!first) return 0;
        using var tray = new Tray();
        Application.Run(tray);
        return 0;
    }
}
