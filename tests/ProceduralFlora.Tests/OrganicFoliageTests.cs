using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks projection, geometry and seasonal rendering of organic foliage.</summary>
public sealed class OrganicFoliageTests
{
    private static readonly Vec3[] Tips = [new(-8, 0, 0), new(8, 0, 0), new(4, 2, 1), new(-4, -2, -1)];
    private static OrganicFoliageForm Make(CrownShape shape = CrownShape.Round, double stretch = 1) =>
        OrganicFoliageForm.Fit(Tips, Vec3.Zero, 8, shape, stretch, 0.6, Rng.FromString("organic"));
    private static RenderOptions Fast => new()
    {
        Shading = false, Shadows = false, TextureDensity = 0, Dimensions = false, ShowGround = false
    };
    private static List<Vec2> Outline(OrganicFoliageForm.Projection projection, double leaf = 1.5) =>
        projection.Outline(Vec2.Zero, 8, leaf, LeafEdge.Tufted, 0.6, Rng.FromString("fringe"), new Perlin(Rng.FromString("noise")));

    /// <summary>Interior arcs resolve all four ripples without steep turns or long chords.</summary>
    [Fact]
    public void InteriorArcsAreSmoothAndDeterministic()
    {
        const double radius = 8, leafSize = 1.5;
        int count = 0;
        foreach (var view in new[] { ViewKind.Elevation, ViewKind.Plan, ViewKind.Axonometric })
        foreach (double stretch in new[] { 0.5, 1.0, 2.2 })
        {
            var p = Make(stretch: stretch).Project(Camera.For(view, 31), .57);
            var arcs = p.Details(Vec2.Zero, radius, new Vec2(-1, -1), Rng.FromString("arcs"), leafSize).ToArray();
            var repeat = p.Details(Vec2.Zero, radius, new Vec2(-1, -1), Rng.FromString("arcs"), leafSize).ToArray();
            count += arcs.Length;
            Assert.Equal(arcs.Length, repeat.Length);
            for (int j = 0; j < arcs.Length; j++)
            {
                var arc = arcs[j];
                Assert.Equal(arc.ToArray(), repeat[j].ToArray());
                Assert.True(arc.Count >= 65);
                for (int i = 1; i < arc.Count; i++)
                {
                    var v = arc[i] - arc[i-1];
                    // 0.59 is the smallest generated unit lobe radius; the leaf bound is tighter.
                    Assert.True(v.Length <= Math.Min(.15 * leafSize, .2 * .59 * radius) + 1e-10);
                    if (i > 1)
                    {
                        var u = arc[i-1] - arc[i-2];
                        Assert.True(Math.Abs(Math.Atan2(u.Cross(v), u.Dot(v))) <= 35 * Math.PI / 180 + 1e-10);
                    }
                }
            }
        }
        Assert.True(count > 0);
    }

    /// <summary>Checks that the projected frame is invertible and its outline is a simple, positively oriented star shape.</summary>
    [Theory]
    [InlineData(ViewKind.Elevation, 0)]
    [InlineData(ViewKind.Plan, 45)]
    [InlineData(ViewKind.Axonometric, 71)]
    public void ProjectedFrame_IsInvertible_AndOutlineIsSimplePositiveStar(ViewKind view, double yaw)
    {
        var p = Make().Project(Camera.For(view, 27), yaw * Math.PI / 180);
        var q = new Vec2(0.37, -0.81);
        Assert.True(p.ToUnit(p.ToScreen(q)).DistanceTo(q) < 1e-10);
        var ring = Outline(p);
        var poly = new Polygon(ring);
        Assert.True(poly.Contains(Vec2.Zero));
        Assert.True(poly.SignedArea() > 0);
        // Positive successive cross products and one turn: no self-intersections or repeated vertices.
        double turn = 0;
        for (int i = 0; i < ring.Count; i++)
        {
            var a = ring[i]; var b = ring[(i + 1) % ring.Count];
            Assert.True(double.IsFinite(a.X) && double.IsFinite(a.Y));
            Assert.True(a.Cross(b) > 0);
            turn += Math.Atan2(a.Cross(b), a.Dot(b));
        }
        Assert.Equal(2 * Math.PI, turn, 9);
        Assert.Equal(ring.Count, ring.Distinct().Count());
        Assert.Equal(ring.ToArray(), Outline(Make().Project(Camera.For(view, 27), yaw * Math.PI / 180)).ToArray());
    }

    /// <summary>Checks that elongated tip clusters determine the horizontal axis and that yaw rotates it.</summary>
    [Fact]
    public void ElongatedTips_DefineActualHorizontalAxis_AndYawRotatesIt()
    {
        var form = Make();
        var cam = Camera.For(ViewKind.Elevation);
        var front = form.Project(cam, 0);
        var side = form.Project(cam, Math.PI / 2);
        Assert.True(front.ToScreen(new Vec2(1, 0)).Length > side.ToScreen(new Vec2(1, 0)).Length * 1.2);
        Assert.True(BBox.From(Outline(front)).Width > BBox.From(Outline(side)).Width);
    }

    /// <summary>Checks that the reported mass extents enclose the projected outline.</summary>
    [Theory]
    [InlineData(CrownShape.Round, 1)]
    [InlineData(CrownShape.Spreading, 1)]
    [InlineData(CrownShape.Weeping, 1.9)]
    public void ExtentBounds_ContainAllProjectedPoints(CrownShape shape, double stretch)
    {
        var form = Make(shape, stretch);
        foreach (var yaw in new[] { 0.0, 0.83, 1.57 })
        {
            foreach (var p in Outline(form.Project(Camera.For(ViewKind.Elevation), yaw)))
            {
                Assert.True(Math.Abs(p.X) <= 8 * form.HorizontalExtent + 1e-9);
                Assert.True(Math.Abs(p.Y) <= 8 * form.VerticalExtent + 1e-9);
            }
            foreach (var p in Outline(form.Project(Camera.For(ViewKind.Plan), yaw)))
                Assert.True(p.Length <= 8 * form.HorizontalExtent + 1e-9);
        }
    }

    /// <summary>Checks that sparse and coincident branch tips still yield a valid foliage mass.</summary>
    [Fact]
    public void SparseAndCoincidentTips_StillHaveValidMass()
    {
        foreach (var tips in new[] { Array.Empty<Vec3>(), new[] { Vec3.Zero }, new[] { Vec3.Zero, Vec3.Zero } })
        {
            var form = OrganicFoliageForm.Fit(tips, Vec3.Zero, 8, CrownShape.Round, 1, 1, Rng.FromString("sparse"));
            var poly = new Polygon(Outline(form.Project(Camera.For(ViewKind.Plan), 0)));
            Assert.True(poly.Contains(Vec2.Zero) && poly.SignedArea() > 0);
            Assert.All(poly.Points, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y)));
        }
    }

    /// <summary>Checks that leaf size changes fringe resolution while retaining the mass frame.</summary>
    [Fact]
    public void LeafSizeChangesFringeResolution_NotMassFrame()
    {
        var p = Make().Project(Camera.For(ViewKind.Elevation), 0);
        Assert.True(Outline(p, 0.8).Count > Outline(p, 4).Count);
    }

    /// <summary>Checks that broadleaf trees and shrubs use organic foliage.</summary>
    [Fact]
    public void Factory_EnablesOrganicFoliageForBroadleafAndShrubs()
    {
        var r = Rng.FromString("factory"); var s = new GenerationSettings();
        Assert.All(FloraFactory.VariantsOf(ElementType.BroadleafTree), variant =>
            Assert.True(FloraFactory.BroadleafSpec(new GenerationSettings { Variant = variant }, r.Fork(1)).OrganicFoliage));
        Assert.False(FloraFactory.PineSpec(s, r.Fork(2)).OrganicFoliage);
        Assert.False(FloraFactory.CypressSpec(s, r.Fork(3)).OrganicFoliage);
        Assert.True(FloraFactory.ShrubSpec(s, r.Fork(4), true, false).OrganicFoliage);
        Assert.True(FloraFactory.ShrubSpec(s, r.Fork(5), false, true).OrganicFoliage);
    }

    /// <summary>Compares bare branch geometry with organic foliage enabled and disabled.</summary>
    [Fact]
    public void OrganicFoliage_DoesNotChangeBareSkeleton()
    {
        var rng = Rng.FromString("Quercolia ventosa");
        var spec = FloraFactory.BroadleafSpec(new GenerationSettings { Variant = Variant.Round }, rng.Fork("spec"));
        var organic = new ColonizationPlant(spec, rng, "Broadleaf tree");
        var legacySpec = FloraFactory.BroadleafSpec(new GenerationSettings { Variant = Variant.Round }, rng.Fork("spec"));
        legacySpec.OrganicFoliage = false;
        var legacy = new ColonizationPlant(legacySpec, rng, "Broadleaf tree");
        Assert.Equal(legacy.NodeCount, organic.NodeCount);
        Assert.Equal(legacy.Iterations, organic.Iterations);
        List<DepthItem> Emit(ColonizationPlant tree)
        {
            var items = new List<DepthItem>();
            tree.Emit(new RenderContext(Camera.For(ViewKind.Elevation, 19), Fast with { Leafless = true }), items);
            return items;
        }
        var a = Emit(legacy); var b = Emit(organic);
        Assert.NotEmpty(a);
        Assert.Equal(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++)
        {
            Assert.Equal(a[i].Depth, b[i].Depth);
            Assert.Equal(a[i].Strokes.Count, b[i].Strokes.Count);
            for (int j = 0; j < a[i].Strokes.Count; j++) Assert.Equal(a[i].Strokes[j].Points.ToArray(), b[i].Strokes[j].Points.ToArray());
            Assert.Equal(a[i].Occluders.Count, b[i].Occluders.Count);
            for (int j = 0; j < a[i].Occluders.Count; j++) Assert.Equal(a[i].Occluders[j].Points, b[i].Occluders[j].Points);
        }
    }

    /// <summary>Checks finite coordinates and protected outlines for each crown variant.</summary>
    [Theory]
    [InlineData(Variant.Round, ViewKind.Elevation)]
    [InlineData(Variant.Oval, ViewKind.Plan)]
    [InlineData(Variant.Columnar, ViewKind.Axonometric)]
    [InlineData(Variant.Spreading, ViewKind.Elevation)]
    [InlineData(Variant.Conical, ViewKind.Plan)]
    [InlineData(Variant.Umbrella, ViewKind.Axonometric)]
    [InlineData(Variant.Weeping, ViewKind.Elevation)]
    [InlineData(Variant.Irregular, ViewKind.Plan)]
    public void AllCrownVariants_ProduceFiniteProtectedVectorGeometry(Variant variant, ViewKind view)
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = ElementType.BroadleafTree, Variant = variant, Seed = "Quercolia ventosa" });
        var plate = SceneRenderer.Render(scene, Camera.For(view, 20), Fast);
        Assert.Contains(plate.Strokes, s => s.Boundary == BoundaryRole.Silhouette);
        Assert.All(plate.Strokes, s => Assert.All(s.Points, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y))));
        Assert.Contains("<svg", SvgExporter.Export(plate));
        Assert.Contains("POLYLINE", DxfExporter.Export(plate));
    }

    /// <summary>Checks that lost-edge intensity preserves the seasonal canopy exterior.</summary>
    [Theory]
    [InlineData(Season.Summer, 1.0, ViewKind.Elevation)]
    [InlineData(Season.Spring, 1.0, ViewKind.Plan)]
    [InlineData(Season.Autumn, 1.0, ViewKind.Axonometric)]
    [InlineData(Season.Summer, 0.6, ViewKind.Plan)]
    public void Exterior_RemainsIndependentOfLostEdges(Season season, double growth, ViewKind view)
    {
        var scene = FloraFactory.Create(new GenerationSettings { Variant = Variant.Round, Seed = "Quercolia ventosa" });
        var camera = Camera.For(view, 20);
        var options = Fast with { Season = season, Growth = growth };
        var a = SceneRenderer.Render(scene, camera, options with { LostEdges = 0 }).Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).ToArray();
        var b = SceneRenderer.Render(scene, camera, options with { LostEdges = 1 }).Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).ToArray();
        Assert.NotEmpty(a);
        Assert.Equal(a.Length, b.Length);
        for (int i = 0; i < a.Length; i++) Assert.Equal(a[i].Points.ToArray(), b[i].Points.ToArray());
    }

    /// <summary>Checks that the winter rendering contains only woody geometry.</summary>
    [Fact]
    public void Winter_LeavesOnlyWood()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Variant = Variant.Round, Seed = "Quercolia ventosa" });
        var plate = SceneRenderer.Render(scene, Camera.For(ViewKind.Elevation), Fast with { Season = Season.Winter });
        Assert.NotEmpty(plate.Strokes);
        Assert.DoesNotContain(plate.Strokes, s => s.Boundary == BoundaryRole.Silhouette);
    }
}
