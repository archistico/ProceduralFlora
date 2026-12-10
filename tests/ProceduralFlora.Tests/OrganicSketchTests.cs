using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Exercises the R21 sketch policy, spatial contact approximation and grounded rosettes.</summary>
public sealed class OrganicSketchTests
{
    /// <summary>Style policies retain original controls and never introduce tonal output when shading is off.</summary>
    [Fact]
    public void SketchPolicyRetainsUserSwitches()
    {
        var requested = new RenderOptions { DrawingStyle = DrawingStyle.OrganicSketch, Shading = false,
            Shadows = false, ShadowFills = false, TextureDensity = 1.6, LostEdges = .7, OutlineStyle = OutlineStyle.ArtisticLostEdges };
        var actual = DrawingStyles.ResolveAppearance(requested);
        Assert.False(actual.Shading);
        Assert.False(actual.Shadows);
        Assert.False(actual.ShadowFills);
        Assert.Equal(1.2, actual.TextureDensity, 10);
        Assert.Equal(OutlineStyle.ContinuousSilhouette, actual.OutlineStyle);
        Assert.Equal(0, actual.LostEdges);
        Assert.Equal(.7, requested.LostEdges);
        Assert.True(DrawingStyles.GroupsFoliage(actual.DrawingStyle));
        Assert.Equal(3, (int)actual.DrawingStyle);
    }

    /// <summary>The tone response preserves fully lit paper and increases darkness with shadow or contact.</summary>
    [Fact]
    public void ToneSeparatesLightAndContact()
    {
        Assert.Equal(0, DrawingStyles.OrganicTone(1, 0, 0));
        Assert.Equal(1, DrawingStyles.OrganicTone(0, 1, 1));
        double baseline = DrawingStyles.OrganicTone(.5, 0, 0);
        Assert.True(DrawingStyles.OrganicTone(.5, .5, 0) > baseline);
        Assert.True(DrawingStyles.OrganicTone(.5, 0, .5) > baseline);
        double previous = 0;
        for (int i = 0; i <= 100; i++)
        {
            double tone = DrawingStyles.OrganicHatchTone(i / 100d);
            Assert.InRange(tone, previous, 1);
            if (i <= 35) Assert.Equal(0, tone);
            previous = tone;
        }
        Assert.Equal(1, previous);
    }

    /// <summary>Contact is bounded in three dimensions and excludes the receiver's own volume.</summary>
    [Fact]
    public void SphereContactIsLocalAndExcludesOwner()
    {
        var owner = new object();
        var casters = new ShadowCasters(new Vec3(0, -1, 0), includeContact: true);
        casters.AddSphere(Vec3.Zero, 2, .8, owner, 1);
        casters.Build();
        Assert.Equal(.8, casters.Contact(new Vec3(2, 0, 0)), 10);
        Assert.Equal(.4, casters.Contact(new Vec3(2.25, 0, 0)), 10);
        Assert.Equal(0, casters.Contact(new Vec3(2.5, 0, 0)));
        Assert.Equal(0, casters.Contact(new Vec3(0, 8, 0)));
        Assert.Equal(0, casters.Contact(Vec3.Zero, owner, 1));
        Assert.Equal(.8, casters.Contact(Vec3.Zero, owner, 2), 10);
    }

    /// <summary>Capsule contact uses all three coordinates, including the position along the light axis.</summary>
    [Fact]
    public void CapsuleContactUsesClosestWorldPoint()
    {
        var casters = new ShadowCasters(new Vec3(0, -1, 0), includeContact: true);
        casters.AddCapsule(Vec3.Zero, new Vec3(0, 10, 0), 2, .6, new object(), 0);
        casters.Build();
        Assert.Equal(.6, casters.Contact(new Vec3(2, 9, 0)), 10);
        Assert.Equal(.3, casters.Contact(new Vec3(2.25, 9, 0)), 10);
        Assert.Equal(0, casters.Contact(new Vec3(0, 13, 0)));
    }

    /// <summary>A contact can exist on the light-facing side of a volume without a directional shadow.</summary>
    [Fact]
    public void ContactAndDirectionalShadowRemainIndependent()
    {
        var casters = new ShadowCasters(new Vec3(0, -1, 0), includeContact: true);
        casters.AddSphere(Vec3.Zero, 2, .8, new object(), 0);
        casters.Build();
        var front = new Vec3(0, 2.25, 0);
        var rear = new Vec3(0, -2.25, 0);
        Assert.Equal(0, casters.Shadow(front));
        Assert.Equal(.8, casters.Shadow(rear), 10);
        Assert.Equal(casters.Contact(front), casters.Contact(rear), 10);
        Assert.True(casters.Contact(front) > 0);
    }

    /// <summary>Changing the light basis does not change Euclidean contact proximity.</summary>
    [Fact]
    public void ContactIsIndependentOfLightBasis()
    {
        double Sample(Vec3 light)
        {
            var casters = new ShadowCasters(light, includeContact: true);
            casters.AddCapsule(new Vec3(1, 0, 0), new Vec3(1, 3, 0), 2, .8, new object(), 0);
            casters.Build();
            return casters.Contact(new Vec3(3.25, 1.5, 0));
        }
        Assert.Equal(.4, Sample(new Vec3(0, -1, 0)), 10);
        Assert.Equal(Sample(new Vec3(0, -1, 0)), Sample(new Vec3(-1, -1, 1)), 10);
    }

    /// <summary>Large caster fallback remains queryable without allocating its entire projected footprint.</summary>
    [Fact]
    public void LargeCasterIsAvailableInSketchMode()
    {
        var casters = new ShadowCasters(new Vec3(0, -1, 0), includeContact: true);
        casters.AddSphere(Vec3.Zero, 100, .8, new object(), 0);
        casters.AddSphere(new Vec3(300, 0, 0), .1, .2, new object(), 0);
        casters.AddSphere(new Vec3(400, 0, 0), .1, .2, new object(), 0);
        casters.Build();
        Assert.Equal(.8, casters.Contact(new Vec3(100, 0, 0)), 10);
        Assert.Equal(.8, casters.Shadow(new Vec3(0, -200, 0)), 10);
        Assert.Equal(0, casters.Contact(new Vec3(150, 0, 0)));
    }

    /// <summary>Sketch-only changes never move the silhouette or the source geometry of the same tree.</summary>
    [Fact]
    public void SketchAndOutlineShareExteriorGeometry()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Seed = "Quercolia ventosa", Type = ElementType.BroadleafTree, Variant = Variant.Round });
        var options = new RenderOptions { Shading = false, Shadows = false, Dimensions = false, ShowGround = false, TextureDensity = 0 };
        foreach (var view in new[] { ViewKind.Elevation, ViewKind.Plan })
        {
            var camera = Camera.For(view, 31);
            var a = SceneRenderer.Render(scene, camera, options with { DrawingStyle = DrawingStyle.ArchitecturalOutline });
            var b = SceneRenderer.Render(scene, camera, options with { DrawingStyle = DrawingStyle.OrganicSketch, HatchSpacing = 1.1 });
            double Length(Plate plate) => plate.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).Sum(s => PolyOps.Length(s.Points));
            Assert.True(Length(a) > 0);
            Assert.Equal(Length(a), Length(b), 7);
            Assert.DoesNotContain(b.Strokes, s => s.Kind == StrokeKind.Hatch || s.Kind == StrokeKind.Shadow);
        }
    }

    /// <summary>The shaded sketch renders deterministically and retains actual hatch and silhouette strokes.</summary>
    [Fact]
    public void ShadedSketchExportsRepeatably()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Seed = "Quercolia ventosa", Type = ElementType.ConiferTree, Variant = Variant.Tiered });
        var camera = Camera.For(ViewKind.Elevation, 31);
        var options = new RenderOptions { DrawingStyle = DrawingStyle.OrganicSketch, Dimensions = false, ShowGround = false, Hatch = HatchStyle.Engraving };
        var a = SceneRenderer.Render(scene, camera, options);
        var b = SceneRenderer.Render(scene, camera, options);
        Assert.Contains(a.Strokes, s => s.Boundary == BoundaryRole.Silhouette);
        Assert.Contains(a.Strokes, s => s.Kind == StrokeKind.Hatch);
        Assert.Equal(SvgExporter.Export(a), SvgExporter.Export(b));
        Assert.Equal(DxfExporter.Export(a), DxfExporter.Export(b));
    }

    /// <summary>Both persistent stores and destination policies retain the selected sketch style.</summary>
    [Fact]
    public void SketchRoundTrips()
    {
        var configuration = new PlateConfiguration(new GenerationSettings { Seed = "Quercolia ventosa" }, ViewKind.Elevation, 31,
            new RenderOptions { DrawingStyle = DrawingStyle.OrganicSketch });
        var preset = PresetLibraryStore.Create("Sketch", configuration);
        Assert.Equal(configuration.Options, Assert.Single(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([preset]))).Configuration.Options);
        string path = Path.Combine(Path.GetTempPath(), "flora-sketch-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            PlateHistoryStore.Write(path, [configuration]);
            Assert.Equal(configuration.Options, Assert.Single(PlateHistoryStore.Read(path)).Options);
            foreach (var profile in Enum.GetValues<ExportProfile>())
                Assert.Equal(DrawingStyle.OrganicSketch, ExportProfiles.Resolve(configuration, profile).Configuration.Options.DrawingStyle);
        }
        finally { File.Delete(path); }
    }

    /// <summary>Both rosettes touch world ground even without ground decoration, at adult and young stages.</summary>
    /// <param name="variant">Explicit agave form.</param>
    /// <param name="growth">Uniform growth stage.</param>
    [Theory]
    [InlineData(Variant.OpenRosette, 1d)]
    [InlineData(Variant.CompactRosette, 1d)]
    [InlineData(Variant.OpenRosette, .35)]
    [InlineData(Variant.CompactRosette, .35)]
    public void AgaveTouchesGround(Variant variant, double growth)
    {
        foreach (var seed in new[] { "Quercolia ventosa", "Herba sinuosa" })
        {
            var scene = FloraFactory.Create(new GenerationSettings { Seed = seed, Type = ElementType.Agave, Variant = variant });
            foreach (double azimuth in new[] { 0d, 31d, 90d, 180d })
            {
                var camera = Camera.For(ViewKind.Elevation, azimuth);
                var options = new RenderOptions { Growth = growth, Dimensions = false, ShowGround = false, Shading = false,
                    Shadows = false, TextureDensity = 0 };
                var plate = SceneRenderer.Render(scene, camera, options);
                Assert.NotEmpty(plate.Strokes);
                Assert.Equal(0, plate.Strokes.Max(s => s.Bounds.MaxY), 7);
                Assert.True(plate.Strokes.Min(s => s.Bounds.MinY) < 0);
            }
        }
    }
}
