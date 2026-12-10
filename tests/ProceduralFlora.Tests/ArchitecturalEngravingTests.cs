using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks geometry-aligned engraving, tone layers and preservation of the source scene.</summary>
public sealed class ArchitecturalEngravingTests
{
    /// <summary>Builds a long rectangular region rotated about its centre.</summary>
    private static Polygon Region(double angle = 0) => new(new Vec2[] { new(-9, -3), new(9, -3), new(9, 3), new(-9, 3) }.Select(p => p.Rotate(angle)));

    /// <summary>Checks two undirected orientations for equivalence modulo pi.</summary>
    private static void SameAxis(double expected, double actual) => Assert.Equal(0, Math.Sin(expected - actual), 8);

    /// <summary>The main direction follows the projected long axis as the region rotates.</summary>
    [Theory]
    [InlineData(0d)]
    [InlineData(0.7)]
    [InlineData(-1.1)]
    public void PrincipalAxisFollowsRegion(double angle) => SameAxis(angle, EngravingHatch.PrincipalAngle(Region(angle), -0.8));

    /// <summary>Boundary winding, translation and subdividing edges do not alter the orientation.</summary>
    [Fact]
    public void AxisIsStableUnderEquivalentRings()
    {
        var poly = Region(.37);
        var split = new List<Vec2>();
        for (int i = 0; i < poly.Count; i++)
        {
            var a = poly.Points[i]; var b = poly.Points[(i + 1) % poly.Count];
            split.Add(a); split.Add(Vec2.Lerp(a, b, .23));
        }
        var changed = new Polygon(split.AsEnumerable().Reverse().Select(p => p + new Vec2(200, -30)));
        SameAxis(EngravingHatch.PrincipalAngle(poly, 0), EngravingHatch.PrincipalAngle(changed, 0));
    }

    /// <summary>Symmetric and degenerate regions use the supplied fallback rather than unstable angles.</summary>
    [Fact]
    public void SymmetricRegionsUseFallback()
    {
        var square = new Polygon([new Vec2(-2, -2), new Vec2(2, -2), new Vec2(2, 2), new Vec2(-2, 2)]);
        Assert.Equal(-.8, EngravingHatch.PrincipalAngle(square, -.8));
        Assert.Equal(-.8, EngravingHatch.PrincipalAngle(new Polygon([Vec2.Zero, Vec2.Zero, Vec2.Zero]), -.8));
    }

    /// <summary>Fully lit regions produce no hatching.</summary>
    [Fact]
    public void LightPaperIsPreserved() => Assert.Empty(EngravingHatch.Lines(new Hatching.ToneField(Region(), _ => .1, .6), .6, .3));

    /// <summary>Midtones have one direction; dense shadows introduce a second direction.</summary>
    [Fact]
    public void CrossingIsReservedForDeepTones()
    {
        const double angle = .3;
        var poly = Region();
        var mid = EngravingHatch.Lines(new Hatching.ToneField(poly, _ => .65, .6), .6, angle);
        var dark = EngravingHatch.Lines(new Hatching.ToneField(poly, _ => 1, .6), .6, angle);
        double Direction(List<Vec2> line) { var d = line[^1] - line[0]; return Math.Atan2(d.Y, d.X); }
        Assert.NotEmpty(mid);
        Assert.All(mid, line => SameAxis(angle, Direction(line)));
        Assert.Contains(dark, line => Math.Abs(Math.Sin(Direction(line) - angle - 65 * Math.PI / 180)) < 1e-8);
        Assert.True(dark.Count > mid.Count);
        Assert.All(dark.SelectMany(line => line), point => { Assert.InRange(point.X, -9.000001, 9.000001); Assert.InRange(point.Y, -3.000001, 3.000001); });
    }

    /// <summary>The policy fixes only the intended controls and preserves the requested detail and shading switches.</summary>
    [Fact]
    public void AppearancePreservesControlsAndMasses()
    {
        var requested = new RenderOptions { DrawingStyle = DrawingStyle.ArchitecturalEngraving, Hatch = HatchStyle.Dashed,
            Shading = false, Shadows = false, ShadowFills = false, TextureDensity = 1.6, LostEdges = .7 };
        var actual = DrawingStyles.ResolveAppearance(requested);
        Assert.Equal(4, (int)actual.DrawingStyle);
        Assert.Equal(HatchStyle.Engraving, actual.Hatch);
        Assert.Equal(HatchStyle.Dashed, requested.Hatch);
        Assert.Equal(OutlineStyle.ContinuousSilhouette, actual.OutlineStyle);
        Assert.Equal(0, actual.LostEdges);
        Assert.Equal(1.6, actual.TextureDensity);
        Assert.False(actual.Shading || actual.Shadows || actual.ShadowFills);
        Assert.False(DrawingStyles.GroupsFoliage(actual.DrawingStyle));
        Assert.True(DrawingStyles.UsesContact(actual.DrawingStyle));
    }

    /// <summary>Tonal components are independent and fully lit unobstructed surfaces stay white.</summary>
    [Fact]
    public void ToneUsesLightAndContactSeparately()
    {
        Assert.Equal(0, DrawingStyles.EngravingTone(1, 0, 0));
        Assert.Equal(1, DrawingStyles.EngravingTone(0, 1, 1));
        var basic = DrawingStyles.EngravingTone(.5, 0, 0);
        Assert.True(DrawingStyles.EngravingTone(.5, .5, 0) > basic);
        Assert.True(DrawingStyles.EngravingTone(.5, 0, .5) > basic);
        Assert.Equal(.4, DrawingStyles.ShadowStrength(DrawingStyle.ArchitecturalEngraving, .4));
    }

    /// <summary>The renderer uses the same contact registry for both contact-enabled styles.</summary>
    [Fact]
    public void ContactIsEnabledForEngraving()
    {
        var owner = new object();
        var casters = new ShadowCasters(new Vec3(0, -1, 0), includeContact: true);
        casters.AddSphere(Vec3.Zero, 2, .8, owner, 1);
        casters.Build();
        var ctx = new RenderContext(Camera.For(ViewKind.Elevation, 0), new RenderOptions { DrawingStyle = DrawingStyle.ArchitecturalEngraving }) { Casters = casters };
        Assert.Equal(.4, ctx.ContactAt(new Vec3(2.25, 0, 0), new object(), 0), 10);
        Assert.Equal(0, ctx.ContactAt(Vec3.Zero, owner, 1));
    }

    /// <summary>Unshaded rendering preserves classified exterior boundaries for the same source scene.</summary>
    [Fact]
    public void SilhouetteSurvivesStyleChange()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Seed = "Quercolia ventosa", Type = ElementType.BroadleafTree, Variant = Variant.Round });
        var camera = Camera.For(ViewKind.Elevation, 31);
        var options = new RenderOptions { Shading = false, Shadows = false, ShowGround = false, Dimensions = false, TextureDensity = 0, LostEdges = 0 };
        var a = SceneRenderer.Render(scene, camera, options);
        var b = SceneRenderer.Render(scene, camera, options with { DrawingStyle = DrawingStyle.ArchitecturalEngraving });
        double Length(Plate plate) => plate.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).Sum(s => PolyOps.Length(s.Points));
        Assert.True(Length(a) > 0);
        Assert.Equal(Length(a), Length(b), 7);
    }

    /// <summary>A shaded conifer exports deterministically in the new style.</summary>
    [Fact]
    public void EngravingExportsRepeatably()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Seed = "Quercolia ventosa", Type = ElementType.ConiferTree, Variant = Variant.Tiered });
        var options = new RenderOptions { DrawingStyle = DrawingStyle.ArchitecturalEngraving, Dimensions = false, ShowGround = false };
        var camera = Camera.For(ViewKind.Elevation, 31);
        var a = SceneRenderer.Render(scene, camera, options);
        var b = SceneRenderer.Render(scene, camera, options);
        Assert.Contains(a.Strokes, s => s.Kind == StrokeKind.Hatch);
        Assert.Equal(SvgExporter.Export(a), SvgExporter.Export(b));
        Assert.Equal(DxfExporter.Export(a), DxfExporter.Export(b));
    }

    /// <summary>Saved settings and export destinations retain the style without replacing the requested hatch preference.</summary>
    [Fact]
    public void EngravingRoundTrips()
    {
        var config = new PlateConfiguration(new GenerationSettings { Seed = "Quercolia ventosa" }, ViewKind.Elevation, 31,
            new RenderOptions { DrawingStyle = DrawingStyle.ArchitecturalEngraving, Hatch = HatchStyle.Dashed });
        var preset = PresetLibraryStore.Create("Engraving", config);
        Assert.Equal(config.Options, Assert.Single(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([preset]))).Configuration.Options);
        string path = Path.Combine(Path.GetTempPath(), "flora-engraving-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            PlateHistoryStore.Write(path, [config]);
            Assert.Equal(config.Options, Assert.Single(PlateHistoryStore.Read(path)).Options);
            foreach (var profile in Enum.GetValues<ExportProfile>())
                Assert.Equal(DrawingStyle.ArchitecturalEngraving, ExportProfiles.Resolve(config, profile).Configuration.Options.DrawingStyle);
        }
        finally { File.Delete(path); }
    }
}
