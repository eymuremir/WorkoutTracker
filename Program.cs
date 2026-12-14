using Avalonia;
using System;

namespace WorkoutTracker;

class Program
{
    // Uygulamanın giriş noktası: Avalonia'yı başlatır.
    [STAThread]
    public static void Main(string[] args) =>
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}
