using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks world-space grouping, visible seams, and the isolated architectural outline policy.</summary>
public sealed class ArchitecturalOutlineTests
{
    /// <summary>Creates a rectangle with an independent world-space proximity proxy and camera depth.</summary>
    /// <param name="x">Left projected coordinate.</param>
    /// <param name="depth">Camera depth, larger is closer.</param>
    /// <param name="volume">Independent world-space proxy, or null.</param>
    /// <returns>Registered mass item.</returns>
    private static DepthItem Mass(double x, double depth, FoliageVolume? volume)
    {
        var poly = new Polygon([new Vec2(x, 0), new Vec2(x + 4, 0), new Vec2(x + 4, 4), new Vec2(x, 4)]);
        var item = new DepthItem(depth);
        item.Occluders.Add(poly);
        FoliageOutlines.Add(item, poly, new RenderOptions { DrawingStyle = DrawingStyle.ArchitecturalOutline },
            poly.Bounds.Center, new Vec2(-1, 0), 0, null, new Perlin(Rng.FromString("outline")), 0.35, 0.2, volume);
        return item;
    }

    /// <summary>Resolves actual visible linework after foliage classification and composition.</summary>
    /// <param name="items">Items in source order; resolved in place.</param>
    /// <returns>Composed drawing.</returns>
    private static Drawing Compose(params DepthItem[] items)
    {
        FoliageOutlines.Resolve(items);
        var drawing = new Drawing();
        drawing.Compose(items);
        drawing.Cleanup();
        return drawing;
    }

    /// <summary>Returns the total length of classified exterior boundaries.</summary>
    /// <param name="drawing">Composed drawing.</param>
    /// <returns>Length in drawing units.</returns>
    private static double SilhouetteLength(Drawing drawing) => drawing.Strokes
        .Where(s => s.Boundary == BoundaryRole.Silhouette).Sum(s => PolyOps.Length(s.Points));

    /// <summary>Appearance changes remain local to rendering and do not mutate saved controls.</summary>
    [Fact]
    public void OutlineAppearanceIsAnIndependentSnapshot()
    {
        var requested = new RenderOptions { DrawingStyle = DrawingStyle.ArchitecturalOutline, Shading = true,
            Shadows = true, ShadowFills = true, OutlineStyle = OutlineStyle.ArtisticLostEdges, LostEdges = 0.7,
            TextureDensity = 1.5, HatchSpacing = 2, ShowGround = true, ShowScaleFigure = true, Dimensions = true };
        var effective = DrawingStyles.ResolveAppearance(requested);
        Assert.True(requested.Shading && requested.Shadows && requested.ShadowFills);
        Assert.False(effective.Shading || effective.Shadows || effective.ShadowFills);
        Assert.Equal(OutlineStyle.ContinuousSilhouette, effective.OutlineStyle);
        Assert.Equal(0, effective.LostEdges);
        Assert.Equal(0.675, effective.TextureDensity, 10);
        Assert.Equal(1.1, effective.HatchSpacing);
        Assert.True(effective.ShowGround && effective.ShowScaleFigure && effective.Dimensions);
    }

    /// <summary>The previously validated styles retain the exact requested option object.</summary>
    [Fact]
    public void ExistingAppearancePoliciesAreIdentity()
    {
        foreach (var style in new[] { DrawingStyle.BotanicalDetailed, DrawingStyle.DepthStudy })
        {
            var requested = new RenderOptions { DrawingStyle = style, TextureDensity = 1.5 };
            Assert.Same(requested, DrawingStyles.ResolveAppearance(requested));
        }
        Assert.Equal(0, (int)DrawingStyle.BotanicalDetailed);
        Assert.Equal(1, (int)DrawingStyle.DepthStudy);
    }

    /// <summary>Coincidence in projection is insufficient when the masses are far apart in depth.</summary>
    [Fact]
    public void GroupingUsesAllThreeWorldAxes()
    {
        var a = new FoliageVolume(Vec3.Zero, 2);
        var near = new FoliageVolume(new Vec3(1, 1, 1), 2);
        var far = new FoliageVolume(new Vec3(1, 1, 12), 2);
        Assert.True(a.CanGroup(near));
        Assert.False(a.CanGroup(far));
        Assert.Equal(new[] { 0, 0, 1 }, FoliageVolume.Group([a, near, far]));
    }

    /// <summary>Complete-link membership prevents transitive merging across a chain of nearby masses.</summary>
    [Fact]
    public void AChainCannotCollapseTheEntireCrown()
    {
        FoliageVolume[] v = [new(new Vec3(0, 0, 0), 2), new(new Vec3(3, 0, 0), 2), new(new Vec3(6, 0, 0), 2)];
        Assert.True(v[0].CanGroup(v[1]));
        Assert.True(v[1].CanGroup(v[2]));
        Assert.False(v[0].CanGroup(v[2]));
        Assert.Equal(new[] { 0, 0, 1 }, FoliageVolume.Group([v[0], v[1], v[2]]));
    }

    /// <summary>Tiny masses and unsupported families are not absorbed by unrelated volumes.</summary>
    [Fact]
    public void GroupingRespectsSizeAndMissingMetadata()
    {
        var large = new FoliageVolume(Vec3.Zero, 4);
        var small = new FoliageVolume(Vec3.Zero, 1);
        Assert.False(large.CanGroup(small));
        Assert.False(large.CanGroup(new FoliageVolume(Vec3.Zero, 0)));
        Assert.Equal(new[] { 0, -1, 1 }, FoliageVolume.Group([large, null, small]));
    }

    /// <summary>Removes the shared internal edge without changing the exterior or the original occluders.</summary>
    [Fact]
    public void SameGroupDropsOnlyInternalSeam()
    {
        var a = Mass(0, 1, new FoliageVolume(Vec3.Zero, 3));
        var b = Mass(2, 2, new FoliageVolume(new Vec3(2, 0, 1), 3));
        var polygonA = a.Occluders[0];
        var polygonB = b.Occluders[0];
        var drawing = Compose(a, b);
        Assert.DoesNotContain(drawing.Strokes, s => s.Boundary == BoundaryRole.Internal);
        Assert.Equal(20, SilhouetteLength(drawing), 8);
        Assert.Same(polygonA, Assert.Single(a.Occluders));
        Assert.Same(polygonB, Assert.Single(b.Occluders));
        Assert.Equal(1, a.Depth);
        Assert.Equal(2, b.Depth);
    }

    /// <summary>Different groups preserve the visible front boundary and respond to camera depth reversal.</summary>
    [Fact]
    public void DistinctGroupsKeepDepthDependentSeams()
    {
        foreach (bool reversed in new[] { false, true })
        {
            var a = Mass(0, reversed ? 2 : 1, new FoliageVolume(Vec3.Zero, 2));
            var b = Mass(2, reversed ? 1 : 2, new FoliageVolume(new Vec3(2, 0, 12), 2));
            var drawing = Compose(a, b);
            var edge = Assert.Single(drawing.Strokes, s => s.Boundary == BoundaryRole.Internal);
            Assert.All(edge.Points, p => Assert.Equal(reversed ? 4 : 2, p.X, 8));
            Assert.Equal(20, SilhouetteLength(drawing), 8);
            Assert.Equal(StrokeKind.InternalOutline, DrawingStyles.StyleStroke(DrawingStyle.ArchitecturalOutline, edge).Kind);
        }
    }

    /// <summary>A nearer unrelated rear mass prevents suppression against a deeper member of the same group.</summary>
    [Fact]
    public void UnrelatedInterveningMassRetainsSeam()
    {
        var a = Mass(0, 1, new FoliageVolume(Vec3.Zero, 3));
        var b = Mass(0, 2, new FoliageVolume(new Vec3(0, 0, 15), 3));
        var c = Mass(2, 3, new FoliageVolume(new Vec3(2, 0, 1), 3));
        var drawing = Compose(a, b, c);
        Assert.Contains(drawing.Strokes, s => s.Boundary == BoundaryRole.Internal);
        Assert.Equal(20, SilhouetteLength(drawing), 8);
    }

    /// <summary>Removing an internal seam does not let hidden fine detail leak through a foreground mass.</summary>
    [Fact]
    public void GroupingRetainsDetailOcclusion()
    {
        var a = Mass(0, 1, new FoliageVolume(Vec3.Zero, 3));
        var b = Mass(2, 2, new FoliageVolume(new Vec3(2, 0, 1), 3));
        a.Add([new Vec2(0.5, 2), new Vec2(3.5, 2)], StrokeKind.Detail);
        var drawing = Compose(a, b);
        var detail = Assert.Single(drawing.Strokes, s => s.Kind == StrokeKind.Detail);
        Assert.Equal(0.5, detail.Bounds.MinX, 8);
        Assert.Equal(2, detail.Bounds.MaxX, 8);
    }

    /// <summary>Real broadleaf rendering preserves the silhouette length with the same seed and camera.</summary>
    [Fact]
    public void RealScenePreservesExteriorInElevationAndPlan()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Seed = "Quercolia ventosa", Type = ElementType.BroadleafTree, Variant = Variant.Round });
        var options = new RenderOptions { Shading = false, Shadows = false, LostEdges = 0, Dimensions = false, ShowGround = false, TextureDensity = 0 };
        foreach (var view in new[] { ViewKind.Elevation, ViewKind.Plan })
        {
            var camera = Camera.For(view, 31);
            var a = SceneRenderer.Render(scene, camera, options);
            var b = SceneRenderer.Render(scene, camera, options with { DrawingStyle = DrawingStyle.ArchitecturalOutline });
            double Length(Plate plate) => plate.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).Sum(s => PolyOps.Length(s.Points));
            Assert.True(Length(a) > 0);
            Assert.Equal(Length(a), Length(b), 7);
            Assert.DoesNotContain(b.Strokes, s => s.Kind == StrokeKind.Hatch || s.Kind == StrokeKind.Shadow);
            Assert.Empty(b.Fills);
        }
    }

    /// <summary>Individual-organ geometry remains present and the selected style is deterministic in export.</summary>
    [Fact]
    public void FernRetainsOrgansAndDeterministicVectorOutput()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Seed = "Herba sinuosa", Type = ElementType.Fern, Variant = Variant.Arching });
        var options = new RenderOptions { DrawingStyle = DrawingStyle.ArchitecturalOutline, Dimensions = false, ShowGround = false };
        var camera = Camera.For(ViewKind.Elevation, 31);
        var a = SceneRenderer.Render(scene, camera, options);
        var b = SceneRenderer.Render(scene, camera, options);
        Assert.Contains(a.Strokes, s => s.Kind == StrokeKind.Outline);
        Assert.Contains(a.Strokes, s => s.Kind == StrokeKind.Detail);
        Assert.Equal(SvgExporter.Export(a), SvgExporter.Export(b));
        Assert.Equal(DxfExporter.Export(a), DxfExporter.Export(b));
    }

    /// <summary>History and presets retain the style, including after switching export destination.</summary>
    [Fact]
    public void OutlineStyleRoundTripsInBothStores()
    {
        var configuration = new PlateConfiguration(new GenerationSettings { Seed = "Quercolia ventosa" }, ViewKind.Elevation, 31,
            new RenderOptions { DrawingStyle = DrawingStyle.ArchitecturalOutline });
        var entry = PresetLibraryStore.Create("Outline", configuration);
        var preset = Assert.Single(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([entry])));
        Assert.Equal(configuration.Options, preset.Configuration.Options);
        string path = Path.Combine(Path.GetTempPath(), "flora-outline-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            PlateHistoryStore.Write(path, [configuration]);
            Assert.Equal(configuration.Options, Assert.Single(PlateHistoryStore.Read(path)).Options);
            foreach (var profile in Enum.GetValues<ExportProfile>())
                Assert.Equal(DrawingStyle.ArchitecturalOutline, ExportProfiles.Resolve(configuration, profile).Configuration.Options.DrawingStyle);
        }
        finally { File.Delete(path); }
    }
}
