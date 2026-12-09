using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Tests;

/// <summary>Checks projection, clipping and polyline processing.</summary>
public sealed class GeometryTests
{
    private static Polygon Square() => new([new Vec2(0, 0), new Vec2(4, 0), new Vec2(4, 4), new Vec2(0, 4)]);

    /// <summary>Checks containment and explicit closure of a polygon.</summary>
    [Fact]
    public void Polygon_ContainsInterior_ExcludesExterior_AndClosesExplicitly()
    {
        var polygon = Square();
        Assert.True(polygon.Contains(new Vec2(2, 2)));
        Assert.False(polygon.Contains(new Vec2(5, 2)));
        Assert.Equal(16, polygon.SignedArea(), 10);
        var line = polygon.ToClosedPolyline();
        Assert.Equal(polygon.Count + 1, line.Count);
        Assert.Equal(line[0], line[^1]);
        Assert.Equal(16, PolyOps.Length(line), 10);
    }

    /// <summary>Checks fragment lengths and endpoints for a transverse crossing.</summary>
    [Fact]
    public void Clip_TransverseCrossing_PreservesLengthAndEndpoints()
    {
        var line = new[] { new Vec2(-2, 2), new Vec2(6, 2) };
        var inside = new List<List<Vec2>>();
        var outside = new List<List<Vec2>>();
        Clip.Split(line, Square(), inside, outside);
        var middle = Assert.Single(inside);
        Assert.Equal(new Vec2(0, 2), middle[0]);
        Assert.Equal(new Vec2(4, 2), middle[^1]);
        Assert.Equal(2, outside.Count);
        Assert.Equal(line[0], outside[0][0]);
        Assert.Equal(line[^1], outside[1][^1]);
        Assert.Equal(PolyOps.Length(line), inside.Sum(p => PolyOps.Length(p)) + outside.Sum(p => PolyOps.Length(p)), 10);
    }

    /// <summary>Checks fragment counts for segments wholly inside or outside a clipping polygon.</summary>
    [Fact]
    public void Clip_FullyInsideOrOutside_DoesNotInventFragments()
    {
        var inside = new[] { new Vec2(1, 1), new Vec2(3, 3) };
        var outside = new[] { new Vec2(-3, -3), new Vec2(-1, -1) };
        Assert.Equal(inside, Assert.Single(Clip.Inside(inside, Square())).ToArray());
        Assert.Empty(Clip.Outside(inside, Square()));
        Assert.Equal(outside, Assert.Single(Clip.Outside(outside, Square())).ToArray());
        Assert.Empty(Clip.Inside(outside, Square()));
    }

    /// <summary>Checks that resampling a straight segment retains both endpoints.</summary>
    [Fact]
    public void Resample_PreservesEndpointsOnStraightLine()
    {
        var line = new[] { new Vec2(0, 0), new Vec2(10, 0) };
        var result = PolyOps.Resample(line, 1);
        Assert.Equal(line[0], result[0]);
        Assert.Equal(line[^1], result[^1]);
        Assert.Equal(11, result.Count);
        Assert.Equal(10, PolyOps.Length(result), 10);
    }

    /// <summary>Checks that simplifying a straight line leaves just its endpoints.</summary>
    [Fact]
    public void Simplify_StraightLineKeepsOnlyEndpoints()
    {
        var line = new[] { new Vec2(0, 0), new Vec2(2, 0), new Vec2(4, 0) };
        Assert.Equal(new[] { line[0], line[^1] }, PolyOps.Simplify(line, 0.01).ToArray());
    }

    /// <summary>Checks that zero lost-edge intensity retains a closed outline without tone sampling.</summary>
    [Fact]
    public void LostEdges_ZeroPreservesClosedOutlineWithoutSamplingTone()
    {
        var closed = Square().ToClosedPolyline();
        var result = Shapes.OpenOutline(closed, new Vec2(2, 2), new Vec2(-1, -1).Normalized(), 0,
            _ => throw new InvalidOperationException("Disabled lost edges must not sample tone"),
            new Perlin(Rng.FromString("R01")), 0.35, 0.6);
        var outline = Assert.Single(result);
        Assert.Equal(closed.ToArray(), outline.ToArray());
        Assert.Equal(outline[0], outline[^1]);
    }

    /// <summary>Checks repeatability of lost-edge processing at a positive intensity.</summary>
    [Fact]
    public void LostEdges_PositiveAmountIsDeterministic()
    {
        var closed = new Polygon(PolyOps.Circle(Vec2.Zero, 10, 64)).ToClosedPolyline();
        List<List<Vec2>> Generate() => Shapes.OpenOutline(closed, Vec2.Zero, new Vec2(-1, -1).Normalized(),
            0.5, _ => 0, new Perlin(Rng.FromString("R01")), 0.35, 0.6);
        var a = Generate();
        var b = Generate();
        Assert.NotEmpty(a);
        Assert.Equal(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++) Assert.Equal(a[i].ToArray(), b[i].ToArray());
    }

    /// <summary>Checks that an occluder hides strokes behind it while retaining its own strokes.</summary>
    [Fact]
    public void Compose_ForegroundOccluderHidesRearStrokeButNotOwnStroke()
    {
        var rear = new DepthItem(0);
        rear.Add([new Vec2(-2, 2), new Vec2(6, 2)], StrokeKind.Detail);
        var front = new DepthItem(1);
        front.Occluders.Add(Square());
        front.Add([new Vec2(1, 1), new Vec2(3, 1)], StrokeKind.Outline);
        var drawing = new Drawing();
        drawing.Compose([front, rear]);
        Assert.Equal(2, drawing.Strokes.Count(s => s.Kind == StrokeKind.Detail));
        Assert.Equal(front.Strokes[0].Points.ToArray(), Assert.Single(drawing.Strokes, s => s.Kind == StrokeKind.Outline).Points.ToArray());
    }

    /// <summary>Checks that the camera basis has mutually perpendicular unit vectors.</summary>
    [Theory]
    [InlineData(ViewKind.Elevation)]
    [InlineData(ViewKind.Plan)]
    [InlineData(ViewKind.Axonometric)]
    public void Camera_BasisIsOrthonormal(ViewKind view)
    {
        var camera = Camera.For(view, 37);
        Assert.Equal(1, camera.Right.Length, 10);
        Assert.Equal(1, camera.Up.Length, 10);
        Assert.Equal(1, camera.Toward.Length, 10);
        Assert.Equal(0, camera.Right.Dot(camera.Up), 10);
        Assert.Equal(0, camera.Right.Dot(camera.Toward), 10);
        Assert.Equal(0, camera.Up.Dot(camera.Toward), 10);
    }
}
