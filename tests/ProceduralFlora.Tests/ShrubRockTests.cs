using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Regression checks for the organic shrubs and protected rock outlines introduced in R06.</summary>
public sealed class ShrubRockTests
{
    private static RenderOptions Fast => new()
    {
        Shading = false, Shadows = false, TextureDensity = 0, Dimensions = false, ShowGround = false
    };

    /// <summary>Checks that a rock has one protected, closed exterior in each view.</summary>
    [Theory]
    [InlineData(RockStyle.Boulder, ViewKind.Elevation)]
    [InlineData(RockStyle.Boulder, ViewKind.Plan)]
    [InlineData(RockStyle.Boulder, ViewKind.Axonometric)]
    [InlineData(RockStyle.Pebble, ViewKind.Elevation)]
    [InlineData(RockStyle.Pebble, ViewKind.Plan)]
    [InlineData(RockStyle.Pebble, ViewKind.Axonometric)]
    [InlineData(RockStyle.Stratified, ViewKind.Elevation)]
    [InlineData(RockStyle.Stratified, ViewKind.Plan)]
    [InlineData(RockStyle.Stratified, ViewKind.Axonometric)]
    public void Rock_EmitsOneProtectedClosedHull(RockStyle style, ViewKind view)
    {
        var rng = Rng.FromString("weathered stone");
        var rock = new Rock(RockSpec.Random(rng.Fork("spec"), new GenerationSettings(), style), rng);
        var items = new List<DepthItem>();
        rock.Emit(new RenderContext(Camera.For(view, 27), Fast), items);
        var item = Assert.Single(items);
        var hull = Assert.Single(item.Occluders);
        var outline = Assert.Single(item.Strokes, s => s.Kind == StrokeKind.Outline);
        Assert.True(outline.IsClosed);
        Assert.Equal(BoundaryRole.Silhouette, outline.Boundary);
        Assert.Equal(hull.ToClosedPolyline().ToArray(), outline.Points.ToArray());
        Assert.True(Math.Abs(hull.SignedArea()) > 0);
        var drawing = new Drawing();
        drawing.Compose(items);
        drawing.Cleanup();
        Assert.Equal(outline.Points.ToArray(), Assert.Single(drawing.Strokes, s => s.Kind == StrokeKind.Outline).Points.ToArray());
    }

    /// <summary>Checks repeatable rendering for the revised shrub and rock forms.</summary>
    [Theory]
    [InlineData(ElementType.RoundedShrub, Variant.Round, ViewKind.Elevation)]
    [InlineData(ElementType.SpreadingShrub, Variant.Spreading, ViewKind.Plan)]
    [InlineData(ElementType.FloweringShrub, Variant.Round, ViewKind.Axonometric)]
    [InlineData(ElementType.Boulder, Variant.Auto, ViewKind.Elevation)]
    [InlineData(ElementType.Pebble, Variant.Auto, ViewKind.Plan)]
    [InlineData(ElementType.StratifiedRock, Variant.Auto, ViewKind.Axonometric)]
    [InlineData(ElementType.RockCluster, Variant.Auto, ViewKind.Elevation)]
    public void RevisedFamilies_RenderDeterministically(ElementType type, Variant variant, ViewKind view)
    {
        Plate Make() => SceneRenderer.Render(FloraFactory.Create(new GenerationSettings
        {
            Type = type, Variant = variant, Seed = "Quercolia ventosa"
        }), Camera.For(view, 22), Fast);
        var a = Make(); var b = Make();
        Assert.NotEmpty(a.Strokes);
        Assert.All(a.Strokes, s => Assert.All(s.Points, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y))));
        Assert.Contains(a.Strokes, s => s.Boundary == BoundaryRole.Silhouette);
        Assert.Equal(DxfExporter.Export(a), DxfExporter.Export(b));
    }

    /// <summary>Checks that shrub specifications enable organic foliage and multiple stems.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ShrubSpec_UsesOrganicFoliageAndMultipleStems(bool spreading, bool flowering)
    {
        var spec = FloraFactory.ShrubSpec(new GenerationSettings(), Rng.FromString("shrub"), spreading, flowering);
        Assert.True(spec.OrganicFoliage);
        Assert.True(spec.Roots >= 3);
        Assert.True(spec.LeafSize > 0);
        Assert.Equal(spreading ? CrownShape.Spreading : CrownShape.Round, spec.Shape);
        Assert.Equal(spreading ? 0.85 : 0.95, spec.MassStretch);
        Assert.Equal(flowering, spec.Flowers > 0);
    }
}
