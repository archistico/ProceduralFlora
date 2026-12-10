using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProceduralFlora.Rendering;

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
    public static List<PlateConfiguration> Read(string path)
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
        List<PlateConfiguration> entries;
        if (document.RootElement.ValueKind == JsonValueKind.Array)
        {
            var legacy = document.RootElement.Deserialize<List<GenerationSettings>>(JsonOptions) ?? throw new InvalidDataException("Invalid legacy history.");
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
            var history = document.RootElement.Deserialize<HistoryDocument>(JsonOptions);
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
        if (entry?.Settings is not { } s || entry.Options is not { } o || string.IsNullOrWhiteSpace(s.Seed) ||
            !Enum.IsDefined(s.Type) || !FloraFactory.VariantsOf(s.Type).Contains(s.Variant) ||
            !Enum.IsDefined(entry.View) || !Enum.IsDefined(o.OutlineStyle) || !Enum.IsDefined(o.Season) || !Enum.IsDefined(o.DrawingStyle) || !Enum.IsDefined(o.PlanStyle) ||
            !Enum.IsDefined(o.Lighting) || !Enum.IsDefined(o.Hatch) || !Enum.IsDefined(o.Layout) ||
            !InRange(entry.Azimuth, 0, 360) || !InRange(s.HeightScale, 0.5, 1.6) || !InRange(s.LeafSizeScale, 0.5, 2) ||
            s.Companions is < 0 or > 14 || !InRange(o.HatchSpacing, 0.55, 2.75) || !InRange(o.TextureDensity, 0, 2) ||
            !InRange(o.Growth, 0.05, 1) || !InRange(o.FillThreshold, 0.6, 0.97) || !InRange(o.LostEdges, 0, 1) ||
            !new[] { s.ClearTrunk, s.CrownWidth, s.WoodThickness, s.Foliage, s.MassSize, s.BranchDensity, s.Irregularity, s.Roughness }.All(v => InRange(v, 0, 1)) ||
            !double.IsFinite(o.HatchAngle) || !double.IsFinite(o.Light.Length) || o.Light.Length < 1e-8 || o.SeriesStages is < 2 or > 8)
            throw new InvalidDataException("Invalid plate configuration.");
    }

    /// <summary>Tests a finite value against a closed numeric interval with roundoff tolerance.</summary>
    /// <param name="value">Value being validated.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <returns>True when finite and inside the tolerated interval.</returns>
    private static bool InRange(double value, double minimum, double maximum) =>
        double.IsFinite(value) && value >= minimum - 1e-9 && value <= maximum + 1e-9;
}
