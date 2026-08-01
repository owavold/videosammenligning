using System;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia;
using LibVLCSharp.Shared;

namespace VideoSammenligning;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            // On macOS, look for bundled VLC libs next to the executable
            var appDir = AppContext.BaseDirectory;
            var vlcLibDir = Path.Combine(appDir, "lib");
            if (Directory.Exists(vlcLibDir))
                Core.Initialize(vlcLibDir);
            else
                Core.Initialize();
        }
        else
        {
            Core.Initialize();
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}
