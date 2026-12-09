using System.Text.Json.Nodes;
using ProceduralFlora.Export;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Tests;

/// <summary>R12 regression checks for local export paths and versioned history snapshots.</summary>
public sealed class PreflightTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "flora-r12-" + Guid.NewGuid().ToString("N"));
    private string HistoryPath => Path.Combine(_directory, "history.json");

    /// <summary>Writes a valid version-one history and returns its editable JSON representation.</summary>
    /// <returns>Parsed independent history document.</returns>
    private JsonNode WriteHistory()
    {
        PlateHistoryStore.Write(HistoryPath, [new PlateConfiguration(new GenerationSettings { Seed = "sample" }, ViewKind.Plan, 45, new RenderOptions())]);
        return JsonNode.Parse(File.ReadAllText(HistoryPath))!;
    }

    /// <summary>Version-one history must not silently default a missing field.</summary>
    /// <param name="section">Nested configuration section, or empty for the configuration itself.</param>
    /// <param name="field">Required field to remove.</param>
    [Theory]
    [InlineData("", "Options")]
    [InlineData("", "Azimuth")]
    [InlineData("Settings", "Seed")]
    [InlineData("Settings", "HeightScale")]
    [InlineData("Options", "Growth")]
    [InlineData("Light", "Y")]
    public void MissingHistoryFieldIsRejected(string section, string field)
    {
        var root = WriteHistory();
        var config = root["Entries"]![0]!;
        var target = section switch
        {
            "" => config,
            "Light" => config["Options"]!["Light"]!,
            _ => config[section]!,
        };
        Assert.True(target.AsObject().Remove(field));
        string corrupt = root.ToJsonString();
        File.WriteAllText(HistoryPath, corrupt);
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Read(HistoryPath));
        Assert.Equal(corrupt, File.ReadAllText(HistoryPath));
    }

    /// <summary>Historical computed light properties may be absent without changing the reconstructed vector.</summary>
    [Fact]
    public void HistoryAcceptsLightWithoutComputedProperties()
    {
        var root = WriteHistory();
        var light = root["Entries"]![0]!["Options"]!["Light"]!.AsObject();
        light.Remove("Length");
        light.Remove("LengthSquared");
        File.WriteAllText(HistoryPath, root.ToJsonString());
        Assert.Equal(new RenderOptions().Light, Assert.Single(PlateHistoryStore.Read(HistoryPath)).Options.Light);
    }

    /// <summary>Duplicate JSON keys cannot silently replace a versioned history value.</summary>
    [Fact]
    public void DuplicateHistoryFieldIsRejected()
    {
        var root = WriteHistory();
        string corrupt = root.ToJsonString().Replace("\"Azimuth\":45", "\"Azimuth\":45,\"Azimuth\":90");
        Assert.NotEqual(root.ToJsonString(), corrupt);
        File.WriteAllText(HistoryPath, corrupt);
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Read(HistoryPath));
    }

    /// <summary>A corrupt legacy entry beyond the display capacity still invalidates the input.</summary>
    [Fact]
    public void InvalidLegacyTailIsRejected()
    {
        Directory.CreateDirectory(_directory);
        string entries = string.Join(",", Enumerable.Range(0, PlateHistoryStore.Capacity).Select(i => "{\"Seed\":\"legacy" + i + "\"}"));
        File.WriteAllText(HistoryPath, "[" + entries + ",null]");
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Read(HistoryPath));
    }

    /// <summary>Versioned history exceeding the documented capacity is rejected rather than silently truncated.</summary>
    [Fact]
    public void ExcessVersionedEntriesAreRejected()
    {
        var root = WriteHistory();
        var array = root["Entries"]!.AsArray();
        for (int i = 0; i < PlateHistoryStore.Capacity; i++) array.Add(array[0]!.DeepClone());
        File.WriteAllText(HistoryPath, root.ToJsonString());
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Read(HistoryPath));
    }

    /// <summary>Relative path aliases cannot route SVG and DXF to the same file.</summary>
    [Fact]
    public void DuplicateExportDestinationsAreRejected()
    {
        string path = Path.Combine(_directory, "drawing.svg");
        Assert.Throws<InvalidDataException>(() => ExportPaths.Validate(path, Path.Combine(_directory, ".", "drawing.svg")));
        Assert.False(Directory.Exists(_directory));
    }

    /// <summary>Both persistent data paths are reserved for desktop and CLI operations.</summary>
    /// <param name="library">True for the permanent preset library, false for history.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ActiveDataPathsAreRejected(bool library) => Assert.Throws<InvalidDataException>(() =>
        ExportPaths.Validate(library ? ExportPaths.LibraryPath : ExportPaths.HistoryPath));

    /// <summary>Distinct ordinary output paths pass validation without writing files.</summary>
    [Fact]
    public void DistinctPathsAreAccepted()
    {
        ExportPaths.Validate(Path.Combine(_directory, "drawing.svg"), Path.Combine(_directory, "drawing.dxf"));
        Assert.False(Directory.Exists(_directory));
    }

    /// <summary>Removes the isolated test fixture.</summary>
    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }
}
