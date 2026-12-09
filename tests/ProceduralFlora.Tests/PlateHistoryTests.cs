using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Tests;

/// <summary>Exercises the on-disk history contract using isolated temporary files.</summary>
public sealed class PlateHistoryTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ProceduralFlora-test-" + Guid.NewGuid().ToString("N"));
    private string HistoryPath => Path.Combine(_directory, "latest-plates.json");
    private static PlateConfiguration Entry(string seed, ViewKind view = ViewKind.Elevation) => new(
        new GenerationSettings { Seed = seed, Type = ElementType.BroadleafTree, Variant = Variant.Round, HeightScale = 1.3 },
        view, 72, new RenderOptions { Growth = 0.55, OutlineStyle = OutlineStyle.ClosedOutlines, Season = Season.Autumn,
            Lighting = LightMode.Sun, Hatch = HatchStyle.Engraving, Layout = SheetLayout.Stacked, ShadowFills = true, ShowScaleFigure = true, Dimensions = false });

    /// <summary>Checks that an absent history file yields an empty history.</summary>
    [Fact]
    public void MissingFileReturnsEmptyHistory() => Assert.Empty(PlateHistoryStore.Read(HistoryPath));

    /// <summary>Checks that saving and loading recovers the complete plate configuration.</summary>
    [Fact]
    public void FullConfigurationRoundTrips()
    {
        var expected = Entry("saved", ViewKind.Axonometric);
        PlateHistoryStore.Write(HistoryPath, [expected]);
        var actual = Assert.Single(PlateHistoryStore.Read(HistoryPath));
        Assert.Equal(expected.Settings.Seed, actual.Settings.Seed);
        Assert.Equal(expected.Settings.Variant, actual.Settings.Variant);
        Assert.Equal(expected.Settings.HeightScale, actual.Settings.HeightScale);
        Assert.Equal(expected.View, actual.View);
        Assert.Equal(expected.Azimuth, actual.Azimuth);
        Assert.Equal(expected.Options, actual.Options);
    }

    /// <summary>Checks that replacing a history slot preserves its position across reloads.</summary>
    [Fact]
    public void ExistingSlotReplacesWithoutReorderingAndIsPersisted()
    {
        List<PlateConfiguration> entries = [Entry("a"), Entry("b")];
        var replacement = Entry("b", ViewKind.Plan);
        Assert.Equal(1, PlateHistoryStore.Upsert(entries, replacement));
        PlateHistoryStore.Write(HistoryPath, entries);
        var actual = PlateHistoryStore.Read(HistoryPath);
        Assert.Equal(new[] { "a", "b" }, actual.Select(e => e.Settings.Seed));
        Assert.Equal(ViewKind.Plan, actual[1].View);
    }

    /// <summary>Checks the capacity limit when adding history entries.</summary>
    [Fact]
    public void HistoryRemainsBounded()
    {
        List<PlateConfiguration> entries = [];
        for (int i = 0; i < 15; i++) PlateHistoryStore.Upsert(entries, Entry("seed" + i));
        Assert.Equal(12, entries.Count);
        Assert.Equal("seed14", entries[0].Settings.Seed);
        Assert.Equal("seed3", entries[^1].Settings.Seed);
    }

    /// <summary>Checks that legacy history arrays acquire default drawing options on load.</summary>
    [Fact]
    public void LegacyArrayRestoresWithDefaultDrawingOptions()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(HistoryPath, "[{\"Seed\":\"legacy\",\"Type\":\"BroadleafTree\",\"Variant\":\"Round\",\"Leafless\":true}]");
        var entry = Assert.Single(PlateHistoryStore.Read(HistoryPath));
        Assert.Equal("legacy", entry.Settings.Seed);
        Assert.Equal(ViewKind.Elevation, entry.View);
        Assert.True(entry.Options.Leafless);
        Assert.False(entry.Options.Dimensions);
    }

    /// <summary>Checks that the saved growth slider survives view-specific growth adjustments.</summary>
    [Theory]
    [InlineData(ViewKind.Sheet, 1)]
    [InlineData(ViewKind.GrowthSeries, 1)]
    [InlineData(ViewKind.Plan, 0.55)]
    public void EffectiveGrowthDoesNotDiscardSavedSlider(ViewKind view, double effective)
    {
        var entry = Entry("growth", view);
        Assert.Equal(effective, entry.EffectiveOptions.Growth);
        Assert.Equal(0.55, entry.Options.Growth);
    }

    /// <summary>Checks that an invalid replacement preserves the previous history file.</summary>
    [Fact]
    public void InvalidReplacementLeavesPreviousFileUntouched()
    {
        PlateHistoryStore.Write(HistoryPath, [Entry("original")]);
        var before = File.ReadAllText(HistoryPath);
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Write(HistoryPath, [Entry("invalid") with { Azimuth = 900 }]));
        Assert.Equal(before, File.ReadAllText(HistoryPath));
        Assert.Single(Directory.GetFiles(_directory));
    }

    /// <summary>Checks that an unsupported history version is rejected.</summary>
    [Fact]
    public void UnsupportedVersionIsRejected()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(HistoryPath, "{\"Version\":999,\"Entries\":[]}");
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Read(HistoryPath));
    }

    /// <summary>Checks that writing an empty history clears previously saved entries.</summary>
    [Fact]
    public void EmptyHistoryReplacesExistingEntries()
    {
        PlateHistoryStore.Write(HistoryPath, [Entry("original")]);
        PlateHistoryStore.Write(HistoryPath, []);
        Assert.Empty(PlateHistoryStore.Read(HistoryPath));
        Assert.Single(Directory.GetFiles(_directory));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }
}
