using Avalonia;
using System;
using Minescript;

namespace DuszaTake3;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) {
        if (args.Length > 0 && args[0] == "-q") {
            if (args.Length < 3) {
                Console.WriteLine("Usage: robot.exe -q input_001.txt output_001.txt");
                return;
            }

            BasicProgramVersion.Run(args);
            return;
        }

        if (args.Length > 0 && args[0] == "-bt") {
            Global.LoadStartData(args[1], args[2]);
            Global.compilerInstance?.Stop();
            var program = DuszaTake3.Blocks.BlockCodec.Parse(Global.CodeData);
            System.IO.File.WriteAllLines(args[2], DuszaTake3.Blocks.BlockCodec.ToText(program));
            return;
        }

        // robot.exe input_001.txt output_001.txt  (no arguments: start on the file-picker home page)
        if (args.Length >= 1)
            Global.LoadStartData(args[0], args.Length >= 2 ? args[1] : "output.txt");

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(Array.Empty<string>());
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
