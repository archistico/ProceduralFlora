using System.Globalization;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks how polyline closure is represented in DXF exports.</summary>
public sealed class DxfClosureTests
{
    private static List<Vec2> Ring() => [new(0, 0), new(10, 0), new(10, 10), new(0, 10), new(0, 0)];

    private static (string Code, string Value)[] Export(params Stroke[] strokes)
    {
        var plate = new Plate(strokes.ToList(), "", "", ViewKind.Elevation);
        var lines = DxfExporter.Export(plate, includeTitle: false).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(0, lines.Length % 2);
        return Enumerable.Range(0, lines.Length / 2).Select(i => (lines[i * 2], lines[i * 2 + 1])).ToArray();
    }

    private static Dictionary<string, string>[] Entities((string Code, string Value)[] pairs, string kind) =>
        pairs.Select((pair, i) => (pair, i)).Where(x => x.pair == ("0", kind))
            .Select(x => pairs.Skip(x.i + 1).TakeWhile(p => p.Code != "0").ToDictionary(p => p.Code, p => p.Value)).ToArray();

    /// <summary>Checks that a ring uses the DXF closure flag and writes its first vertex only once.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExplicitRing_UsesClosedFlagWithoutDuplicateVertex(bool reverse)
    {
        var ring = Ring();
        if (reverse) ring.Reverse();
        var stroke = new Stroke(ring, StrokeKind.Outline);
        Assert.True(stroke.IsClosed);
        var pairs = Export(stroke);
        Assert.Equal("1", Assert.Single(Entities(pairs, "POLYLINE"))["70"]);
        var vertices = Entities(pairs, "VERTEX");
        Assert.Equal(4, vertices.Length);
        Assert.Equal("1", vertices[2]["10"]);
        Assert.Equal("-1", vertices[2]["20"]);
        Assert.Equal("FLORA_OUTLINE", Assert.Single(Entities(pairs, "SEQEND"))["8"]);
        Assert.Equal(("0", "EOF"), pairs[^1]);
        var exported = vertices.Select(v => new Vec2(double.Parse(v["10"], CultureInfo.InvariantCulture) * Plate.UnitsPerMeter,
            -double.Parse(v["20"], CultureInfo.InvariantCulture) * Plate.UnitsPerMeter)).ToList();
        exported.Add(exported[0]);
        Assert.Equal(ring.ToArray(), exported.ToArray());
    }

    /// <summary>Checks that nearby endpoints do not cause an open path to close.</summary>
    [Fact]
    public void OpenAndAlmostClosedPaths_AreNotClosedImplicitly()
    {
        var line = Ring(); line[^1] = new(0, 1e-6);
        var stroke = new Stroke(line, StrokeKind.Outline);
        Assert.False(stroke.IsClosed);
        var pairs = Export(stroke);
        Assert.Equal("0", Assert.Single(Entities(pairs, "POLYLINE"))["70"]);
        var vertices = Entities(pairs, "VERTEX");
        Assert.Equal(5, vertices.Length);
        Assert.NotEqual(vertices[0]["20"], vertices[^1]["20"]);
    }

    /// <summary>Checks that retracing a segment does not qualify it as a ring.</summary>
    [Fact]
    public void RetracedSegment_IsNotAClosedRing()
    {
        var stroke = new Stroke([new(0, 0), new(10, 0), new(0, 0)], StrokeKind.Detail);
        Assert.False(stroke.IsClosed);
        var pairs = Export(stroke);
        Assert.Equal("0", Assert.Single(Entities(pairs, "POLYLINE"))["70"]);
        Assert.Equal(3, Entities(pairs, "VERTEX").Length);
    }

    /// <summary>Checks that repeated terminal vertices do not introduce extra closing edges.</summary>
    [Fact]
    public void RepeatedTerminalVertices_AreNotWrittenAsClosingEdges()
    {
        var ring = Ring(); ring.Add(ring[0]);
        var pairs = Export(new Stroke(ring, StrokeKind.Outline));
        Assert.Equal("1", Assert.Single(Entities(pairs, "POLYLINE"))["70"]);
        Assert.Equal(4, Entities(pairs, "VERTEX").Length);
    }

    /// <summary>Checks that occlusion leaves a gap in the exported polyline.</summary>
    [Fact]
    public void OccludedRing_ExportsAnOpenPathAndPreservesGap()
    {
        var drawing = new Drawing();
        drawing.Add(new Stroke(Ring(), StrokeKind.Outline, BoundaryRole.Silhouette));
        drawing.Occlude(new Polygon([new Vec2(2, -1), new(8, -1), new(8, 1), new(2, 1)]));
        var stroke = Assert.Single(drawing.Strokes);
        Assert.False(stroke.IsClosed);
        var pairs = Export(stroke);
        Assert.Equal("0", Assert.Single(Entities(pairs, "POLYLINE"))["70"]);
        var vertices = Entities(pairs, "VERTEX");
        Assert.Equal("0.8", vertices[0]["10"]);
        Assert.Equal("0.2", vertices[^1]["10"]);
    }

    /// <summary>Checks that a degenerate stroke produces no DXF entity.</summary>
    [Fact]
    public void DegenerateStroke_ProducesNoDxfEntity()
    {
        var pairs = Export(new Stroke([new(0, 0)], StrokeKind.Detail),
            new Stroke([new(1, 1), new(1, 1)], StrokeKind.Outline));
        Assert.Empty(Entities(pairs, "LINE"));
        Assert.Empty(Entities(pairs, "POLYLINE"));
    }

    /// <summary>Checks that sorting and translation retain the explicit closure of a path.</summary>
    [Fact]
    public void SortAndTranslate_PreserveExplicitClosure()
    {
        var stroke = new Stroke(Ring(), StrokeKind.Outline, BoundaryRole.Silhouette);
        var plate = new Plate([stroke], "", "", ViewKind.Elevation).Translate(new(20, -30));
        var moved = Assert.Single(StrokeSorter.Sort(plate.Strokes));
        Assert.True(moved.IsClosed);
        Assert.Equal(BoundaryRole.Silhouette, moved.Boundary);
        Assert.Equal("1", Assert.Single(Entities(Export(moved), "POLYLINE"))["70"]);
    }
}
