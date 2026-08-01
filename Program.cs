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
            {
                // libvlc resolves its plugin directory relative to libvlccore.
                // Point at it explicitly so the bundle layout cannot break it.
                var vlcPluginDir = Path.Combine(appDir, "plugins");
                if (Directory.Exists(vlcPluginDir))
                    Environment.SetEnvironmentVariable("VLC_PLUGIN_PATH", vlcPluginDir);

                Core.Initialize(vlcLibDir);
            }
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
