using System.Text;
using System.Text.Json;
using ProceduralFlora.Export;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Exercises the portable library contract with isolated files and no desktop dependencies.</summary>
public sealed class PresetLibraryTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ProceduralFlora-library-" + Guid.NewGuid().ToString("N"));
    private string LibraryPath => Path.Combine(_directory, "preset-library.json");

    /// <summary>Creates a non-default configuration to verify that persistence retains drawing controls.</summary>
    /// <param name="type">Element family used by the configuration.</param>
    /// <returns>Desktop-compatible snapshot with a fixed seed.</returns>
    private static PlateConfiguration Configuration(ElementType type = ElementType.BroadleafTree) => new(
        new GenerationSettings { Type = type, Seed = "Quercolia ventosa", Variant = Variant.Auto, HeightScale = 1.3, Foliage = 0.21, Flowers = true },
        ViewKind.Axonometric, 72, new RenderOptions { Growth = 0.55, OutlineStyle = OutlineStyle.ClosedOutlines, Season = Season.Autumn,
            Lighting = LightMode.Sun, Hatch = HatchStyle.Engraving, Layout = SheetLayout.Stacked, ShadowFills = true, ShowScaleFigure = true, Dimensions = false });

    private static LibraryPreset Entry(string name, ElementType type = ElementType.BroadleafTree, bool favorite = false) =>
        PresetLibraryStore.Create(name, Configuration(type)) with { Favorite = favorite };

    /// <summary>Checks that loading an absent library yields no entries.</summary>
    [Fact]
    public void MissingFileIsEmpty() => Assert.Empty(PresetLibraryStore.Read(LibraryPath));

    /// <summary>Checks that a saved preset retains its identity, metadata and drawing configuration.</summary>
    [Fact]
    public void RoundTripRetainsIdentityMetadataAndConfiguration()
    {
        var expected = Entry("Érable — 秋", favorite: true);
        PresetLibraryStore.Write(LibraryPath, [expected]);
        var actual = Assert.Single(PresetLibraryStore.Read(LibraryPath));
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.Name, actual.Name);
        Assert.True(actual.Favorite);
        Assert.Equal(expected.Configuration.Settings.Seed, actual.Configuration.Settings.Seed);
        Assert.Equal(expected.Configuration.Settings.Type, actual.Configuration.Settings.Type);
        Assert.Equal(expected.Configuration.Settings.HeightScale, actual.Configuration.Settings.HeightScale);
        Assert.Equal(expected.Configuration.Settings.Foliage, actual.Configuration.Settings.Foliage);
        Assert.Equal(expected.Configuration.Settings.Flowers, actual.Configuration.Settings.Flowers);
        Assert.Equal(expected.Configuration.View, actual.Configuration.View);
        Assert.Equal(expected.Configuration.Azimuth, actual.Configuration.Azimuth);
        Assert.Equal(expected.Configuration.Options, actual.Configuration.Options);
    }

    /// <summary>Checks that separate presets can share a name and a seed.</summary>
    [Fact]
    public void SameSeedAndNameDoNotCollapseEntries()
    {
        var a = Entry("same");
        var b = Entry("same");
        Assert.NotEqual(a.Id, b.Id);
        Assert.Equal(2, PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([a, b])).Count);
    }

    /// <summary>Checks that new presets and copies own independent generation settings.</summary>
    [Fact]
    public void CreateAndCopyDetachMutableGenerationSettings()
    {
        var source = Configuration();
        var preset = PresetLibraryStore.Create("  Sample  ", source);
        source.Settings.Seed = "changed";
        var copy = PresetLibraryStore.Copy(preset);
        copy.Configuration.Settings.Seed = "copy changed";
        Assert.Equal("Sample", preset.Name);
        Assert.Equal("Quercolia ventosa", preset.Configuration.Settings.Seed);
        Assert.Equal(preset.Id, copy.Id);
    }

    /// <summary>Checks rejection of invalid preset names.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a\nb")]
    public void InvalidNamesAreRejected(string name) => Assert.Throws<InvalidDataException>(() => Entry(name));

    /// <summary>Checks the length limit on preset names.</summary>
    [Fact]
    public void NameLengthIsBounded()
    {
        Assert.Equal(PresetLibraryStore.NameLimit, Entry(new string('x', PresetLibraryStore.NameLimit)).Name.Length);
        Assert.Throws<InvalidDataException>(() => Entry(new string('x', PresetLibraryStore.NameLimit + 1)));
    }

    /// <summary>Checks the combined effects of the family and favourite filters.</summary>
    [Theory]
    [InlineData(false, false, 3)]
    [InlineData(true, false, 2)]
    [InlineData(false, true, 2)]
    [InlineData(true, true, 1)]
    public void FamilyAndFavoriteFiltersCompose(bool favorite, bool broadleaf, int count)
    {
        var a = Entry("Zebra", favorite: true);
        var b = Entry("Apple");
        var c = Entry("Cedar", ElementType.ConiferTree, true);
        var filtered = PresetLibraryStore.Filter([a, b, c], broadleaf ? ElementType.BroadleafTree : null, favorite);
        Assert.Equal(count, filtered.Count);
        Assert.Equal(broadleaf ? a.Id : c.Id, filtered[0].Id);
    }

    /// <summary>Checks that a merge retains local entries with matching IDs and copies new entries.</summary>
    [Fact]
    public void MergeKeepsLocalVersionOfExistingIdAndCopiesNewEntries()
    {
        var local = Entry("local");
        var incoming = Entry("incoming", ElementType.Pebble);
        var merged = PresetLibraryStore.Merge([local], [local with { Name = "remote" }, incoming]);
        Assert.Equal(2, merged.Count);
        Assert.Equal("local", merged[0].Name);
        incoming.Configuration.Settings.Seed = "edited";
        Assert.Equal("Quercolia ventosa", merged[1].Configuration.Settings.Seed);
    }

    /// <summary>Checks that duplicate preset identifiers invalidate a library document.</summary>
    [Fact]
    public void DuplicateIdsWithinDocumentAreRejected()
    {
        var entry = Entry("one");
        Assert.Throws<InvalidDataException>(() => PresetLibraryStore.Serialize([entry, entry]));
        Assert.Throws<InvalidDataException>(() => PresetLibraryStore.Merge([], [entry, entry]));
    }

    /// <summary>Checks that merging past capacity preserves existing presets.</summary>
    [Fact]
    public void MergeDoesNotEvictWhenCapacityExceeded()
    {
        var existing = Enumerable.Range(0, PresetLibraryStore.Capacity).Select(i => Entry("preset " + i)).ToList();
        Assert.Throws<InvalidDataException>(() => PresetLibraryStore.Merge(existing, [Entry("overflow")]));
        Assert.Equal(PresetLibraryStore.Capacity, existing.Count);
    }

    /// <summary>Checks rejection of unsupported library document envelopes.</summary>
    [Theory]
    [InlineData("{\"Format\":\"ProceduralFlora.PresetLibrary\",\"Version\":2,\"Entries\":[]}")]
    [InlineData("{\"Version\":1,\"Entries\":[]}")]
    [InlineData("{\"Format\":\"ProceduralFlora.PresetLibrary\",\"Version\":1}")]
    public void UnsupportedEnvelopesAreRejected(string json) =>
        Assert.Throws<InvalidDataException>(() => PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(json)));

    /// <summary>Checks that a configuration missing required settings is rejected.</summary>
    [Fact]
    public void IncompleteSettingsAreRejectedRatherThanDefaulted()
    {
        var document = System.Text.Json.Nodes.JsonNode.Parse(Encoding.UTF8.GetString(PresetLibraryStore.Serialize([Entry("valid")])))!;
        document["Entries"]![0]!["Configuration"]!["Settings"]!.AsObject().Remove("Foliage");
        Assert.Throws<InvalidDataException>(() => PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(document.ToJsonString())));
    }

    /// <summary>Checks that an empty library survives serialization.</summary>
    [Fact]
    public void EmptyLibraryRoundTrips()
    {
        Assert.Empty(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([])));
    }

    /// <summary>Checks that a truncated JSON object raises a JSON parsing exception.</summary>
    [Fact]
    public void MalformedJsonIsRejected() => Assert.ThrowsAny<JsonException>(() => PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes("{")));

    /// <summary>Checks that an invalid configuration leaves the existing library intact.</summary>
    [Fact]
    public void InvalidConfigurationDoesNotReplaceExistingLibrary()
    {
        var entry = Entry("valid");
        PresetLibraryStore.Write(LibraryPath, [entry]);
        var bytes = File.ReadAllBytes(LibraryPath);
        var invalid = entry with { Configuration = entry.Configuration with { Azimuth = 999 } };
        Assert.Throws<InvalidDataException>(() => PresetLibraryStore.Write(LibraryPath, [invalid]));
        Assert.Equal(bytes, File.ReadAllBytes(LibraryPath));
        Assert.Single(Directory.GetFiles(_directory));
    }

    /// <summary>Checks that saving rejects a growth-series length unsupported by the desktop.</summary>
    [Fact]
    public void NonDesktopOptionsAreNotSilentlyDiscarded()
    {
        var entry = Entry("custom");
        var invalid = entry with { Configuration = entry.Configuration with { Options = entry.Configuration.Options with { SeriesStages = 6 } } };
        Assert.Throws<InvalidDataException>(() => PresetLibraryStore.Serialize([invalid]));
    }

    /// <summary>Checks that a payload exceeding the library size limit is rejected.</summary>
    [Fact]
    public void OversizedPayloadIsRejected()
    {
        using var stream = new MemoryStream(new byte[PresetLibraryStore.MaxBytes + 1]);
        Assert.Throws<InvalidDataException>(() => PresetLibraryStore.ReadPayload(stream));
    }

    /// <summary>Checks that the reader accepts a UTF-8 byte order mark.</summary>
    [Fact]
    public void Utf8BomIsAccepted()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. PresetLibraryStore.Serialize([Entry("bom")])];
        Assert.Equal("bom", Assert.Single(PresetLibraryStore.Deserialize(bytes)).Name);
    }

    /// <summary>Checks that clearing the preset library preserves plate history.</summary>
    [Fact]
    public void RemovingAllPresetsDoesNotTouchHistory()
    {
        var history = Path.Combine(_directory, "latest-plates.json");
        PlateHistoryStore.Write(history, [Configuration()]);
        var original = File.ReadAllBytes(history);
        PresetLibraryStore.Write(LibraryPath, [Entry("saved")]);
        PresetLibraryStore.Write(LibraryPath, []);
        Assert.Empty(PresetLibraryStore.Read(LibraryPath));
        Assert.Equal(original, File.ReadAllBytes(history));
    }

    /// <summary>Checks that exporting from an imported preset reproduces the original vectors.</summary>
    [Fact]
    public void PortableRoundTripReproducesVectorExport()
    {
        var original = Entry("stone", ElementType.Pebble).Configuration;
        var restored = Assert.Single(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([PresetLibraryStore.Create("stone", original)]))).Configuration;
        static string Render(PlateConfiguration c) => SvgExporter.Export(SceneRenderer.Render(FloraFactory.Create(c.Settings), Camera.For(c.View, c.Azimuth), c.EffectiveOptions));
        Assert.Equal(Render(original), Render(restored));
    }

    /// <summary>Removes the isolated test directory, if any file was created.</summary>
    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }
}
