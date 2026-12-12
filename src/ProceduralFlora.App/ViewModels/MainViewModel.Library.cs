using ProceduralFlora.Processing;

namespace ProceduralFlora.App.ViewModels;

public sealed partial class MainViewModel
{
    /// <summary>Location of the permanent library; intentionally independent of latest-plates.json.</summary>
    public static string LibraryPath { get; } = ProceduralFlora.Export.ExportPaths.LibraryPath;
    private List<LibraryPreset> _library = [];
    private IReadOnlyList<LibraryPreset> _visiblePresets = [];
    private LibraryPreset? _selectedPreset;
    private string _presetName = "", _libraryStatus = "";
    private bool _favoritesOnly, _libraryWritable = true;
    private int _libraryFamilyIndex;

    /// <summary>All element families with an unfiltered first entry.</summary>
    public IReadOnlyList<string> LibraryFamilies { get; } = new[] { "All families" }
        .Concat(Enum.GetValues<ElementType>().Select(FloraFactory.Describe)).ToArray();
    /// <summary>Filtered and sorted library entries, replaced as a complete binding snapshot.</summary>
    public IReadOnlyList<LibraryPreset> VisiblePresets
    {
        get => _visiblePresets;
        private set => Set(ref _visiblePresets, value);
    }
    /// <summary>Selected entry; selection alone does not regenerate the drawing.</summary>
    public LibraryPreset? SelectedPreset
    {
        get => _selectedPreset;
        set
        {
            if (!Set(ref _selectedPreset, value)) return;
            if (value is not null) PresetName = value.Name;
        }
    }
    /// <summary>Editable name used for Save new or Rename selected.</summary>
    public string PresetName { get => _presetName; set => Set(ref _presetName, value ?? ""); }
    /// <summary>Zero selects all families; subsequent indices select the corresponding element type.</summary>
    public int LibraryFamilyIndex
    {
        get => _libraryFamilyIndex;
        set
        {
            if (value < 0 || value >= LibraryFamilies.Count) return;
            if (Set(ref _libraryFamilyIndex, value)) RefreshLibrary(SelectedPreset?.Id);
        }
    }
    /// <summary>Restricts the visible library to favorites.</summary>
    public bool FavoritesOnly
    {
        get => _favoritesOnly;
        set { if (Set(ref _favoritesOnly, value)) RefreshLibrary(SelectedPreset?.Id); }
    }
    /// <summary>Persistent library feedback, separate from the renderer's transient status.</summary>
    public string LibraryStatus { get => _libraryStatus; private set => Set(ref _libraryStatus, value); }
    /// <summary>False when startup could not read the library; prevents overwriting an unreadable file.</summary>
    public bool LibraryWritable { get => _libraryWritable; private set => Set(ref _libraryWritable, value); }

    /// <summary>Loads the library once at startup without regenerating stored entries.</summary>
    private void InitializeLibrary()
    {
        try
        {
            string? compatibilityWarning = null;
            _library = PresetLibraryStore.Read(LibraryPath, warning => compatibilityWarning = warning);
            RefreshLibrary(null);
            LibraryStatus = $"{_library.Count} saved presets." + (compatibilityWarning is null ? "" : " " + compatibilityWarning);
        }
        catch (Exception ex)
        {
            LibraryWritable = false;
            LibraryStatus = "Library not loaded; file preserved. Back up or repair preset-library.json and restart. " + ex.Message;
        }
    }

    /// <summary>Rebuilds the filtered selector and restores selection by stable ID, if still visible.</summary>
    /// <param name="id">Entry to select, or null to leave the selector unselected.</param>
    private void RefreshLibrary(Guid? id)
    {
        ElementType? family = LibraryFamilyIndex == 0 ? null : Enum.GetValues<ElementType>()[LibraryFamilyIndex - 1];
        VisiblePresets = PresetLibraryStore.Filter(_library, family, FavoritesOnly);
        SelectedPreset = VisiblePresets.FirstOrDefault(e => e.Id == id);
    }

    /// <summary>Captures the current desktop controls, not the potentially stale drawing or animation frame.</summary>
    /// <returns>Complete independent configuration snapshot.</returns>
    private PlateConfiguration CapturePreset() => new(BuildSettings(), SelectedView, Azimuth, BuildRenderOptions());

    /// <summary>Applies an operation transactionally: write the candidate before replacing the UI collection.</summary>
    /// <param name="operation">Candidate builder, called only when the library is writable.</param>
    /// <param name="selection">Preferred selected ID after committing the change.</param>
    /// <param name="message">Status message after success.</param>
    private void ChangeLibrary(Func<List<LibraryPreset>> operation, Guid? selection, string message)
    {
        if (_closed) return;
        if (!LibraryWritable) { LibraryStatus = "Library is read-only until the damaged file is repaired and the app restarted."; return; }
        try
        {
            var candidate = operation();
            PresetLibraryStore.Write(LibraryPath, candidate);
            _library = candidate;
            RefreshLibrary(selection);
            LibraryStatus = $"{message} {_library.Count} saved presets.";
        }
        catch (Exception ex) { LibraryStatus = "Library unchanged: " + ex.Message; }
    }

    /// <summary>Saves the current control values under a new ID, even when another preset shares its seed or name.</summary>
    public void SaveNewPreset()
    {
        if (!LibraryWritable || _closed) return;
        try
        {
            var configuration = CapturePreset();
            var entry = PresetLibraryStore.Create(PresetName, configuration);
            ChangeLibrary(() => [.. _library, entry], entry.Id, "Preset saved.");
        }
        catch (Exception ex) { LibraryStatus = "Preset not saved: " + ex.Message; }
    }

    /// <summary>Restores the selected preset and schedules one complete regeneration.</summary>
    public void LoadSelectedPreset()
    {
        if (SelectedPreset is not { } entry || _closed) { LibraryStatus = "Select a preset to load."; return; }
        try
        {
            PresetLibraryStore.Validate(entry);
            Restore(PresetLibraryStore.Copy(entry).Configuration);
            Refresh(true, 0);
            LibraryStatus = $"Loaded '{entry.Name}'.";
        }
        catch (Exception ex) { LibraryStatus = "Preset not loaded: " + ex.Message; }
    }

    /// <summary>Changes metadata only; the captured configuration and identifier remain unchanged.</summary>
    public void RenameSelectedPreset()
    {
        if (SelectedPreset is not { } entry) { LibraryStatus = "Select a preset to rename."; return; }
        ChangeLibrary(() => _library.Select(e => e.Id == entry.Id ? e with { Name = PresetLibraryStore.NormalizeName(PresetName) } : e).ToList(),
            entry.Id, "Preset renamed.");
    }

    /// <summary>Explicitly replaces the selected preset's settings with the current controls; preserves its name and favorite flag.</summary>
    public void UpdateSelectedPreset()
    {
        if (SelectedPreset is not { } entry) { LibraryStatus = "Select a preset to update."; return; }
        ChangeLibrary(() => _library.Select(e => e.Id == entry.Id ? e with { Configuration = CapturePreset() } : e).ToList(),
            entry.Id, "Preset settings updated.");
    }

    /// <summary>Toggles the selected preset's favorite flag without changing its configuration.</summary>
    public void TogglePresetFavorite()
    {
        if (SelectedPreset is not { } entry) { LibraryStatus = "Select a preset first."; return; }
        ChangeLibrary(() => _library.Select(e => e.Id == entry.Id ? e with { Favorite = !e.Favorite } : e).ToList(),
            entry.Id, entry.Favorite ? "Favorite removed." : "Favorite added.");
    }

    /// <summary>Removes the explicitly selected preset; history and current drawing are unaffected.</summary>
    public void RemoveSelectedPreset()
    {
        if (SelectedPreset is not { } entry) { LibraryStatus = "Select a preset to remove."; return; }
        ChangeLibrary(() => _library.Where(e => e.Id != entry.Id).ToList(), null, "Preset removed.");
    }

    /// <summary>Merges a portable document, skipping existing IDs and rejecting the entire import if invalid.</summary>
    /// <param name="payload">Bounded UTF-8 bytes from the selected file.</param>
    public void ImportPresets(byte[] payload)
    {
        if (_closed || !LibraryWritable) return;
        try
        {
            string? compatibilityWarning = null;
            var incoming = PresetLibraryStore.Deserialize(payload, warning => compatibilityWarning = warning);
            var combined = PresetLibraryStore.Merge(_library, incoming);
            int added = combined.Count - _library.Count;
            ChangeLibrary(() => combined, SelectedPreset?.Id, $"Imported {added}; skipped {incoming.Count - added} existing IDs." + (compatibilityWarning is null ? "" : " " + compatibilityWarning));
        }
        catch (Exception ex) { LibraryStatus = "Import rejected: " + ex.Message; }
    }

    /// <summary>Produces a portable snapshot of one selected entry or the entire library, not just the visible filter.</summary>
    /// <param name="selectedOnly">True to export just the selected entry.</param>
    /// <returns>UTF-8 library JSON, or null when no valid selection or library is available.</returns>
    public byte[]? ExportPresets(bool selectedOnly)
    {
        if (_closed || !LibraryWritable) return null;
        if (selectedOnly && SelectedPreset is null) { LibraryStatus = "Select a preset to export."; return null; }
        try
        {
            IReadOnlyList<LibraryPreset> entries = selectedOnly ? [SelectedPreset!] : _library;
            return PresetLibraryStore.Serialize(entries);
        }
        catch (Exception ex) { LibraryStatus = "Export rejected: " + ex.Message; return null; }
    }

    /// <summary>Reports the result of a platform file-picker operation without disturbing rendering status.</summary>
    /// <param name="message">User-facing import/export feedback.</param>
    public void ReportLibraryStatus(string message) { if (!_closed) LibraryStatus = message; }
}
