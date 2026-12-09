using System.Text;
using System.Xml.Linq;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Regression cases for serializer and persistence hardening in R11.</summary>
public sealed class ConsolidationTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "flora-r11-" + Guid.NewGuid().ToString("N"));
    private string HistoryPath => Path.Combine(_directory, "history.json");

    /// <summary>Creates a small annotated drawing without depending on generator morphology.</summary>
    /// <param name="text">Text used as title and label.</param>
    /// <returns>Plate with one line and one annotation.</returns>
    private static Plate Sample(string text) => new(
        [new Stroke([new Vec2(0, 0), new Vec2(10, -20)], StrokeKind.Outline)], text, "Subtitle", ViewKind.Elevation,
        [new PlateLabel(new Vec2(5, 5), text, 1)]);

    /// <summary>DXF text cannot introduce line breaks into group-code pairs.</summary>
    [Fact]
    public void DxfTextRemainsOneGroupValue()
    {
        var lines = DxfExporter.Export(Sample("A\r\nB\tC\0D")).Split('\n');
        Assert.Equal("", lines[^1]);
        Assert.Equal(0, (lines.Length - 1) % 2);
        var groups = Enumerable.Range(0, (lines.Length - 1) / 2).Select(i => (Code: lines[2 * i], Value: lines[2 * i + 1])).ToArray();
        Assert.All(groups, pair => Assert.True(int.TryParse(pair.Code, out _)));
        Assert.Contains(("1", "A  B C D"), groups);
        Assert.Contains(("1", "A  B C D - Subtitle"), groups);
        Assert.Equal(("0", "EOF"), groups[^1]);
    }

    /// <summary>Forbidden XML controls are replaced without losing valid non-BMP characters.</summary>
    [Fact]
    public void SvgRetainsValidUnicodeAndReplacesInvalidCharacters()
    {
        var doc = XDocument.Parse(SvgExporter.Export(Sample("A\0B\u0001 🌿 & <")));
        XNamespace svg = "http://www.w3.org/2000/svg";
        Assert.Contains(doc.Descendants(svg + "text"), e => e.Value == "A\uFFFDB\uFFFD 🌿 & <");
    }

    /// <summary>Custom color text remains one attribute even if it contains XML metacharacters.</summary>
    [Fact]
    public void SvgColorDoesNotInjectAttributes()
    {
        const string ink = "x\" extra=\"value&<";
        var doc = XDocument.Parse(SvgExporter.Export(Sample("A"), new SvgOptions { Ink = ink, Paper = ink }));
        XNamespace svg = "http://www.w3.org/2000/svg";
        Assert.Contains(doc.Descendants(svg + "g"), e => (string?)e.Attribute("stroke") == ink);
        Assert.Contains(doc.Descendants(svg + "rect"), e => (string?)e.Attribute("fill") == ink);
        Assert.DoesNotContain(doc.Descendants(), e => e.Attribute("extra") != null);
    }

    /// <summary>Oversized history input is rejected without modifying the source file.</summary>
    [Fact]
    public void OversizedHistoryIsRejected()
    {
        Directory.CreateDirectory(_directory);
        using (var stream = File.Create(HistoryPath)) stream.SetLength(PlateHistoryStore.MaxBytes + 1L);
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Read(HistoryPath));
        Assert.Equal(PlateHistoryStore.MaxBytes + 1L, new FileInfo(HistoryPath).Length);
    }

    /// <summary>Oversized replacement data does not destroy a valid history.</summary>
    [Fact]
    public void OversizedHistoryWritePreservesOriginal()
    {
        PlateConfiguration Entry(string seed) => new(new GenerationSettings { Seed = seed }, ViewKind.Elevation, 0, new RenderOptions());
        PlateHistoryStore.Write(HistoryPath, [Entry("original")]);
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Write(HistoryPath, [Entry(new string('a', PlateHistoryStore.MaxBytes))]));
        Assert.Equal("original", Assert.Single(PlateHistoryStore.Read(HistoryPath)).Settings.Seed);
    }

    /// <summary>Old history arrays with a UTF-16 BOM remain readable.</summary>
    [Fact]
    public void HistoryRetainsBomCompatibility()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(HistoryPath, "[{\"Seed\":\"legacy\",\"Type\":\"BroadleafTree\",\"Variant\":\"Round\"}]", Encoding.Unicode);
        Assert.Equal("legacy", Assert.Single(PlateHistoryStore.Read(HistoryPath)).Settings.Seed);
    }

    /// <summary>Grid perimeter traversal preserves the expected nearest stroke and reversal.</summary>
    [Fact]
    public void SorterVisitsNearestEndpointsAcrossGridRings()
    {
        Stroke a = new([new Vec2(0, 0), new Vec2(1, 1)], StrokeKind.Outline);
        Stroke b = new([new Vec2(10, 10), new Vec2(2, 2)], StrokeKind.Detail);
        Stroke c = new([new Vec2(20, 20), new Vec2(21, 21)], StrokeKind.Hatch);
        var sorted = StrokeSorter.Sort([c, b, a]);
        Assert.Equal(new[] { StrokeKind.Outline, StrokeKind.Detail, StrokeKind.Hatch }, sorted.Select(s => s.Kind));
        Assert.Equal(new Vec2(2, 2), sorted[1].Points[0]);
    }

    /// <summary>Removes the isolated persistence fixture after each test.</summary>
    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }
}
