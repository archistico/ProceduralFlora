using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks the geometry and outlines of layered conifers.</summary>
public sealed class ConiferTests
{
    private static RenderOptions Fast => new()
    {
        Shading = false, Shadows = false, TextureDensity = 0, Dimensions = false, ShowGround = false
    };

    private static LayeredConifer Make(ConiferForm form, string seed = "Cedrus umbrata") => new(new LayeredConiferSpec
    {
        Form = form, Height = 120, CrownBase = form == ConiferForm.Tiered ? 0.42 : 0.05,
        Width = form == ConiferForm.Tiered ? 0.36 : form == ConiferForm.Spire ? 0.09 : 0.24,
        Tiers = 6, Pads = 3, Thickness = form == ConiferForm.Tiered ? 0.24 : 1,
        Needle = 1, Fullness = 0.9, Irregularity = 0.6
    }, Rng.FromString(seed));

    private static List<Polygon> Project(LayeredConifer tree, ViewKind view)
    {
        var items = new List<DepthItem>();
        tree.Emit(new RenderContext(Camera.For(view, 27), Fast), items);
        return items.SelectMany(item => item.Occluders).ToList();
    }

    /// <summary>Checks that a whorl projects multiple sprays and repeats its geometry for a fixed seed.</summary>
    [Theory]
    [InlineData(ConiferForm.Conical)]
    [InlineData(ConiferForm.Spire)]
    [InlineData(ConiferForm.Tiered)]
    public void Whorls_ContainMultipleProjectedSprays_AndDeterministicGeometry(ConiferForm form)
    {
        var a = Make(form);
        var b = Make(form);
        var pa = Project(a, ViewKind.Plan);
        var pb = Project(b, ViewKind.Plan);
        Assert.True(pa.Count >= 12); // six whorls, at least two sprays each; no plan-tier suppression
        Assert.Equal(pa.Count, pb.Count);
        for (int i = 0; i < pa.Count; i++) Assert.Equal(pa[i].Points.ToArray(), pb[i].Points.ToArray());
        Assert.Equal(a.Height, b.Height);
        Assert.Equal(a.FootprintRadius, b.FootprintRadius);
        var different = Project(Make(form, "Picea varia"), ViewKind.Plan);
        Assert.False(pa.SelectMany(p => p.Points).SequenceEqual(different.SelectMany(p => p.Points)));
    }

    /// <summary>Checks for visible tapered branches beneath the foliage of a tiered conifer.</summary>
    [Fact]
    public void TieredForm_EmitsExposedTaperedWoodSupportingSprays()
    {
        var tree = Make(ConiferForm.Tiered);
        var items = new List<DepthItem>();
        tree.Emit(new RenderContext(Camera.For(ViewKind.Plan, 27), Fast), items);
        var wood = items.Where(i => i.Occluders.Count == 1 && i.Strokes.Count == 2 &&
            i.Strokes.All(s => s.Kind == StrokeKind.Outline && s.Points.Count == 7)).ToArray();
        Assert.True(wood.Length >= 12);
        foreach (var item in wood)
        {
            var left = item.Strokes[0].Points;
            var right = item.Strokes[1].Points;
            Assert.True(left[0].DistanceTo(right[0]) > left[^1].DistanceTo(right[^1]));
        }
    }

    /// <summary>Checks that each form produces finite coordinates and protected boundaries in the selected view.</summary>
    [Theory]
    [InlineData(Variant.Conical, ViewKind.Elevation)]
    [InlineData(Variant.Conical, ViewKind.Plan)]
    [InlineData(Variant.Conical, ViewKind.Axonometric)]
    [InlineData(Variant.Spire, ViewKind.Elevation)]
    [InlineData(Variant.Spire, ViewKind.Plan)]
    [InlineData(Variant.Spire, ViewKind.Axonometric)]
    [InlineData(Variant.Tiered, ViewKind.Elevation)]
    [InlineData(Variant.Tiered, ViewKind.Plan)]
    [InlineData(Variant.Tiered, ViewKind.Axonometric)]
    public void NewForms_ProduceFiniteProtectedVectorGeometry(Variant variant, ViewKind view)
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = ElementType.ConiferTree, Variant = variant, Seed = "Cedrus umbrata" });
        var plate = SceneRenderer.Render(scene, Camera.For(view, 27), Fast);
        Assert.Contains(plate.Strokes, s => s.Boundary == BoundaryRole.Silhouette);
        foreach (var s in plate.Strokes)
        {
            Assert.True(s.Points.Count >= 2);
            Assert.All(s.Points, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y)));
        }
        Assert.Contains("<svg", SvgExporter.Export(plate));
        Assert.Contains("POLYLINE", DxfExporter.Export(plate));
    }

    /// <summary>Checks that lost-edge intensity preserves the exterior of each conifer form.</summary>
    [Theory]
    [InlineData(Variant.Conical)]
    [InlineData(Variant.Spire)]
    [InlineData(Variant.Tiered)]
    public void NewForms_KeepExteriorIndependentOfLostEdges(Variant variant)
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = ElementType.ConiferTree, Variant = variant, Seed = "Picea varia" });
        var camera = Camera.For(ViewKind.Elevation, 15);
        var a = SceneRenderer.Render(scene, camera, Fast with { LostEdges = 0 });
        var b = SceneRenderer.Render(scene, camera, Fast with { LostEdges = 1 });
        var sa = a.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).ToArray();
        var sb = b.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).ToArray();
        Assert.NotEmpty(sa);
        Assert.Equal(sa.Length, sb.Length);
        for (int i = 0; i < sa.Length; i++) Assert.Equal(sa[i].Points.ToArray(), sb[i].Points.ToArray());
    }
}
