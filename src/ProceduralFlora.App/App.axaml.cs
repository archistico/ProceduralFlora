using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ProceduralFlora.App.ViewModels;
using ProceduralFlora.App.Views;

namespace ProceduralFlora.App;

/// <summary>Loads desktop resources and constructs the main application window.</summary>
public partial class App : Application
{
    /// <summary>Loads application-level Avalonia markup and resources.</summary>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>Creates the main window and view model for the classic desktop lifetime.</summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow { DataContext = new MainViewModel() };
        base.OnFrameworkInitializationCompleted();
    }
}
