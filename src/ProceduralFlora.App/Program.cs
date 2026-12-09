using Avalonia;

namespace ProceduralFlora.App;

/// <summary>Desktop entry point and Avalonia platform configuration.</summary>
internal static class Program
{
    /// <summary>Starts the classic desktop application on the STA thread.</summary>
    /// <param name="args">Command-line arguments forwarded to Avalonia.</param>
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>Configures platform detection, the Inter font and trace logging.</summary>
    /// <returns>Configured Avalonia application builder.</returns>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
