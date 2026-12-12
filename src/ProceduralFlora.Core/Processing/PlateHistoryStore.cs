using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProceduralFlora.Rendering;
using ProceduralFlora.Geometry;

namespace ProceduralFlora.Processing;

/// <summary>Reproducible configuration of one saved plate, including its view and drawing controls.</summary>
/// <param name="Settings">Generation settings snapshot; callers must not mutate it after insertion.</param>
/// <param name="View">Requested view or sheet layout.</param>
/// <param name="Azimuth">Horizontal camera rotation in degrees.</param>
/// <param name="Options">Drawing options before paper-scale adjustment.</param>
public sealed record PlateConfiguration(GenerationSettings Settings, ViewKind View, double Azimuth, RenderOptions Options)
{
    /// <summary>Effective options for the view; multi-view plates always use adult geometry as their source.</summary>
    [JsonIgnore]
    public RenderOptions EffectiveOptions => View is ViewKind.Sheet or ViewKind.GrowthSeries
        ? Options with { Growth = 1 } : Options;

    /// <summary>Identity of a history slot, preserving the existing seed/type grouping.</summary>
    /// <param name="other">Configuration to compare.</param>
    /// <returns>True when both entries describe the same seed and element family.</returns>
    public bool SameSlot(PlateConfiguration other) => Settings.Seed == other.Settings.Seed && Settings.Type == other.Settings.Type;
}

/// <summary>Reads and atomically replaces the bounded desktop plate history without depending on Avalonia.</summary>
public static class PlateHistoryStore
{
    /// <summary>Maximum number of retained plate configurations.</summary>
    public const int Capacity = 12;
    /// <summary>Maximum serialized history payload in bytes; matches the bounded preset reader.</summary>
    public const int MaxBytes = PresetLibraryStore.MaxBytes;
    private const int Version = 1;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };
    private sealed class HistoryDocument
    {
        public HistoryDocument() { }
        public int Version { get; set; }
        public List<PlateConfiguration>? Entries { get; set; }
    }

    /// <summary>Reads current history or the legacy generation-only array.</summary>
    /// <param name="path">Full or relative path of the history file.</param>
    /// <returns>Validated entries in strip order; empty if no file exists.</returns>
    /// <exception cref="InvalidDataException">Unsupported version, incomplete snapshot, excess versioned entries or invalid plate configuration.</exception>
    /// <remarks>Legacy arrays keep their default-value compatibility. All entries are checked before the display limit is applied.</remarks>
    /// <exception cref="JsonException">Malformed JSON.</exception>
    /// <param name="compatibilityWarning">Optional callback when a retired engine is restored as Legacy.</param>
    public static List<PlateConfiguration> Read(string path, Action<string>? compatibilityWarning = null)
    {
        byte[] payload;
        try
        {
            using var stream = File.OpenRead(path);
            payload = PresetLibraryStore.ReadPayload(stream);
        }
        catch (FileNotFoundException) { return []; }
        catch (DirectoryNotFoundException) { return []; }
        // Preserve the BOM detection of the old File.ReadAllText implementation.
        using var reader = new StreamReader(new MemoryStream(payload), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        using var document = JsonDocument.Parse(reader.ReadToEnd());
        var readOptions = RetiredEngineCompatibility.ReadOptions(JsonOptions, true, compatibilityWarning);
        List<PlateConfiguration> entries;
        if (document.RootElement.ValueKind == JsonValueKind.Array)
        {
            var legacy = document.RootElement.Deserialize<List<GenerationSettings>>(readOptions) ?? throw new InvalidDataException("Invalid legacy history.");
            entries = legacy.Select(s => new PlateConfiguration(s, ViewKind.Elevation, 0,
                new RenderOptions { Dimensions = false, Leafless = s?.Leafless ?? false })).ToList();
        }
        else
        {
            PresetLibraryStore.RequireFields(document.RootElement, "Version", "Entries");
            var array = document.RootElement.GetProperty("Entries");
            if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() > Capacity)
                throw new InvalidDataException("Invalid version-one history entries array.");
            foreach (var entry in array.EnumerateArray())
                PresetLibraryStore.ValidateConfigurationShape(entry, allowComputedLight: true);
            var history = document.RootElement.Deserialize<HistoryDocument>(readOptions);
            if (history is null || history.Version != Version || history.Entries is null)
                throw new InvalidDataException("Unsupported plate history format.");
            entries = history.Entries;
        }
        var result = new List<PlateConfiguration>();
        foreach (var entry in entries) Validate(entry);
        foreach (var entry in entries.Take(Capacity))
            if (!result.Any(e => e.SameSlot(entry))) result.Add(entry);
        return result;
    }

    /// <summary>Updates an existing seed/type entry in place or inserts a new entry at the front.</summary>
    /// <param name="entries">Authoritative bounded list, modified in place.</param>
    /// <param name="entry">New configuration to retain.</param>
    /// <returns>Index of the inserted or replaced entry.</returns>
    public static int Upsert(List<PlateConfiguration> entries, PlateConfiguration entry)
    {
        Validate(entry);
        int index = entries.FindIndex(e => e.SameSlot(entry));
        if (index >= 0) entries[index] = entry;
        else { index = 0; entries.Insert(0, entry); }
        if (entries.Count > Capacity) entries.RemoveRange(Capacity, entries.Count - Capacity);
        return index;
    }

    /// <summary>Writes a complete snapshot to a temporary file beside the destination, then replaces it.</summary>
    /// <param name="path">History destination path.</param>
    /// <param name="entries">Configurations in strip order.</param>
    /// <remarks>A serialization or write failure before replacement leaves the previous file intact.</remarks>
    public static void Write(string path, IReadOnlyList<PlateConfiguration> entries)
    {
        var saved = entries.Take(Capacity).ToList();
        foreach (var entry in saved) Validate(entry);
        var json = JsonSerializer.Serialize(new HistoryDocument { Version = Version, Entries = saved }, JsonOptions);
        if (Encoding.UTF8.GetByteCount(json) > MaxBytes)
            throw new InvalidDataException("History file exceeds the size limit.");
        path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, json);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    /// <summary>Rejects corrupt or out-of-range configurations before they can trigger expensive generation.</summary>
    /// <param name="entry">Configuration to validate against the desktop control ranges.</param>
    public static void Validate(PlateConfiguration entry)
    {
        if (entry?.Settings is not { } s || entry.Options is not { } o)
            throw new InvalidDataException("Invalid plate configuration: missing settings or options.");
        void Range(string name, double value, double min, double max)
        {
            if (!InRange(value, min, max)) throw new InvalidDataException(FormattableString.Invariant($"{name} must be in {min}..{max}."));
        }
        void Choice<T>(string name, T value) where T : struct, Enum
        {
            if (!Enum.IsDefined(value)) throw new InvalidDataException($"Invalid {name}. Valid values: {string.Join(", ", Enum.GetNames<T>())}.");
        }
        if (string.IsNullOrWhiteSpace(s.Seed)) throw new InvalidDataException("Seed must not be empty.");
        Choice(nameof(s.Type), s.Type); Choice(nameof(s.Architecture), s.Architecture);
        FoliageMassPolicy.Validate(s);
        var variants = FloraFactory.VariantsOf(s.Type);
        if (!variants.Contains(s.Variant)) throw new InvalidDataException($"Invalid Variant {s.Variant} for {s.Type}. Valid values: {string.Join(", ", variants)}.");
        Choice(nameof(entry.View), entry.View); Choice(nameof(o.OutlineStyle), o.OutlineStyle);
        Choice(nameof(o.Season), o.Season); Choice(nameof(o.DrawingStyle), o.DrawingStyle);
        Choice(nameof(o.PlanStyle), o.PlanStyle); Choice(nameof(o.DetailLevel), o.DetailLevel);
        Choice(nameof(o.Lighting), o.Lighting); Choice(nameof(o.Hatch), o.Hatch); Choice(nameof(o.Layout), o.Layout);
        Range(nameof(entry.Azimuth), entry.Azimuth, 0, 360);
        Range(nameof(s.HeightScale), s.HeightScale, 0.5, 1.6); Range(nameof(s.LeafSizeScale), s.LeafSizeScale, 0.5, 2);
        Range(nameof(s.Companions), s.Companions, 0, 14); Range(nameof(o.HatchSpacing), o.HatchSpacing, 0.55, 2.75);
        Range(nameof(o.TextureDensity), o.TextureDensity, 0, 2); Range(nameof(o.Growth), o.Growth, 0.05, 1);
        Range(nameof(o.FillThreshold), o.FillThreshold, 0.6, 0.97); Range(nameof(o.LostEdges), o.LostEdges, 0, 1);
        foreach (var (name, value) in new[] { (nameof(s.ClearTrunk), s.ClearTrunk), (nameof(s.CrownWidth), s.CrownWidth),
            (nameof(s.WoodThickness), s.WoodThickness), (nameof(s.Foliage), s.Foliage), (nameof(s.MassSize), s.MassSize),
            (nameof(s.BranchDensity), s.BranchDensity), (nameof(s.Irregularity), s.Irregularity), (nameof(s.Roughness), s.Roughness) })
            Range(name, value, 0, 1);
        if (!double.IsFinite(o.HatchAngle)) throw new InvalidDataException("HatchAngle must be finite.");
        if (!double.IsFinite(o.Light.Length) || o.Light.Length < 1e-8) throw new InvalidDataException("Light must be finite and nonzero.");
        Range(nameof(o.SeriesStages), o.SeriesStages, 2, 8);
    }

    /// <summary>Tests a finite value against a closed numeric interval with roundoff tolerance.</summary>
    /// <param name="value">Value being validated.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <returns>True when finite and inside the tolerated interval.</returns>
    private static bool InRange(double value, double minimum, double maximum) =>
        double.IsFinite(value) && value >= minimum - 1e-9 && value <= maximum + 1e-9;
}
