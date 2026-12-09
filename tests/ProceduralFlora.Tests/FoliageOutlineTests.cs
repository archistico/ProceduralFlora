using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;
using ProceduralFlora.Export;

namespace ProceduralFlora.Tests;

/// <summary>Checks visible foliage boundaries through compositing and export.</summary>
public sealed class FoliageOutlineTests
{
    private static Polygon Rect(double x, double y, double w, double h, bool reverse = false)
    {
        Vec2[] points = [new(x, y), new(x + w, y), new(x + w, y + h), new(x, y + h)];
        if (reverse) Array.Reverse(points);
        return new Polygon(points);
    }

    private static DepthItem Mass(Polygon polygon, double depth = 0, double intensity = 1,
        OutlineStyle style = OutlineStyle.ContinuousSilhouette, Func<Vec2, double>? tone = null)
    {
        var item = new DepthItem(depth);
        item.Occluders.Add(polygon);
        var bb = polygon.Bounds;
        FoliageOutlines.Add(item, polygon, new RenderOptions { OutlineStyle = style },
            new Vec2((bb.MinX + bb.MaxX) / 2, (bb.MinY + bb.MaxY) / 2), new Vec2(-1, 0), intensity,
            tone, new Perlin(Rng.FromString("R02")), 0.35, 0.2);
        return item;
    }

    private static Drawing Resolve(params DepthItem[] items)
    {
        FoliageOutlines.Resolve(items);
        var drawing = new Drawing();
        drawing.Compose(items);
        drawing.Cleanup();
        return drawing;
    }

    private static double Length(Drawing drawing, BoundaryRole role) =>
        drawing.Strokes.Where(s => s.Boundary == role).Sum(s => PolyOps.Length(s.Points));

    /// <summary>Checks that the complete boundary of an isolated mass is protected without sampling tone.</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void SingleMass_ProtectsEveryEdgeWithoutSamplingTone(double intensity)
    {
        var polygon = Rect(0, 0, 4, 4);
        var drawing = Resolve(Mass(polygon, intensity: intensity, tone: _ => throw new InvalidOperationException("Exterior must not sample tone")));
        var stroke = Assert.Single(drawing.Strokes);
        Assert.Equal(BoundaryRole.Silhouette, stroke.Boundary);
        Assert.Equal(polygon.ToClosedPolyline().ToArray(), stroke.Points.ToArray());
        Assert.Equal(16, Length(drawing, BoundaryRole.Silhouette), 8);
    }

    /// <summary>Checks that overlapping masses retain concavities and share a single exterior.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Overlap_PreservesConcavitiesAndNoDuplicatedExterior(bool reverse)
    {
        var drawing = Resolve(Mass(Rect(0, 0, 4, 4), intensity: 0), Mass(Rect(2, 2, 4, 4, reverse), 1, 0));
        Assert.Equal(24, Length(drawing, BoundaryRole.Silhouette), 8);
        Assert.Equal(4, Length(drawing, BoundaryRole.Internal), 8);
    }

    /// <summary>Checks that lost-edge intensity still affects internal foliage edges.</summary>
    [Fact]
    public void InternalEdges_StillUseLostEdgesIntensity()
    {
        Drawing Draw(double intensity) => Resolve(Mass(Rect(0, 0, 4, 4), intensity: intensity),
            Mass(Rect(2, 0, 4, 4), 1, intensity));
        var closed = Draw(0);
        var artistic = Draw(1);
        Assert.Equal(20, Length(closed, BoundaryRole.Silhouette), 8);
        Assert.Equal(Length(closed, BoundaryRole.Silhouette), Length(artistic, BoundaryRole.Silhouette), 8);
        Assert.Equal(4, Length(closed, BoundaryRole.Internal), 8);
        Assert.True(Length(artistic, BoundaryRole.Internal) < Length(closed, BoundaryRole.Internal));
    }

    /// <summary>Checks that coincident and tangent masses leave a single exterior boundary.</summary>
    [Theory]
    [InlineData(0, 0, 16, 0)] // identical
    [InlineData(4, 0, 24, 4)] // shared edge
    [InlineData(4, 4, 32, 0)] // tangent at vertex
    [InlineData(5, 0, 32, 0)] // disjoint
    public void CoincidentAndTangentMasses_KeepExactlyOneExterior(double x, double y, double exterior, double interior)
    {
        var drawing = Resolve(Mass(Rect(0, 0, 4, 4), intensity: 0), Mass(Rect(x, y, 4, 4), 1, 0));
        Assert.Equal(exterior, Length(drawing, BoundaryRole.Silhouette), 8);
        Assert.Equal(interior, Length(drawing, BoundaryRole.Internal), 8);
    }

    /// <summary>Checks that a fully enclosed mass contributes no silhouette.</summary>
    [Fact]
    public void Containment_InnerMassHasNoSilhouette()
    {
        var drawing = Resolve(Mass(Rect(0, 0, 6, 6), intensity: 0), Mass(Rect(2, 2, 2, 2), 1, 0));
        Assert.Equal(24, Length(drawing, BoundaryRole.Silhouette), 8);
        Assert.Equal(8, Length(drawing, BoundaryRole.Internal), 8);
    }

    /// <summary>Checks that an opening in the canopy retains its protected boundary.</summary>
    [Fact]
    public void Hole_RemainsOpenAndItsBoundaryIsProtected()
    {
        var drawing = Resolve(Mass(Rect(0, 0, 6, 2)), Mass(Rect(0, 4, 6, 2), 1),
            Mass(Rect(0, 2, 2, 2), 2), Mass(Rect(4, 2, 2, 2), 3));
        // Outer perimeter 24, inner perimeter 8. No artificial convex hull over the central opening.
        Assert.Equal(32, Length(drawing, BoundaryRole.Silhouette), 8);
    }

    /// <summary>Checks that a nearer solid object can obscure a protected foliage edge.</summary>
    [Fact]
    public void ForegroundNonFoliageOccluder_CutsProtectedSilhouette()
    {
        var front = new DepthItem(1);
        front.Occluders.Add(Rect(1, -1, 2, 2));
        var drawing = Resolve(Mass(Rect(0, 0, 4, 4)), front);
        Assert.Equal(14, Length(drawing, BoundaryRole.Silhouette), 8);
    }

    /// <summary>Checks that local occlusion applies to outlines deferred until compositing.</summary>
    [Fact]
    public void LocalOcclusion_IsAppliedEvenWhenOutlineIsDeferred()
    {
        var item = Mass(Rect(0, 0, 4, 4));
        item.OccludeOwn(Rect(1, -1, 2, 2));
        Assert.Equal(14, Length(Resolve(item), BoundaryRole.Silhouette), 8);
    }

    /// <summary>Checks that cleanup retains short protected fragments.</summary>
    [Fact]
    public void Cleanup_DoesNotRemoveTinyProtectedFragment()
    {
        var front = new DepthItem(1);
        front.Occluders.Add(Rect(0.01, -1, 3.98, 2));
        var drawing = Resolve(Mass(Rect(0, 0, 4, 4)), front);
        Assert.Equal(12.02, Length(drawing, BoundaryRole.Silhouette), 8);
        var tiny = new Stroke([new(0, 0), new(0.01, 0)], StrokeKind.Outline, BoundaryRole.Silhouette);
        drawing.Add(tiny);
        drawing.Cleanup();
        Assert.Contains(tiny, drawing.Strokes);
    }

    /// <summary>Checks the original outline behaviour for the legacy styles.</summary>
    [Theory]
    [InlineData(OutlineStyle.ArtisticLostEdges, 0.5)]
    [InlineData(OutlineStyle.ClosedOutlines, 1.0)]
    public void LegacyStyles_UseOriginalOutlineAlgorithm(OutlineStyle style, double amount)
    {
        var polygon = Rect(0, 0, 4, 4);
        var item = Mass(polygon, intensity: amount, style: style);
        var expected = Shapes.OpenOutline(polygon.ToClosedPolyline(), new Vec2(2, 2), new Vec2(-1, 0),
            style == OutlineStyle.ClosedOutlines ? 0 : amount, null, new Perlin(Rng.FromString("R02")), 0.35, 0.2);
        Assert.Equal(expected.Count, item.Strokes.Count);
        for (int i = 0; i < expected.Count; i++) Assert.Equal(expected[i].ToArray(), item.Strokes[i].Points.ToArray());
    }

    /// <summary>Checks that input order determines which coincident edge survives a depth tie.</summary>
    [Fact]
    public void EqualDepth_StableInputOrderOwnsCoincidentEdges()
    {
        var first = Mass(Rect(0, 0, 4, 4));
        var second = Mass(Rect(0, 0, 4, 4, true));
        var drawing = Resolve(first, second);
        Assert.Empty(first.Strokes);
        Assert.Single(second.Strokes);
        Assert.Equal(16, Length(drawing, BoundaryRole.Silhouette), 8);
    }

    /// <summary>Checks that changing outline mode preserves SVG output for unaffected element types.</summary>
    [Theory]
    [InlineData(ElementType.PalmTree)]
    [InlineData(ElementType.Boulder)]
    [InlineData(ElementType.GrassTuft)]
    public void UnaffectedFamilies_ProduceIdenticalSvgAcrossModes(ElementType type)
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = type, Seed = "Quercolia ventosa" });
        var camera = Camera.For(ViewKind.Elevation);
        var options = new RenderOptions { Shading = false, Shadows = false, Dimensions = false, TextureDensity = 0 };
        string Render(OutlineStyle style) => SvgExporter.Export(SceneRenderer.Render(scene, camera,
            options with { OutlineStyle = style }), new SvgOptions { OptimizeForPlotter = false });
        Assert.Equal(Render(OutlineStyle.ArtisticLostEdges), Render(OutlineStyle.ContinuousSilhouette));
        Assert.Equal(Render(OutlineStyle.ArtisticLostEdges), Render(OutlineStyle.ClosedOutlines));
    }

    /// <summary>Checks that a plant silhouette survives export and changes to lost-edge intensity.</summary>
    [Theory]
    [InlineData(ElementType.BroadleafTree, Variant.Round, ViewKind.Elevation, 1.0)]
    [InlineData(ElementType.BroadleafTree, Variant.Irregular, ViewKind.Plan, 0.6)]
    [InlineData(ElementType.ConiferTree, Variant.Tiered, ViewKind.Axonometric, 0.6)]
    [InlineData(ElementType.PineTree, Variant.Umbrella, ViewKind.Elevation, 1.0)]
    [InlineData(ElementType.CypressTree, Variant.Auto, ViewKind.Plan, 1.0)]
    [InlineData(ElementType.RoundedShrub, Variant.Round, ViewKind.Axonometric, 1.0)]
    public void Plant_ExteriorIndependentOfLostEdgesAndExportable(ElementType type, Variant variant, ViewKind view, double growth)
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = type, Variant = variant, Seed = "Quercolia ventosa" });
        var options = new RenderOptions { Growth = growth, Dimensions = false, Shadows = false, ShowGround = false,
            Shading = false, TextureDensity = 0 };
        var camera = Camera.For(view, 20);
        var a = SceneRenderer.Render(scene, camera, options with { LostEdges = 0 });
        var b = SceneRenderer.Render(scene, camera, options with { LostEdges = 1 });
        var exteriorA = a.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).ToArray();
        var exteriorB = b.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).ToArray();
        Assert.NotEmpty(exteriorA);
        Assert.Equal(exteriorA.Length, exteriorB.Length);
        for (int i = 0; i < exteriorA.Length; i++) Assert.Equal(exteriorA[i].Points.ToArray(), exteriorB[i].Points.ToArray());
        Assert.Contains("<svg", SvgExporter.Export(b));
        Assert.Contains("POLYLINE", DxfExporter.Export(b));
    }
}
