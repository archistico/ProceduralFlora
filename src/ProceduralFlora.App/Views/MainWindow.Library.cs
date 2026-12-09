using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ProceduralFlora.App.ViewModels;
using ProceduralFlora.Processing;

namespace ProceduralFlora.App.Views;

public partial class MainWindow
{
    // These event adapters keep platform storage access out of Core and the view model.
    /// <summary>Handles the Save new button for the current control snapshot.</summary>
    /// <param name="sender">Control raising the click event.</param>
    /// <param name="e">Routed click event arguments.</param>
    private void OnSavePreset(object? sender, RoutedEventArgs e) => Vm?.SaveNewPreset();
    /// <summary>Handles explicit regeneration from the selected preset.</summary>
    /// <param name="sender">Control raising the click event.</param>
    /// <param name="e">Routed click event arguments.</param>
    private void OnLoadPreset(object? sender, RoutedEventArgs e) => Vm?.LoadSelectedPreset();
    /// <summary>Handles a metadata-only rename.</summary>
    /// <param name="sender">Control raising the click event.</param>
    /// <param name="e">Routed click event arguments.</param>
    private void OnRenamePreset(object? sender, RoutedEventArgs e) => Vm?.RenameSelectedPreset();
    /// <summary>Handles replacement of the selected preset settings.</summary>
    /// <param name="sender">Control raising the click event.</param>
    /// <param name="e">Routed click event arguments.</param>
    private void OnUpdatePreset(object? sender, RoutedEventArgs e) => Vm?.UpdateSelectedPreset();
    /// <summary>Handles the favorite flag toggle.</summary>
    /// <param name="sender">Control raising the click event.</param>
    /// <param name="e">Routed click event arguments.</param>
    private void OnFavoritePreset(object? sender, RoutedEventArgs e) => Vm?.TogglePresetFavorite();
    /// <summary>Handles explicit removal of the selected preset.</summary>
    /// <param name="sender">Control raising the click event.</param>
    /// <param name="e">Routed click event arguments.</param>
    private void OnRemovePreset(object? sender, RoutedEventArgs e) => Vm?.RemoveSelectedPreset();
    /// <summary>Opens a JSON file picker and merges a validated portable library.</summary>
    /// <param name="sender">Control raising the click event.</param>
    /// <param name="e">Routed click event arguments.</param>
    private async void OnImportPresets(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm) return;
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Import presets (merge)", AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("ProceduralFlora presets") { Patterns = ["*.json"] }],
            });
            if (files.Count == 0) return;
            await using var stream = await files[0].OpenReadAsync();
            using var payload = new MemoryStream();
            byte[] buffer = new byte[8192];
            int count;
            while ((count = await stream.ReadAsync(buffer.AsMemory())) != 0)
            {
                if (payload.Length + count > PresetLibraryStore.MaxBytes)
                    throw new InvalidDataException("Library file exceeds the size limit.");
                payload.Write(buffer, 0, count);
            }
            vm.ImportPresets(payload.ToArray());
        }
        catch (Exception ex) { vm.ReportLibraryStatus("Import failed: " + ex.Message); }
    }

    /// <summary>Exports a portable document containing only the selected entry.</summary>
    /// <param name="sender">Control raising the click event.</param>
    /// <param name="e">Routed click event arguments.</param>
    private async void OnExportPreset(object? sender, RoutedEventArgs e) => await ExportLibraryAsync(true);
    /// <summary>Exports the whole permanent library, including entries hidden by filters.</summary>
    /// <param name="sender">Control raising the click event.</param>
    /// <param name="e">Routed click event arguments.</param>
    private async void OnExportLibrary(object? sender, RoutedEventArgs e) => await ExportLibraryAsync(false);

    /// <summary>Captures the JSON before opening the picker and writes the chosen external file.</summary>
    /// <param name="selectedOnly">True for a one-entry document, false for a full library backup.</param>
    private async Task ExportLibraryAsync(bool selectedOnly)
    {
        if (Vm is not { } vm || vm.ExportPresets(selectedOnly) is not { } payload) return;
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = selectedOnly ? "Export selected preset" : "Export library",
                SuggestedFileName = selectedOnly ? "flora-preset.json" : "flora-library.json",
                DefaultExtension = "json",
                FileTypeChoices = [new FilePickerFileType("ProceduralFlora presets") { Patterns = ["*.json"] }],
            });
            if (file is null) return;
            EnsureExternalExportTarget(file);
            await using var stream = await file.OpenWriteAsync();
            if (stream.CanSeek) stream.SetLength(0);
            await stream.WriteAsync(payload.AsMemory());
            await stream.FlushAsync();
            vm.ReportLibraryStatus("JSON exported.");
        }
        catch (Exception ex) { vm.ReportLibraryStatus("Export failed: " + ex.Message); }
    }
}
