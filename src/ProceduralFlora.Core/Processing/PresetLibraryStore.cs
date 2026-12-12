using System.Text.Json;
using System.Text.Json.Serialization;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Processing;

/// <summary>A named, independently identified snapshot of a desktop plate.</summary>
/// <param name="Id">Stable identity, independent of seed, name and element family.</param>
/// <param name="Name">User-facing name, trimmed, between one and 100 characters.</param>
/// <param name="Favorite">Whether the entry is included in the favorites filter.</param>
/// <param name="Configuration">Generation, camera and drawing settings; copy before exposing mutable settings to an editor.</param>
public sealed record LibraryPreset(Guid Id, string Name, bool Favorite, PlateConfiguration Configuration)
{
    /// <summary>Compact label for the desktop library selector, including family and favorite state.</summary>
    [JsonIgnore]
    public string Label => $"{(Favorite ? "★ " : "")}{Name} — {FloraFactory.Describe(Configuration.Settings.Type)}";
}

/// <summary>Versioned, bounded, independent library of desktop plate configurations.</summary>
/// <remarks>Configurations reproduce a drawing within the same generator version; a preset is not a frozen vector asset.</remarks>
public static class PresetLibraryStore
{
    /// <summary>Maximum number of entries retained; no automatic eviction.</summary>
    public const int Capacity = 500;
    /// <summary>Maximum length of a user-facing name in UTF-16 code units.</summary>
    public const int NameLimit = 100;
    /// <summary>Maximum seed length in UTF-16 code units accepted by the portable format.</summary>
    public const int SeedLimit = 512;
    /// <summary>Maximum UTF-8 size of a library file in bytes, including imported files.</summary>
    public const int MaxBytes = 8 * 1024 * 1024;
    private const int Version = 1;
    private const string Format = "ProceduralFlora.PresetLibrary";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        IgnoreReadOnlyProperties = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    private sealed class LibraryDocument
    {
        public LibraryDocument() { }
        public string? Format { get; set; }
        public int Version { get; set; }
        public List<LibraryPreset>? Entries { get; set; }
    }

    /// <summary>Creates a new named preset without sharing mutable generation settings with the source.</summary>
    /// <param name="name">User-facing name; surrounding whitespace is removed.</param>
    /// <param name="configuration">Complete desktop configuration to capture.</param>
    /// <returns>Validated snapshot with a new identifier and favorite disabled.</returns>
    public static LibraryPreset Create(string name, PlateConfiguration configuration)
    {
        var entry = new LibraryPreset(Guid.NewGuid(), NormalizeName(name), false, configuration);
        Validate(entry);
        return Copy(entry);
    }

    /// <summary>Normalizes an editable preset name and rejects empty, overlong or control-character names.</summary>
    /// <param name="name">Proposed user-facing name.</param>
    /// <returns>Trimmed valid name.</returns>
    /// <exception cref="InvalidDataException">The name is invalid.</exception>
    public static string NormalizeName(string name)
    {
        string result = name?.Trim() ?? "";
        if (result.Length is 0 or > NameLimit || result.Any(char.IsControl))
            throw new InvalidDataException($"Preset name must contain 1–{NameLimit} printable characters.");
        return result;
    }

    /// <summary>Creates a detached copy of a preset; RenderOptions is immutable and may be shared.</summary>
    /// <param name="entry">Source preset.</param>
    /// <returns>Preset with a new GenerationSettings object and unchanged identity.</returns>
    public static LibraryPreset Copy(LibraryPreset entry) => entry with
    {
        Configuration = entry.Configuration with { Settings = entry.Configuration.Settings.Clone() }
    };

    /// <summary>Checks metadata and the desktop-compatible configuration before saving or restoring.</summary>
    /// <param name="entry">Preset to validate.</param>
    /// <exception cref="InvalidDataException">Invalid identity, name, seed, configuration or unsupported desktop-only options.</exception>
    public static void Validate(LibraryPreset entry)
    {
        if (entry is null || entry.Id == Guid.Empty || NormalizeName(entry.Name) != entry.Name)
            throw new InvalidDataException("Invalid preset identity or name.");
        PlateHistoryStore.Validate(entry.Configuration);
        var s = entry.Configuration.Settings;
        var o = entry.Configuration.Options;
        var defaults = new RenderOptions();
        if (s.Seed.Length > SeedLimit || s.Seed.Trim() != s.Seed || s.Seed.Any(char.IsControl) ||
            s.Leafless != o.Leafless || o.Light != defaults.Light || o.HatchAngle != defaults.HatchAngle ||
            o.SeriesStages != defaults.SeriesStages)
            throw new InvalidDataException("Preset contains a seed or drawing options not supported by the desktop controls.");
    }

    /// <summary>Filters the library by element family and favorite state, sorting favorites first and names second.</summary>
    /// <param name="entries">Source entries; never modified.</param>
    /// <param name="family">Required family, or null for all families.</param>
    /// <param name="favoritesOnly">True to hide non-favorite entries.</param>
    /// <returns>Filtered list in stable display order.</returns>
    public static List<LibraryPreset> Filter(IEnumerable<LibraryPreset> entries, ElementType? family, bool favoritesOnly) =>
        entries.Where(e => (!family.HasValue || e.Configuration.Settings.Type == family.Value) && (!favoritesOnly || e.Favorite))
            .OrderByDescending(e => e.Favorite).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.Id).ToList();

    /// <summary>Merges a validated imported library without overwriting existing identifiers.</summary>
    /// <param name="existing">Current library, retained in its original order.</param>
    /// <param name="incoming">Imported entries; duplicate IDs within either input are invalid.</param>
    /// <returns>Detached combined list; incoming entries with an existing ID are skipped.</returns>
    /// <exception cref="InvalidDataException">Invalid input or combined capacity exceeded; inputs remain unchanged.</exception>
    public static List<LibraryPreset> Merge(IReadOnlyList<LibraryPreset> existing, IReadOnlyList<LibraryPreset> incoming)
    {
        ValidateList(existing);
        ValidateList(incoming);
        var ids = existing.Select(e => e.Id).ToHashSet();
        var combined = existing.Concat(incoming.Where(e => ids.Add(e.Id))).ToList();
        ValidateList(combined);
        return combined.Select(Copy).ToList();
    }

    /// <summary>Serializes a full portable library, without derived labels or computed vector properties.</summary>
    /// <param name="entries">Entries to serialize; identifiers must be unique.</param>
    /// <returns>UTF-8 JSON bytes, without a BOM.</returns>
    public static byte[] Serialize(IReadOnlyList<LibraryPreset> entries)
    {
        ValidateList(entries);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new LibraryDocument { Format = Format, Version = Version, Entries = entries.ToList() }, JsonOptions);
        if (bytes.Length > MaxBytes) throw new InvalidDataException("Library file exceeds the size limit.");
        return bytes;
    }

    /// <summary>Reads a portable library payload, checking its format, schema version and every entry.</summary>
    /// <param name="bytes">UTF-8 JSON payload, optionally starting with a UTF-8 BOM.</param>
    /// <returns>Independent list of validated entries.</returns>
    /// <exception cref="InvalidDataException">Unsupported format, invalid entries or oversized payload.</exception>
    /// <exception cref="JsonException">Malformed JSON.</exception>
    /// <param name="compatibilityWarning">Optional callback when a retired engine is restored as Legacy.</param>
    public static List<LibraryPreset> Deserialize(ReadOnlySpan<byte> bytes, Action<string>? compatibilityWarning = null)
    {
        if (bytes.Length > MaxBytes) throw new InvalidDataException("Library file exceeds the size limit.");
        if (bytes.StartsWith(new byte[] { 0xEF, 0xBB, 0xBF })) bytes = bytes[3..];
        using var shape = JsonDocument.Parse(bytes.ToArray());
        ValidateShape(shape.RootElement);
        var document = JsonSerializer.Deserialize<LibraryDocument>(bytes, RetiredEngineCompatibility.ReadOptions(JsonOptions, false, compatibilityWarning));
        if (document is null || document.Format != Format || document.Version != Version || document.Entries is null)
            throw new InvalidDataException("Unsupported preset library format or version.");
        ValidateList(document.Entries);
        return document.Entries;
    }

    /// <summary>Checks that version-one documents contain complete snapshots rather than silently defaulting missing controls.</summary>
    /// <param name="root">Parsed root of the portable JSON document.</param>
    private static void ValidateShape(JsonElement root)
    {
        RequireFields(root, "Format", "Version", "Entries");
        var entries = root.GetProperty("Entries");
        if (entries.ValueKind != JsonValueKind.Array || entries.GetArrayLength() > Capacity)
            throw new InvalidDataException("Invalid preset entries array.");
        foreach (var entry in entries.EnumerateArray())
        {
            RequireFields(entry, "Id", "Name", "Favorite", "Configuration");
            ValidateConfigurationShape(entry.GetProperty("Configuration"), allowComputedLight: false);
        }
    }

    /// <summary>Validates the common version-one plate snapshot shared by history and presets.</summary>
    /// <param name="config">Configuration object containing generation, view and drawing settings.</param>
    /// <param name="allowComputedLight">True for history documents written with computed vector properties.</param>
    internal static void ValidateConfigurationShape(JsonElement config, bool allowComputedLight)
    {
        RequireFields(config, "Settings", "View", "Azimuth", "Options");
        // Retired botanical-branch options are accepted only on read for v1 compatibility.
        CheckFields(config.GetProperty("Settings"), ["Type", "Seed", "Variant", "ClearTrunk", "CrownWidth",
            "WoodThickness", "Foliage", "MassSize", "Irregularity", "BranchDensity", "HeightScale", "LeafSizeScale",
            "Roughness", "Leafless", "Flowers", "Companions"], ["HarmonicBranches", "SmoothJunctions", "Architecture", "DevelopingOrgans", "MassEngine", "TuftsEnabled", "TuftCount"]);
        var options = config.GetProperty("Options");
        // The R17 additive field is optional for older v1 snapshots; its default is false.
        CheckFields(options, ["Layout", "Light", "Lighting", "Hatch", "HatchAngle", "ShadowFills", "FillThreshold",
            "Shading", "Shadows", "HatchSpacing", "TextureDensity", "Leafless", "Season", "LostEdges", "OutlineStyle",
            "ShowGround", "Dimensions", "Growth", "SeriesStages"], ["ShowScaleFigure", "DrawingStyle", "PlanStyle", "DetailLevel", "LocalSurfaceDepth"]);
        var light = options.GetProperty("Light");
        CheckFields(light, ["X", "Y", "Z"], allowComputedLight ? ["Length", "LengthSquared"] : []);
    }

    /// <summary>Rejects missing, duplicate or unrecognized fields in a version-one object.</summary>
    /// <param name="value">Object to inspect.</param>
    /// <param name="fields">Exact case-sensitive field names expected for the object.</param>
    internal static void RequireFields(JsonElement value, params string[] fields) => CheckFields(value, fields, []);

    /// <summary>Checks required and optional fields without allowing duplicate keys.</summary>
    /// <param name="value">JSON object to inspect.</param>
    /// <param name="required">Fields that must be present exactly once.</param>
    /// <param name="optional">Additional fields allowed at most once.</param>
    private static void CheckFields(JsonElement value, string[] required, string[] optional)
    {
        if (value.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Expected a configuration object.");
        var remaining = required.ToHashSet(StringComparer.Ordinal);
        var allowed = optional.ToHashSet(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject())
            if (!remaining.Remove(property.Name) && !allowed.Remove(property.Name))
                throw new InvalidDataException("Unexpected or duplicate field: " + property.Name);
        if (remaining.Count != 0) throw new InvalidDataException("Missing configuration fields: " + string.Join(", ", remaining));
    }

    /// <summary>Reads a file or returns an empty library if the file is absent.</summary>
    /// <param name="path">Library file path.</param>
    /// <returns>Validated entries; no writes are performed.</returns>
    /// <param name="compatibilityWarning">Optional callback when a retired engine is restored as Legacy.</param>
    public static List<LibraryPreset> Read(string path, Action<string>? compatibilityWarning = null)
    {
        try
        {
            using var stream = File.OpenRead(path);
            return Deserialize(ReadPayload(stream), compatibilityWarning);
        }
        catch (FileNotFoundException) { return []; }
        catch (DirectoryNotFoundException) { return []; }
    }

    /// <summary>Reads a stream without accepting more than the portable format's size limit.</summary>
    /// <param name="stream">Readable input positioned at the beginning of the JSON document; not disposed by this method.</param>
    /// <returns>Complete payload.</returns>
    public static byte[] ReadPayload(Stream stream)
    {
        using var output = new MemoryStream();
        byte[] buffer = new byte[8192];
        int count;
        while ((count = stream.Read(buffer, 0, buffer.Length)) != 0)
        {
            if (output.Length + count > MaxBytes) throw new InvalidDataException("Library file exceeds the size limit.");
            output.Write(buffer, 0, count);
        }
        return output.ToArray();
    }

    /// <summary>Validates and writes a library to a sibling temporary file before replacing the destination.</summary>
    /// <param name="path">Destination file path.</param>
    /// <param name="entries">Complete candidate library.</param>
    /// <remarks>Failed validation or serialization leaves an existing destination unchanged; assumes one desktop writer.</remarks>
    public static void Write(string path, IReadOnlyList<LibraryPreset> entries)
    {
        var bytes = Serialize(entries);
        path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, bytes);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    /// <summary>Validates every entry, the maximum count and identifier uniqueness.</summary>
    /// <param name="entries">Candidate library.</param>
    private static void ValidateList(IReadOnlyList<LibraryPreset> entries)
    {
        if (entries.Count > Capacity) throw new InvalidDataException($"Library limit: {Capacity} presets.");
        var ids = new HashSet<Guid>();
        foreach (var entry in entries)
        {
            Validate(entry);
            if (!ids.Add(entry.Id)) throw new InvalidDataException("Duplicate preset identifier.");
        }
    }
}
