using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using ProceduralFlora.App.Controls;
using ProceduralFlora.App.ViewModels;
using ProceduralFlora.Export;

namespace ProceduralFlora.App.Views;

/// <summary>Desktop window for generating, previewing and exporting plates.</summary>
public partial class MainWindow : Window
{
    /// <summary>Initializes the window and cancels outstanding view-model work when closed.</summary>
    public MainWindow()
    {
        InitializeComponent();
        Closed += (_, _) => Vm?.Close();
    }

    /// <summary>Current view model, or null before the data context is assigned.</summary>
    private MainViewModel? Vm => DataContext as MainViewModel;

    /// <summary>Restores the default preview pan and zoom.</summary>
    /// <param name="sender">Invoking control.</param>
    /// <param name="e">Routed click event.</param>
    private void OnResetView(object? sender, RoutedEventArgs e) => PlateView.ResetView();

    /// <summary>Prepares and saves the selected SVG profile.</summary>
    /// <param name="sender">Invoking control.</param>
    /// <param name="e">Routed click event.</param>
    private async void OnExportSvg(object? sender, RoutedEventArgs e) => await SaveVectorAsync(false);

    /// <summary>Prepares and saves the selected DXF profile in metres.</summary>
    /// <param name="sender">Invoking control.</param>
    /// <param name="e">Routed click event.</param>
    private async void OnExportDxf(object? sender, RoutedEventArgs e) => await SaveVectorAsync(true);

    /// <summary>Runs a single export session, reporting serialization and file-picker errors separately from rendering.</summary>
    /// <param name="dxf">True for DXF, false for SVG.</param>
    /// <returns>Task completing after saving, cancellation or failure.</returns>
    private async Task SaveVectorAsync(bool dxf)
    {
        var vm = Vm;
        if (vm is null || await vm.PrepareVectorExportAsync(dxf) is not { } result) return;
        try
        {
            string ext = dxf ? ".dxf" : ".svg";
            bool saved = await SaveTextAsync(dxf ? "Export DXF" : "Export SVG", result.Name + ext,
                dxf ? "DXF drawing (R12)" : "SVG drawing", "*" + ext, result.Content);
            vm.FinishVectorExport(saved ? "Vector drawing saved." : "Export cancelled.");
        }
        catch (Exception ex) { vm.FinishVectorExport("Export failed: " + ex.Message); }
    }

    /// <summary>Exports the current preview to a fixed-size A4 landscape raster image, independent of vector profiles.</summary>
    /// <param name="sender">Invoking control.</param>
    /// <param name="e">Routed click event.</param>
    private async void OnExportPng(object? sender, RoutedEventArgs e)
    {
        var vm = Vm;
        var plate = vm?.CurrentPlate;
        if (plate is null || vm is null) return;
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Export PNG",
                SuggestedFileName = vm.SuggestedFileName + ".png",
                DefaultExtension = "png",
                FileTypeChoices = [new FilePickerFileType("PNG image") { Patterns = ["*.png"] }],
            });
            if (file is null) return;
            EnsureExternalExportTarget(file);
            const int width = 3508, height = 2480; // A4 landscape at 300 dpi
            using var bitmap = new RenderTargetBitmap(new PixelSize(width, height), new Vector(96, 96));
            using (var ctx = bitmap.CreateDrawingContext())
            {
                PlatePainter.Paint(ctx, new Rect(0, 0, width, height), plate, 1, true, 1, default, null, penScale: 3.2);
            }
            await using var stream = await file.OpenWriteAsync();
            if (stream.CanSeek) stream.SetLength(0);
            bitmap.Save(stream);
            await stream.FlushAsync();
            vm.ReportExportStatus("PNG drawing saved.");
        }
        catch (Exception ex) { vm.ReportExportStatus("PNG export failed: " + ex.Message); }
    }

    /// <summary>Rejects direct local export paths matching either active persistence file.</summary>
    /// <param name="file">File returned by the platform save picker.</param>
    /// <remarks>Does not resolve symlink or hard-link aliases, or non-file provider URLs.</remarks>
    /// <exception cref="InvalidDataException">The target is the active preset library or history file.</exception>
    private static void EnsureExternalExportTarget(IStorageFile file)
    {
        if (!file.Path.IsFile) return;
        ExportPaths.Validate(file.Path.LocalPath);
    }

    /// <summary>Prompts for a destination and writes the serialized vector document.</summary>
    /// <param name="title">File picker caption.</param>
    /// <param name="suggestedName">Suggested filename including extension.</param>
    /// <param name="typeName">User-visible format description.</param>
    /// <param name="pattern">File extension pattern such as *.svg.</param>
    /// <param name="content">Complete document text.</param>
    /// <returns>True after writing the file, false when the picker is cancelled.</returns>
    private async Task<bool> SaveTextAsync(string title, string suggestedName, string typeName, string pattern, string content)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedName,
            DefaultExtension = pattern.TrimStart('*', '.'),
            FileTypeChoices = [new FilePickerFileType(typeName) { Patterns = [pattern] }],
        });
        if (file is null) return false;
        EnsureExternalExportTarget(file);
        await using var stream = await file.OpenWriteAsync();
        if (stream.CanSeek) stream.SetLength(0);
        await using var writer = new StreamWriter(stream);
        await writer.WriteAsync(content);
        return true;
    }
}
