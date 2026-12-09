using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks R10 family dispatch, projected organs, deterministic export and preset compatibility.</summary>
public sealed class BotanicalPlantTests
{
    /// <summary>Eight explicit forms, excluding the seed-selected Auto option.</summary>
    public static IEnumerable<object[]> Forms => new object[][]
    {
        [ElementType.Fern, Variant.Arching], [ElementType.Fern, Variant.Upright],
        [ElementType.FloweringHerb, Variant.Daisy], [ElementType.FloweringHerb, Variant.Clustered],
        [ElementType.Agave, Variant.OpenRosette], [ElementType.Agave, Variant.CompactRosette],
        [ElementType.Cactus, Variant.Columnar], [ElementType.Cactus, Variant.Paddle],
    };

    /// <summary>Every explicit form in all three orthographic views.</summary>
    public static IEnumerable<object[]> Views => Forms.SelectMany(f =>
        new[] { ViewKind.Elevation, ViewKind.Plan, ViewKind.Axonometric }
            .Select(v => new object[] { f[0], f[1], v }));

    private static RenderOptions Fast => new()
    {
        Shading = false, Shadows = false, TextureDensity = 0, ShowGround = false, Dimensions = false,
    };

    /// <summary>Constructs a repeatable R10 configuration for the chosen form.</summary>
    /// <param name="type">Botanical family.</param>
    /// <param name="variant">Explicit variant of that family.</param>
    /// <returns>Fresh mutable generation parameters.</returns>
    private static GenerationSettings Settings(ElementType type, Variant variant) => new()
    {
        Type = type, Variant = variant, Seed = "Botanica linearis", BranchDensity = .25, Foliage = .3,
    };

    /// <summary>Each nondegenerate projected organ owns a protected closed outline and a matching occluder.</summary>
    /// <param name="type">Botanical family.</param>
    /// <param name="variant">Explicit form.</param>
    /// <param name="view">Orthographic view.</param>
    [Theory]
    [MemberData(nameof(Views))]
    public void ProjectedOrgansHaveValidClosedBoundaries(ElementType type, Variant variant, ViewKind view)
    {
        var scene = FloraFactory.Create(Settings(type, variant));
        var plant = Assert.IsType<BotanicalPlant>(Assert.Single(scene.Elements));
        Assert.True(double.IsFinite(plant.Height) && plant.Height > 0);
        Assert.True(double.IsFinite(plant.FootprintRadius) && plant.FootprintRadius > 0);
        var items = new List<DepthItem>();
        plant.Emit(new RenderContext(Camera.For(view, 31), Fast), items);
        Assert.Contains(items, i => i.Occluders.Count > 0);
        Assert.All(items, item =>
        {
            Assert.True(double.IsFinite(item.Depth));
            Assert.All(item.Strokes, stroke => Assert.All(stroke.Points, p =>
                Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y))));
            if (item.Occluders.Count == 0) return;
            var polygon = Assert.Single(item.Occluders);
            Assert.True(Math.Abs(polygon.SignedArea()) > 1e-8);
            var outline = Assert.Single(item.Strokes, s => s.Kind == StrokeKind.Outline);
            Assert.True(outline.IsClosed);
            Assert.Equal(BoundaryRole.Silhouette, outline.Boundary);
            Assert.Equal(polygon.ToClosedPolyline().ToArray(), outline.Points.ToArray());
        });
    }

    /// <summary>Repeated exports of the same form remain deterministic even after rendering another view.</summary>
    /// <param name="type">Botanical family.</param>
    /// <param name="variant">Explicit form.</param>
    [Theory]
    [MemberData(nameof(Forms))]
    public void VectorExportIsRepeatable(ElementType type, Variant variant)
    {
        var scene = FloraFactory.Create(Settings(type, variant));
        Plate Render() => SceneRenderer.Render(scene, Camera.For(ViewKind.Elevation, 19), Fast);
        var a = Render();
        _ = SceneRenderer.Render(scene, Camera.For(ViewKind.Plan, 74), Fast);
        var b = Render();
        Assert.NotEmpty(a.Strokes);
        Assert.Contains(a.Strokes, s => s.Boundary == BoundaryRole.Silhouette);
        Assert.Equal(DxfExporter.Export(a), DxfExporter.Export(b));
        Assert.Equal(SvgExporter.Export(a, new SvgOptions { OptimizeForPlotter = false }),
            SvgExporter.Export(b, new SvgOptions { OptimizeForPlotter = false }));
    }

    /// <summary>New variants round-trip through the existing portable preset schema.</summary>
    /// <param name="type">Botanical family.</param>
    /// <param name="variant">Explicit form.</param>
    [Theory]
    [InlineData(ElementType.Fern, Variant.Upright)]
    [InlineData(ElementType.FloweringHerb, Variant.Clustered)]
    [InlineData(ElementType.Agave, Variant.CompactRosette)]
    [InlineData(ElementType.Cactus, Variant.Paddle)]
    public void PresetRoundTrips(ElementType type, Variant variant)
    {
        var source = new PlateConfiguration(Settings(type, variant), ViewKind.Axonometric, 42, new RenderOptions());
        var preset = PresetLibraryStore.Create("R10 specimen", source);
        var result = Assert.Single(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([preset])));
        Assert.Equal(preset.Id, result.Id);
        Assert.Equal(type, result.Configuration.Settings.Type);
        Assert.Equal(variant, result.Configuration.Settings.Variant);
        Assert.Equal(source.Options, result.Configuration.Options);
    }

    /// <summary>Checks that R10 appends enum values instead of renumbering persisted R09 values.</summary>
    [Fact]
    public void ExistingEnumValuesAreStable()
    {
        Assert.Equal(0, (int)ElementType.BroadleafTree);
        Assert.Equal(13, (int)ElementType.Composition);
        Assert.Equal(14, (int)ElementType.Fern);
        Assert.Equal(0, (int)Variant.Auto);
        Assert.Equal(13, (int)Variant.Irregular);
        Assert.Equal(14, (int)Variant.Arching);
        Assert.Equal(18, Enum.GetValues<ElementType>().Length);
        Assert.All(Forms, f => Assert.Contains((Variant)f[1], FloraFactory.VariantsOf((ElementType)f[0])));
    }

    /// <summary>Exercises the normal shaded renderer, texture and ground shadows for each new family.</summary>
    /// <param name="type">Botanical family.</param>
    /// <param name="variant">Explicit representative form.</param>
    [Theory]
    [InlineData(ElementType.Fern, Variant.Arching)]
    [InlineData(ElementType.FloweringHerb, Variant.Daisy)]
    [InlineData(ElementType.Agave, Variant.OpenRosette)]
    [InlineData(ElementType.Cactus, Variant.Columnar)]
    public void FullRenderingProducesFinitePlate(ElementType type, Variant variant)
    {
        var scene = FloraFactory.Create(Settings(type, variant));
        var plate = SceneRenderer.Render(scene, Camera.For(ViewKind.Axonometric, 25),
            new RenderOptions { ShadowFills = true, Dimensions = false, ShowGround = false });
        Assert.NotEmpty(plate.Strokes);
        Assert.Contains(plate.Strokes, s => s.Kind == StrokeKind.Detail);
        Assert.All(plate.Strokes, s => Assert.All(s.Points, p =>
            Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y))));
        Assert.All(plate.Fills, f => Assert.All(f.Shape.Points, p =>
            Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y))));
    }

    /// <summary>Ground shadow polygons are finite and nondegenerate for each new family.</summary>
    /// <param name="type">Botanical family with a seed-selected form.</param>
    [Theory]
    [InlineData(ElementType.Fern)]
    [InlineData(ElementType.FloweringHerb)]
    [InlineData(ElementType.Agave)]
    [InlineData(ElementType.Cactus)]
    public void GroundShadowsHaveFiniteGeometry(ElementType type)
    {
        var plant = Assert.Single(FloraFactory.Create(Settings(type, Variant.Auto)).Elements);
        var ground = new List<Polygon>();
        plant.EmitShadows(new Vec3(.4, -1, .6), ground);
        Assert.NotEmpty(ground);
        Assert.All(ground, p =>
        {
            Assert.True(p.Count >= 3 && Math.Abs(p.SignedArea()) > 1e-8);
            Assert.All(p.Points, q => Assert.True(double.IsFinite(q.X) && double.IsFinite(q.Y)));
        });
    }
}
