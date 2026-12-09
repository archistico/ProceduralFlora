using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Tests;

/// <summary>Checks polyline clipping at boundaries, seams and closely spaced intersections.</summary>
public sealed class RobustClippingTests
{
    private static Polygon Rect(double x, double y, double w, double h, bool reverse = false)
    {
        Vec2[] pts = [new(x, y), new(x + w, y), new(x + w, y + h), new(x, y + h)];
        if (reverse) Array.Reverse(pts);
        return new Polygon(pts);
    }

    private static double Length(IEnumerable<List<Vec2>> lines) => lines.Sum(p => PolyOps.Length(p));

    private static (List<List<Vec2>> Inside, List<List<Vec2>> Outside) Partition(
        IReadOnlyList<Vec2> line, Polygon poly, double expectedInside, double expectedOutside)
    {
        var inside = new List<List<Vec2>>();
        var outside = new List<List<Vec2>>();
        Clip.Split(line, poly, inside, outside);
        Assert.Equal(expectedInside, Length(inside), 7);
        Assert.Equal(expectedOutside, Length(outside), 7);
        Assert.Equal(PolyOps.Length(line), Length(inside) + Length(outside), 7);
        Assert.All(inside.Concat(outside), piece =>
        {
            Assert.True(piece.Count >= 2);
            for (int i = 1; i < piece.Count; i++) Assert.True(piece[i].DistanceTo(piece[i - 1]) > 0);
        });
        return (inside, outside);
    }

    /// <summary>Checks that a tangent contact at a vertex leaves the inside state unchanged.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VertexTangency_DoesNotToggle(bool reverse)
    {
        Vec2[] line = [new(-1, 1), new(1, -1)];
        var (inside, outside) = Partition(line, Rect(0, 0, 4, 4, reverse), 0, Math.Sqrt(8));
        Assert.Empty(inside);
        var visible = Assert.Single(outside);
        Assert.Equal(line[0], visible[0]);
        Assert.Equal(line[^1], visible[^1]);
    }

    /// <summary>Checks that a path through polygon vertices has one crossing per vertex.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThroughTwoVertices_CrossesOncePerVertex(bool reverse)
    {
        var (inside, outside) = Partition([new(-1, -1), new(5, 5)], Rect(0, 0, 4, 4, reverse), Math.Sqrt(32), Math.Sqrt(8));
        var middle = Assert.Single(inside);
        Assert.Equal(new Vec2(0, 0), middle[0]);
        Assert.Equal(new Vec2(4, 4), middle[^1]);
        Assert.Equal(2, outside.Count);
    }

    /// <summary>Checks that collinear boundary intervals are classified as inside.</summary>
    [Theory]
    [InlineData(0.0, false)]
    [InlineData(4.0, false)]
    [InlineData(0.0, true)]
    [InlineData(4.0, true)]
    public void CollinearBoundary_BelongsToInside(double y, bool reverse)
    {
        var (inside, outside) = Partition([new(-2, y), new(6, y)], Rect(0, 0, 4, 4, reverse), 4, 4);
        var edge = Assert.Single(inside);
        Assert.Equal(new Vec2(0, y), edge[0]);
        Assert.Equal(new Vec2(4, y), edge[^1]);
        Assert.Equal(2, outside.Count);
    }

    /// <summary>Checks that an endpoint on a boundary does not create extra fragments.</summary>
    [Theory]
    [InlineData(0.0, 2.0, 2.0, 0.0)] // starts on boundary, moves inside
    [InlineData(0.0, -2.0, 0.0, 2.0)] // starts on boundary, moves outside
    [InlineData(2.0, 0.0, 2.0, 0.0)] // ends on boundary from inside
    [InlineData(-2.0, 0.0, 0.0, 2.0)] // ends on boundary from outside
    public void BoundaryEndpoint_DoesNotInventFragments(double x0, double x1, double inside, double outside)
    {
        Partition([new(x0, 2), new(x1, 2)], Rect(0, 0, 4, 4), inside, outside);
    }

    /// <summary>Checks the visible and hidden intervals of a line crossing a concave polygon.</summary>
    [Fact]
    public void ConcavePolygon_SeparatesBothVisibleAndHiddenIntervals()
    {
        Polygon u = new([new Vec2(0, 0), new(6, 0), new(6, 6), new(4, 6), new(4, 2), new(2, 2), new(2, 6), new(0, 6)]);
        var (inside, outside) = Partition([new(-1, 4), new(7, 4)], u, 4, 4);
        Assert.Equal(2, inside.Count);
        Assert.Equal(3, outside.Count);
        Assert.Equal(new Vec2(2, 4), outside[1][0]);
        Assert.Equal(new Vec2(4, 4), outside[1][^1]);
    }

    /// <summary>Checks that repeated vertices do not yield zero-length fragments.</summary>
    [Fact]
    public void RepeatedVertices_AreNotZeroLengthFragments()
    {
        Polygon poly = new([new Vec2(0, 0), new(4, 0), new(4, 0), new(4, 4), new(0, 4), new(0, 0)]);
        var (inside, outside) = Partition([new(-2, 2), new(-2, 2), new(2, 2), new(2, 2), new(6, 2)], poly, 4, 4);
        Assert.Single(inside);
        Assert.Equal(2, outside.Count);
    }

    /// <summary>Checks that visible portions of a clipped ring rejoin across the original seam.</summary>
    [Fact]
    public void ClosedRing_CutAwayFromSeam_RejoinsOnlyTheVisibleRun()
    {
        var ring = Rect(0, 0, 4, 4).ToClosedPolyline();
        var (inside, outside) = Partition(ring, Rect(1, -1, 2, 2), 2, 14);
        Assert.Single(inside);
        var visible = Assert.Single(outside);
        Assert.Equal(new Vec2(3, 0), visible[0]);
        Assert.Equal(new Vec2(1, 0), visible[^1]);
        Assert.False(new Stroke(visible, StrokeKind.Outline).IsClosed);
    }

    /// <summary>Checks that a nearly parallel crossing is distinguished from a collinear overlap.</summary>
    [Fact]
    public void NearParallelCrossing_IsNotMistakenForCollinearity()
    {
        Polygon p = new([new Vec2(0, -5e-8), new(1e6, 5e-8), new(1e6, 1), new(0, 1)]);
        var (inside, outside) = Partition([new(0, 0), new(1e6, 0)], p, 5e5, 5e5);
        Assert.Single(inside);
        Assert.Single(outside);
    }

    /// <summary>Checks that drawing tolerance preserves distinct short intervals.</summary>
    [Fact]
    public void DistinctSmallIntervals_AreNotMergedByDrawingTolerance()
    {
        var (inside, outside) = Partition([new(-1, 0.5), new(1, 0.5)], Rect(0, 0, 1e-5, 1), 1e-5, 2 - 1e-5);
        Assert.Single(inside);
        Assert.Equal(2, outside.Count);
    }

    /// <summary>Checks that an isolated point or zero-length path yields no fragments.</summary>
    [Fact]
    public void ZeroLengthOrPoint_ProducesNoFragments()
    {
        var poly = Rect(0, 0, 4, 4);
        Assert.Empty(Clip.Inside([new(1, 1)], poly));
        Assert.Empty(Clip.Outside([new(-1, 1), new(-1, 1)], poly));
        Assert.Empty(Clip.Inside([new(1, 1), new(1, 1)], poly));
    }

    /// <summary>Checks ownership of coincident edges for each boundary role.</summary>
    [Theory]
    [InlineData(BoundaryRole.None)]
    [InlineData(BoundaryRole.Silhouette)]
    [InlineData(BoundaryRole.Internal)]
    public void ForegroundOwnsCoincidentEdges_InEveryBoundaryRole(BoundaryRole role)
    {
        var drawing = new Drawing();
        drawing.Add(new Stroke([new(-1, 4), new(5, 4)], StrokeKind.Outline, role));
        drawing.Occlude(Rect(0, 0, 4, 4));
        Assert.Equal(2, drawing.Strokes.Count);
        Assert.Equal(2, drawing.Strokes.Sum(s => PolyOps.Length(s.Points)), 7);
        Assert.All(drawing.Strokes, s => Assert.Equal(role, s.Boundary));
    }

    /// <summary>Checks that reversing a path reverses its fragments and preserves their lengths.</summary>
    [Fact]
    public void ReversingTraversal_ReversesFragmentsWithoutChangingLength()
    {
        var line = new[] { new Vec2(-2, 2), new Vec2(2, 2), new Vec2(6, 2) };
        var poly = Rect(0, 0, 4, 4);
        var a = Clip.Outside(line, poly);
        var b = Clip.Outside(line.Reverse().ToArray(), poly);
        Assert.Equal(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++) Assert.Equal(a[i].ToArray(), b[^(i + 1)].AsEnumerable().Reverse().ToArray());
    }
}
