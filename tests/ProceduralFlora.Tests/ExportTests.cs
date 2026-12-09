using System.Xml.Linq;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks vector export structure, units and stroke preservation.</summary>
public sealed class ExportTests
{
    private static Plate Sample() => new(
        [new Stroke([new Vec2(0, 0), new Vec2(10, -20)], StrokeKind.Outline),
         new Stroke([new Vec2(10, -20), new Vec2(20, -10), new Vec2(30, 0)], StrokeKind.Detail)],
        "A & B", "Test", ViewKind.Elevation,
        [new PlateLabel(new Vec2(5, 5), "A < B & C", 1)]);

    /// <summary>Checks that SVG output parses as XML and retains strokes and text.</summary>
    [Fact]
    public void Svg_IsWellFormedXml_AndPreservesStrokesAndLabel()
    {
        var doc = XDocument.Parse(SvgExporter.Export(Sample(), new SvgOptions { OptimizeForPlotter = false }));
        XNamespace ns = "http://www.w3.org/2000/svg";
        Assert.Equal(ns + "svg", doc.Root!.Name);
        Assert.Equal(2, doc.Descendants(ns + "polyline").Count());
        Assert.Contains(doc.Descendants(ns + "text"), e => e.Value == "A < B & C");
    }

    /// <summary>Checks the coordinate orientation, units and end marker of the DXF file.</summary>
    [Fact]
    public void Dxf_UsesMetresAndYUp_AndTerminatesWithEof()
    {
        var lines = DxfExporter.Export(Sample(), includeTitle: false).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(0, lines.Length % 2);
        var pairs = Enumerable.Range(0, lines.Length / 2).Select(i => (Code: lines[2 * i], Value: lines[2 * i + 1])).ToArray();
        int line = Array.FindIndex(pairs, p => p == ("0", "LINE"));
        Assert.True(line >= 0);
        var entity = pairs.Skip(line + 1).TakeWhile(p => p.Code != "0").ToDictionary(p => p.Code, p => p.Value);
        Assert.Equal("FLORA_OUTLINE", entity["8"]);
        Assert.Equal("1", entity["11"]);
        Assert.Equal("2", entity["21"]);
        Assert.Equal(("0", "EOF"), pairs[^1]);
    }

    /// <summary>Checks that plotter sorting preserves the geometry of every stroke.</summary>
    [Fact]
    public void PlotterSorting_DoesNotLoseOrAlterStrokeGeometry()
    {
        var original = Sample().Strokes;
        var sorted = StrokeSorter.Sort(original);
        Assert.Equal(original.Count, sorted.Count);
        foreach (var s in original)
            Assert.Single(sorted, t => t.Kind == s.Kind &&
                (t.Points.SequenceEqual(s.Points) || t.Points.SequenceEqual(s.Points.AsEnumerable().Reverse())));
    }
}
