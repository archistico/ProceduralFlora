using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ProceduralFlora.Cli;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Verifies the configuration boundary and persisted engine settings.</summary>
public sealed class FoliageMassSettingsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "Flora-mass-settings-" + Guid.NewGuid().ToString("N"));
    private string HistoryPath => Path.Combine(_directory, "history.json");
    private static PlateConfiguration Configuration(GenerationSettings? settings = null) => new(
        settings ?? new GenerationSettings { Seed = "mass-settings" }, ViewKind.Elevation, 0, new RenderOptions());

    private static GenerationSettings Enhanced() => new()
    {
        Seed = "mass-settings", MassEngine = FoliageMassEngine.LegacyEnhanced
    };

    private static void AssertEnhanced(GenerationSettings settings)
    {
        Assert.Equal(FoliageMassEngine.LegacyEnhanced, settings.MassEngine);
    }

    private static void AssertDefaults(GenerationSettings settings)
    {
        Assert.Equal(FoliageMassEngine.Legacy, settings.MassEngine);
    }

    private static void RemoveNewFields(JsonNode settings)
    {
        var obj = settings.AsObject();
        foreach (var name in new[] { "MassEngine" }) obj.Remove(name);
    }

    /// <summary>Default and cloned engine selections remain independent.</summary>
    [Fact]
    public void DefaultsAndCloneRetainIndependentEngine()
    {
        AssertDefaults(new GenerationSettings());
        var settings = Enhanced();
        var clone = settings.Clone();
        AssertEnhanced(clone);
        clone.MassEngine = FoliageMassEngine.Legacy;
        AssertEnhanced(settings);
    }

    /// <summary>Portable presets retain enhanced choices and detach mutable snapshots.</summary>
    [Fact]
    public void PresetRoundTripPreservesEngine()
    {
        var source = Enhanced();
        var preset = PresetLibraryStore.Create("Enhanced", Configuration(source));
        source.MassEngine = FoliageMassEngine.Legacy;
        var result = Assert.Single(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([preset])));
        AssertEnhanced(result.Configuration.Settings);
        Assert.Equal(preset.Id, result.Id);
        var copy = PresetLibraryStore.Copy(result);
        copy.Configuration.Settings.MassEngine = FoliageMassEngine.Legacy;
        AssertEnhanced(result.Configuration.Settings);
    }

    /// <summary>Version-one history preserves all fields through disk persistence.</summary>
    [Fact]
    public void HistoryRoundTripPreservesEngine()
    {
        PlateHistoryStore.Write(HistoryPath, [Configuration(Enhanced())]);
        AssertEnhanced(Assert.Single(PlateHistoryStore.Read(HistoryPath)).Settings);
    }

    /// <summary>Both old version-one snapshots and the older history array get legacy defaults.</summary>
    [Fact]
    public void OldSnapshotsDefaultToLegacy()
    {
        var entry = PresetLibraryStore.Create("Legacy", Configuration());
        var library = JsonNode.Parse(PresetLibraryStore.Serialize([entry]))!;
        RemoveNewFields(library["Entries"]![0]!["Configuration"]!["Settings"]!);
        AssertDefaults(Assert.Single(PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(library.ToJsonString()))).Configuration.Settings);
        PlateHistoryStore.Write(HistoryPath, [Configuration()]);
        var history = JsonNode.Parse(File.ReadAllText(HistoryPath))!;
        RemoveNewFields(history["Entries"]![0]!["Settings"]!);
        File.WriteAllText(HistoryPath, history.ToJsonString());
        AssertDefaults(Assert.Single(PlateHistoryStore.Read(HistoryPath)).Settings);
        File.WriteAllText(HistoryPath, "[{\"Seed\":\"old\",\"Type\":\"BroadleafTree\"}]");
        AssertDefaults(Assert.Single(PlateHistoryStore.Read(HistoryPath)).Settings);
    }

    /// <summary>Invalid engine and family settings are rejected.</summary>
    [Fact]
    public void InvalidEngineAndFamilyAreRejected()
    {
        foreach (var settings in new[]
        {
            new GenerationSettings { MassEngine = (FoliageMassEngine)42 },
            new GenerationSettings { Type = ElementType.PineTree, MassEngine = FoliageMassEngine.LegacyEnhanced },
            new GenerationSettings { Type = ElementType.PalmTree, MassEngine = FoliageMassEngine.LegacyEnhanced },
        })
        {
            Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Validate(Configuration(settings)));
            Assert.Throws<InvalidDataException>(() => PresetLibraryStore.Create("Invalid", Configuration(settings)));
        }
        PlateHistoryStore.Write(HistoryPath, [Configuration()]);
        var original = File.ReadAllText(HistoryPath);
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Write(HistoryPath, [Configuration(new GenerationSettings { MassEngine = (FoliageMassEngine)42 })]));
        Assert.Equal(original, File.ReadAllText(HistoryPath));
    }

    /// <summary>Strict version-one shape checks still reject duplicate new fields.</summary>
    [Fact]
    public void DuplicateNewFieldsAreRejected()
    {
        var payload = Encoding.UTF8.GetString(PresetLibraryStore.Serialize([PresetLibraryStore.Create("Enhanced", Configuration(Enhanced()))]));
        foreach (var field in new[] { "MassEngine" })
        {
            var duplicate = payload.Replace($"\"{field}\":", $"\"{field}\": null, \"{field}\":", StringComparison.Ordinal);
            Assert.NotEqual(payload, duplicate);
            Assert.Throws<InvalidDataException>(() => PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(duplicate)));
        }
    }

    /// <summary>Normal CLI configuration parsing is strict and separate from the laboratory.</summary>
    [Fact]
    public void CliSettingsAreStrictAndIsolated()
    {
        AssertDefaults(CliParser.Parse(["--seed", "test"]).Command!.Configuration!.Settings);
        AssertEnhanced(CliParser.Parse(["--massengine", "LegacyEnhanced"]).Command!.Configuration!.Settings);
        Assert.False(CliParser.Parse(["--massengine", "invalid"]).Success);
        Assert.False(CliParser.Parse(["--type", "PineTree", "--massengine", "LegacyEnhanced"]).Success);
        Assert.False(CliParser.Parse(["--masstemplate", "all", "--massprofile", "tree", "--notufts"]).Success);
        Assert.False(CliParser.Parse(["--massnotufts"]).Success);
        Assert.False(CliParser.Parse(["--masstemplate", "all", "--massengine", "Legacy"]).Success);
        Assert.False(CliParser.Parse(["--masstemplate", "all", "--massprofile", "tree", "--masstufts", "3"]).Success);
        Assert.False(CliParser.Parse(["--tuftcount", "3"]).Success);
        Assert.False(CliParser.Parse(["--notufts"]).Success);
        Assert.False(CliParser.Parse(["--masstemplate", "all", "--massprofile", "tufts"]).Success);
        Assert.False(CliParser.Parse(["--masstemplate", "all", "--massprofile", "tree"]).Success);
    }

    /// <summary>Legacy default and explicit Legacy selection produce identical vector output.</summary>
    [Fact]
    public void LegacyDrawingMatchesExplicitLegacy()
    {
        var baseline = new GenerationSettings { Seed = "Quercolia ventosa", Variant = Variant.Round };
        var dormant = baseline.Clone();
        dormant.MassEngine = FoliageMassEngine.Legacy;
        var first = FloraFactory.Create(baseline);
        var second = FloraFactory.Create(dormant);
        var options = new RenderOptions { DrawingStyle = DrawingStyle.ArchitecturalEngraving, Dimensions = false };
        foreach (var view in new[] { ViewKind.Elevation, ViewKind.Plan, ViewKind.Axonometric })
        {
            var camera = Camera.For(view, 25);
            var a = SceneRenderer.Render(first, camera, options);
            var b = SceneRenderer.Render(second, camera, options);
            Assert.Equal(SvgExporter.Export(a), SvgExporter.Export(b));
            Assert.Equal(DxfExporter.Export(a), DxfExporter.Export(b));
        }
    }

    /// <summary>Old settings are accepted but retired fields never appear in new snapshots.</summary>
    [Fact]
    public void RetiredFieldsAreReadOnlyCompatibility()
    {
        var entry = PresetLibraryStore.Create("Enhanced", Configuration(Enhanced()));
        var library = JsonNode.Parse(PresetLibraryStore.Serialize([entry]))!;
        var fields = library["Entries"]![0]!["Configuration"]!["Settings"]!.AsObject();
        fields["TuftsEnabled"] = true;
        fields["TuftCount"] = 9;
        var restored = Assert.Single(PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(library.ToJsonString())));
        AssertEnhanced(restored.Configuration.Settings);
        var rewritten = Encoding.UTF8.GetString(PresetLibraryStore.Serialize([restored]));
        Assert.DoesNotContain("TuftsEnabled", rewritten);
        Assert.DoesNotContain("TuftCount", rewritten);
        PlateHistoryStore.Write(HistoryPath, [Configuration(Enhanced())]);
        var history = JsonNode.Parse(File.ReadAllText(HistoryPath))!;
        history["Entries"]![0]!["Settings"]!["TuftsEnabled"] = false;
        history["Entries"]![0]!["Settings"]!["TuftCount"] = 3;
        File.WriteAllText(HistoryPath, history.ToJsonString());
        var configuration = Assert.Single(PlateHistoryStore.Read(HistoryPath));
        AssertEnhanced(configuration.Settings);
        PlateHistoryStore.Write(HistoryPath, [configuration]);
        Assert.DoesNotContain("TuftCount", File.ReadAllText(HistoryPath));
        Assert.DoesNotContain("TuftsEnabled", File.ReadAllText(HistoryPath));
    }

    /// <summary>Releases only this test's temporary history directory.</summary>
    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }
    /// <summary>Enhanced composition snapshots survive preset and history persistence.</summary>
    [Fact]
    public void EnhancedCompositionRoundTrips()
    {
        var config = Configuration(new GenerationSettings { Type = ElementType.Composition,
            MassEngine = FoliageMassEngine.LegacyEnhanced });
        var preset = PresetLibraryStore.Create("Enhanced composition", config);
        var restored = Assert.Single(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([preset]))).Configuration.Settings;
        Assert.Equal(ElementType.Composition, restored.Type);
        Assert.Equal(FoliageMassEngine.LegacyEnhanced, restored.MassEngine);
        PlateHistoryStore.Write(HistoryPath, [config]);
        restored = Assert.Single(PlateHistoryStore.Read(HistoryPath)).Settings;
        Assert.Equal(ElementType.Composition, restored.Type);
        Assert.Equal(FoliageMassEngine.LegacyEnhanced, restored.MassEngine);
    }

    /// <summary>Retired named engines load as Legacy with a warning and without touching the original preset file.</summary>
    [Fact]
    public void RetiredPresetLoadsWithoutRewriting()
    {
        Directory.CreateDirectory(_directory);
        string path = Path.Combine(_directory, "old-library.json");
        var preset = PresetLibraryStore.Create("Historic preset", Configuration(Enhanced()));
        var json = JsonNode.Parse(PresetLibraryStore.Serialize([preset]))!;
        var settings = json["Entries"]![0]!["Configuration"]!["Settings"]!;
        settings["MassEngine"] = "Catalog";
        settings["TuftsEnabled"] = true;
        settings["TuftCount"] = 9;
        File.WriteAllText(path, json.ToJsonString());
        var original = File.ReadAllBytes(path);
        var warnings = new List<string>();
        var result = Assert.Single(PresetLibraryStore.Read(path, warnings.Add));
        AssertDefaults(result.Configuration.Settings);
        Assert.Equal(preset.Id, result.Id);
        Assert.Equal(preset.Name, result.Name);
        Assert.Contains("Catalog engine removed in LE08", Assert.Single(warnings));
        Assert.Equal(original, File.ReadAllBytes(path));
        Assert.DoesNotContain("TuftCount", Encoding.UTF8.GetString(PresetLibraryStore.Serialize([result])));
        settings["MassEngine"] = 1;
        Assert.Throws<JsonException>(() => PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(json.ToJsonString())));
    }

    /// <summary>Both historic history shapes use the compatibility reader without persisting a migration.</summary>
    [Fact]
    public void RetiredHistoryLoadsWithoutRewriting()
    {
        PlateHistoryStore.Write(HistoryPath, [Configuration(Enhanced())]);
        var json = JsonNode.Parse(File.ReadAllText(HistoryPath))!;
        json["Entries"]![0]!["Settings"]!["MassEngine"] = "Catalog";
        foreach (string payload in new[] { json.ToJsonString(), "[{\"Seed\":\"old\",\"Type\":\"BroadleafTree\",\"MassEngine\":1}]" })
        {
            File.WriteAllText(HistoryPath, payload);
            var warnings = new List<string>();
            AssertDefaults(Assert.Single(PlateHistoryStore.Read(HistoryPath, warnings.Add)).Settings);
            Assert.Contains("Catalog engine removed in LE08", Assert.Single(warnings));
            Assert.Equal(payload, File.ReadAllText(HistoryPath));
        }
    }

    /// <summary>The retired CLI name is rejected with a stable diagnostic; enum identifiers are not renumbered.</summary>
    [Fact]
    public void RetiredCliEngineIsRejectedWithoutRenumbering()
    {
        Assert.Equal(0, (int)FoliageMassEngine.Legacy);
        Assert.Equal(2, (int)FoliageMassEngine.LegacyEnhanced);
        Assert.Equal(new[] { FoliageMassEngine.Legacy, FoliageMassEngine.LegacyEnhanced }, Enum.GetValues<FoliageMassEngine>());
        var parsed = CliParser.Parse(["--massengine", "Catalog"]);
        Assert.False(parsed.Success);
        Assert.Equal("Catalog engine removed in LE08; use Legacy or LegacyEnhanced", parsed.Error);
        Assert.False(CliParser.Parse(["--massengine", "1"]).Success);
    }
}
