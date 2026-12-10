using System.Text.Json.Nodes;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Verifies independent plan conventions, geometric clipping and saved configuration compatibility.</summary>
public sealed class PlanSymbolTests
{
    private static FloraScene Tree(ElementType type = ElementType.BroadleafTree) => FloraFactory.Create(new GenerationSettings
        { Type = type, Seed = "Quercolia ventosa" });
    private static RenderOptions Fast => new() { Shading = false, Shadows = false, Dimensions = false, ShowGround = false };
    private static Polygon Concave() => new([new Vec2(0,0), new Vec2(12,0), new Vec2(12,12), new Vec2(8,12),
        new Vec2(8,4), new Vec2(4,4), new Vec2(4,12), new Vec2(0,12)]);

    /// <summary>Independent styles apply only to plan and do not mutate the source preferences.</summary>
    [Fact]
    public void PolicyIsIndependent()
    {
        var requested = new RenderOptions { DrawingStyle = DrawingStyle.OrganicSketch, PlanStyle = PlanStyle.CrownOutline, ShadowFills = true };
        var plan = PlanSymbols.Resolve(requested, ViewKind.Plan);
        Assert.Equal(DrawingStyle.BotanicalDetailed, plan.DrawingStyle);
        Assert.False(plan.Shading || plan.Shadows || plan.ShadowFills);
        Assert.Equal(OutlineStyle.ContinuousSilhouette, plan.OutlineStyle);
        Assert.Equal(DrawingStyle.OrganicSketch, PlanSymbols.Resolve(requested, ViewKind.Elevation).DrawingStyle);
        Assert.True(requested.ShadowFills);
    }

    /// <summary>Invalid plan enum values cannot silently select an unimplemented convention.</summary>
    [Fact]
    public void InvalidStyleRejected() => Assert.Throws<ArgumentOutOfRangeException>(() =>
        PlanSymbols.Resolve(new RenderOptions { PlanStyle = (PlanStyle)999 }, ViewKind.Plan));

    /// <summary>Filtering retains protected outer edges and occluders but removes internal foliage seams.</summary>
    [Fact]
    public void OutlineKeepsOccluders()
    {
        var item = new DepthItem(0);
        item.Occluders.Add(Concave());
        var pts = new List<Vec2> { new(0,0), new(1,1) };
        var outer = new Stroke(pts, StrokeKind.Outline, BoundaryRole.Silhouette);
        item.Strokes.AddRange([outer, new Stroke(pts, StrokeKind.Outline, BoundaryRole.Internal), new Stroke(pts, StrokeKind.Detail)]);
        PlanSymbols.Filter(item, PlanStyle.CrownOutline);
        Assert.Same(outer, Assert.Single(item.Strokes));
        Assert.Single(item.Occluders);
    }

    /// <summary>Stipple strokes remain inside the concave foliage polygon, including the gap between its arms.</summary>
    [Fact]
    public void StippleClipsToRealPolygon()
    {
        var polygon = Concave();
        var marks = PlanSymbols.Stipples(polygon, 1, 1);
        Assert.NotEmpty(marks);
        Assert.All(marks, s => Assert.Empty(Clip.Outside(s.Points, polygon)));
        Assert.True(marks.Count <= 256);
    }

    /// <summary>Zero texture density disables stipple marks.</summary>
    [Fact]
    public void ZeroDensityHasNoStipples() => Assert.Empty(PlanSymbols.Stipples(Concave(), 1, 0));

    /// <summary>Stipple placement is deterministic.</summary>
    [Fact]
    public void StipplesRepeat() => Assert.Equal(PlanSymbols.Stipples(Concave(), 1, 1).SelectMany(s => s.Points).ToArray(),
        PlanSymbols.Stipples(Concave(), 1, 1).SelectMany(s => s.Points).ToArray());

    /// <summary>Elevation output is unaffected by an independent plan preference.</summary>
    [Fact]
    public void ElevationIsUnchanged()
    {
        var scene = Tree();
        var cam = Camera.For(ViewKind.Elevation, 31);
        var a = SceneRenderer.Render(scene, cam, Fast);
        var b = SceneRenderer.Render(scene, cam, Fast with { PlanStyle = PlanStyle.BranchSkeleton });
        Assert.Equal(SvgExporter.Export(a), SvgExporter.Export(b));
        Assert.Equal(DxfExporter.Export(a), DxfExporter.Export(b));
    }

    /// <summary>Branch overlays retain the outline vertices of the same crown convention.</summary>
    [Fact]
    public void BranchOverlayRetainsCrown()
    {
        var scene = Tree();
        var cam = Camera.For(ViewKind.Plan, 31);
        var a = SceneRenderer.Render(scene, cam, Fast with { PlanStyle = PlanStyle.CrownOutline });
        var b = SceneRenderer.Render(scene, cam, Fast with { PlanStyle = PlanStyle.CrownAndBranches });
        var contour = a.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).SelectMany(s => s.Points).ToArray();
        Assert.NotEmpty(contour);
        Assert.Equal(contour, b.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).SelectMany(s => s.Points).ToArray());
        Assert.True(b.Strokes.Count > a.Strokes.Count);
    }

    /// <summary>Conifer skeleton contains branch axes without foliage boundaries.</summary>
    [Fact]
    public void ConiferSkeletonIsNotEmpty()
    {
        var plate = SceneRenderer.Render(Tree(ElementType.ConiferTree), Camera.For(ViewKind.Plan), Fast with { PlanStyle = PlanStyle.BranchSkeleton });
        Assert.True(plate.Strokes.Count > 2);
        Assert.All(plate.Strokes, s => Assert.Equal(StrokeKind.Detail, s.Kind));
    }

    /// <summary>Unsupported individual organs keep a projected representation rather than disappearing in skeleton mode.</summary>
    [Fact]
    public void AgaveRetainsOrganGeometry()
    {
        var scene = Tree(ElementType.Agave);
        var camera = Camera.For(ViewKind.Plan);
        var a = SceneRenderer.Render(scene, camera, Fast with { PlanStyle = PlanStyle.CrownOutline });
        var b = SceneRenderer.Render(scene, camera, Fast with { PlanStyle = PlanStyle.BranchSkeleton });
        Assert.NotEmpty(a.Strokes);
        Assert.Equal(SvgExporter.Export(a), SvgExporter.Export(b));
    }

    /// <summary>Plan convention survives saved presets, history and destination policy.</summary>
    [Fact]
    public void RoundTrip()
    {
        var config = new PlateConfiguration(new GenerationSettings { Seed = "plan" }, ViewKind.Sheet, 31,
            new RenderOptions { PlanStyle = PlanStyle.Stippled, DrawingStyle = DrawingStyle.FacetedSketch });
        var preset = PresetLibraryStore.Create("Plan", config);
        Assert.Equal(config.Options, Assert.Single(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([preset]))).Configuration.Options);
        string path = Path.Combine(Path.GetTempPath(), "flora-plan-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            PlateHistoryStore.Write(path, [config]);
            Assert.Equal(config.Options, Assert.Single(PlateHistoryStore.Read(path)).Options);
            foreach (var profile in Enum.GetValues<ExportProfile>())
                Assert.Equal(PlanStyle.Stippled, ExportProfiles.Resolve(config, profile).Configuration.Options.PlanStyle);
        }
        finally { File.Delete(path); }
    }

    /// <summary>Version-one presets predating R24 retain the inherited plan convention.</summary>
    [Fact]
    public void OldPresetDefaultsToInherit()
    {
        var config = new PlateConfiguration(new GenerationSettings { Seed = "legacy" }, ViewKind.Plan, 0, new RenderOptions());
        var preset = PresetLibraryStore.Create("Legacy", config);
        var json = JsonNode.Parse(PresetLibraryStore.Serialize([preset]))!;
        json["Entries"]![0]!["Configuration"]!["Options"]!.AsObject().Remove("PlanStyle");
        var actual = Assert.Single(PresetLibraryStore.Deserialize(System.Text.Encoding.UTF8.GetBytes(json.ToJsonString())));
        Assert.Equal(PlanStyle.Inherit, actual.Configuration.Options.PlanStyle);
    }
}
