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
    public static void Main(string[] args)
    {
        Robot blad = new Robot(Rotation.DOWN, new Vector2(1, 1));
        blad.Rotate();
        blad.StepForward();
        Console.WriteLine(blad.GetRotation());
        Console.WriteLine(blad.GetPosition());
        // if (args.Length > 0)
        // {
        //     if (args[0] == "-q")
        //     // if (true)
        //     {
        //         BasicProgramVersion.Run(args);
        //     } else
        //     {
        //         if (args.Length >= 1) Global.LoadStartData(args[0], args[1]);
        //         BuildAvaloniaApp().StartWithClassicDesktopLifetime(Array.Empty<string>());
        //     }
        // }
        // BuildAvaloniaApp().StartWithClassicDesktopLifetime(Array.Empty<string>());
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
