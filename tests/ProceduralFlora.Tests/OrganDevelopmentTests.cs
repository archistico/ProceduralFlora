using System.Text;
using System.Text.Json.Nodes;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks R31 phyllotaxis, local growth, ground anchoring, visibility geometry and legacy snapshots.</summary>
public sealed class OrganDevelopmentTests
{
    private static GenerationSettings Settings(ElementType type, Variant form, bool enabled = true) => new()
    { Type = type, Variant = form, Seed = "Botanica linearis", DevelopingOrgans = enabled, BranchDensity = .25, Foliage = .3 };
    private static RenderOptions Fast => new() { Shading = false, Shadows = false, TextureDensity = 0, ShowGround = false, Dimensions = false };
    private static BotanicalPlant Plant(GenerationSettings settings) => Assert.IsType<BotanicalPlant>(Assert.Single(FloraFactory.Create(settings).Elements));
    private static List<DepthItem> Items(BotanicalPlant plant, double growth, ViewKind view = ViewKind.Plan, double azimuth = 0)
    {
        var items = new List<DepthItem>();
        plant.Emit(new RenderContext(Camera.For(view, azimuth), Fast with { Growth = growth }), items);
        return items;
    }

    /// <summary>Vogel positions follow the square-root radius law, including a central sample.</summary>
    [Fact]
    public void VogelRadialLaw()
    {
        Assert.Equal(Vec2.Zero, OrganDevelopment.Vogel(0, 1));
        for (int i = 0; i < 96; i++)
            Assert.InRange(Math.Abs(OrganDevelopment.Vogel(i, 96).LengthSquared - i / 95d), 0, 1e-12);
    }

    /// <summary>Consecutive noncentral samples differ by the fixed golden divergence angle.</summary>
    [Fact]
    public void VogelDivergence()
    {
        for (int i = 1; i < 31; i++)
        {
            var a = OrganDevelopment.Vogel(i, 32, .3).Normalized();
            var b = OrganDevelopment.Vogel(i + 1, 32, .3).Normalized();
            Assert.InRange(Math.Abs(a.Dot(b) - Math.Cos(OrganDevelopment.GoldenAngle)), 0, 1e-12);
        }
    }

    /// <summary>Local growth respects emergence, full maturity and input domain.</summary>
    [Fact]
    public void MaturityEndpoints()
    {
        Assert.Equal(0d, OrganDevelopment.Maturity(.25, .4));
        Assert.Equal(0d, OrganDevelopment.Maturity(.4, .4));
        Assert.InRange(OrganDevelopment.Maturity(.7, .4), .49999999, .50000001);
        Assert.Equal(1d, OrganDevelopment.Maturity(1, .4));
        Assert.Throws<ArgumentOutOfRangeException>(() => OrganDevelopment.Maturity(.3, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => OrganDevelopment.Vogel(3, 3));
    }

    /// <summary>Older leaves mature at least as quickly as later leaves, and each age curve is monotone.</summary>
    [Fact]
    public void PhaseEffect()
    {
        double last = 0;
        for (int i = 0; i <= 100; i++)
        {
            double g = i / 100d, young = OrganDevelopment.Maturity(g, .65), old = OrganDevelopment.Maturity(g, .1);
            Assert.True(old >= young && young >= last);
            last = young;
        }
    }

    /// <summary>The staged blade remains attached to the scaled supporting axis and restores exact adult points.</summary>
    [Fact]
    public void AttachmentAndAdultIdentity()
    {
        var a = new Vec3(1, 2, 3); var tip = new Vec3(1, 12, 3); var p = new Vec3(3, 7, 3);
        Assert.Equal(OrganDevelopment.ScalePlant(a, .4), OrganDevelopment.BladePoint(a, a, tip, .4, .3));
        Assert.Equal(p, OrganDevelopment.BladePoint(p, a, tip, 1, 1));
    }

    /// <summary>Transverse growth lags behind longitudinal growth, rather than uniformly shrinking the blade.</summary>
    [Fact]
    public void DifferentialBladeShape()
    {
        var p = OrganDevelopment.BladePoint(new Vec3(2, 5, 0), Vec3.Zero, new Vec3(0, 10, 0), 1, .5);
        Assert.InRange(p.X, .78, .79);
        Assert.Equal(2.5, p.Y, 10);
    }

    /// <summary>Both agaves gain visible organs as time increases and retain their original adult geometry.</summary>
    [Fact]
    public void RosetteStages()
    {
        foreach (var form in new[] { Variant.OpenRosette, Variant.CompactRosette })
        {
            var plant = Plant(Settings(ElementType.Agave, form));
            var original = Plant(Settings(ElementType.Agave, form, false));
            Assert.True(plant.SupportsGrowth);
            Assert.False(original.SupportsGrowth);
            int early = Items(plant, .25).Count, middle = Items(plant, .5).Count, adult = Items(plant, 1).Count;
            Assert.True(early > 0 && early < middle && middle < adult);
            Assert.Equal(Items(original, 1).SelectMany(x => x.Strokes).SelectMany(s => s.Points).ToArray(),
                Items(plant, 1).SelectMany(x => x.Strokes).SelectMany(s => s.Points).ToArray());
        }
    }

    /// <summary>Experimental rosettes retain their shared ground attachment throughout staged projections.</summary>
    [Fact]
    public void RosetteGround()
    {
        foreach (var form in new[] { Variant.OpenRosette, Variant.CompactRosette })
        foreach (double g in new[] { .25, .5, .8, 1d })
        foreach (double az in new[] { 0d, 90, 180, 270 })
        {
            var points = Items(Plant(Settings(ElementType.Agave, form)), g, ViewKind.Elevation, az)
                .SelectMany(i => i.Strokes).SelectMany(s => s.Points).ToArray();
            Assert.NotEmpty(points);
            Assert.All(points, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y) && p.Y <= 1e-8));
            Assert.Contains(points, p => Math.Abs(p.Y) < 1e-8 && Math.Abs(p.X) < 1e-8);
        }
    }

    /// <summary>With vertical light the staged agave shadow equals its plan occluders, before global composition.</summary>
    [Fact]
    public void GroundShadowMatchesStage()
    {
        var plant = Plant(Settings(ElementType.Agave, Variant.OpenRosette));
        foreach (double g in new[] { .45, .8, 1d })
        {
            var polygons = Items(plant, g).SelectMany(i => i.Occluders).ToArray();
            var shadows = new List<Polygon>(); plant.EmitShadows(-Vec3.UnitY, shadows, Fast with { Growth = g });
            Assert.NotEmpty(polygons);
            Assert.Equal(polygons.Length, shadows.Count);
            for (int i = 0; i < polygons.Length; i++)
            {
                Assert.Equal(polygons[i].Points.Length, shadows[i].Points.Length);
                for (int j = 0; j < polygons[i].Points.Length; j++)
                    Assert.True(polygons[i].Points[j].DistanceTo(shadows[i].Points[j]) < 1e-8);
            }
        }
    }

    /// <summary>Fern pinnules emerge progressively while stalks remain connected to their scaled base.</summary>
    [Fact]
    public void FernStages()
    {
        foreach (var form in new[] { Variant.Arching, Variant.Upright })
        {
            var plant = Plant(Settings(ElementType.Fern, form));
            Assert.True(plant.SupportsGrowth);
            Assert.True(Items(plant, .25).Count < Items(plant, .65).Count);
            Assert.True(Items(plant, .65).Count < Items(plant, 1).Count);
        }
    }

    /// <summary>Every projected pinnule base belongs to a real sampled rachis segment at the requested age.</summary>
    [Fact]
    public void FernAttachments()
    {
        var plant = Plant(Settings(ElementType.Fern, Variant.Arching));
        foreach (double g in new[] { .45, .8, 1d })
        {
            var items = Items(plant, g, ViewKind.Axonometric, 31);
            // The stalks are emitted first, as open two-point strokes without occluders.
            var stalks = items.TakeWhile(i => i.Occluders.Count == 0).SelectMany(i => i.Strokes).ToArray();
            Assert.NotEmpty(stalks);
            foreach (var polygon in items.SelectMany(i => i.Occluders))
            {
                var p = polygon.Points[0];
                Assert.Contains(stalks, s =>
                {
                    var a = s.Points[0]; var d = s.Points[1] - a;
                    double t = Math.Clamp((p - a).Dot(d) / d.LengthSquared, 0, 1);
                    return p.DistanceTo(a + d * t) < 1e-8;
                });
            }
        }
    }

    /// <summary>Experimental flowering herb details and staged fern exports are deterministic across fresh scenes.</summary>
    [Fact]
    public void DeterministicExperimentalExports()
    {
        foreach (var settings in new[] { Settings(ElementType.FloweringHerb, Variant.Daisy), Settings(ElementType.Fern, Variant.Arching) })
        {
            var options = Fast with { Growth = .7, TextureDensity = 1 };
            Plate Draw() => SceneRenderer.Render(FloraFactory.Create(settings), Camera.For(ViewKind.Plan, 23), options);
            var a = Draw(); var b = Draw();
            Assert.NotEmpty(a.Strokes);
            Assert.Equal(SvgExporter.Export(a), SvgExporter.Export(b));
            Assert.Equal(DxfExporter.Export(a), DxfExporter.Export(b));
        }
    }

    /// <summary>The setting defaults off, leaves unsupported cactus geometry unchanged and round-trips both snapshot stores.</summary>
    [Fact]
    public void PersistenceAndLegacy()
    {
        Assert.False(new GenerationSettings().DevelopingOrgans);
        var a = Plant(Settings(ElementType.Cactus, Variant.Columnar, false));
        var b = Plant(Settings(ElementType.Cactus, Variant.Columnar));
        Assert.Equal(Items(a, 1).SelectMany(i => i.Strokes).SelectMany(s => s.Points).ToArray(),
            Items(b, 1).SelectMany(i => i.Strokes).SelectMany(s => s.Points).ToArray());
        var c = new PlateConfiguration(Settings(ElementType.Agave, Variant.OpenRosette), ViewKind.Plan, 0, Fast);
        byte[] bytes = PresetLibraryStore.Serialize([PresetLibraryStore.Create("R31", c)]);
        Assert.True(Assert.Single(PresetLibraryStore.Deserialize(bytes)).Configuration.Settings.DevelopingOrgans);
        var json = JsonNode.Parse(bytes)!;
        json["Entries"]![0]!["Configuration"]!["Settings"]!.AsObject().Remove("DevelopingOrgans");
        Assert.False(Assert.Single(PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(json.ToJsonString()))).Configuration.Settings.DevelopingOrgans);
        string path = Path.Combine(Path.GetTempPath(), "flora-organs-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            PlateHistoryStore.Write(path, [c]);
            Assert.True(Assert.Single(PlateHistoryStore.Read(path)).Settings.DevelopingOrgans);
            var history = JsonNode.Parse(File.ReadAllText(path))!;
            history["Entries"]![0]!["Settings"]!.AsObject().Remove("DevelopingOrgans");
            File.WriteAllText(path, history.ToJsonString());
            Assert.False(Assert.Single(PlateHistoryStore.Read(path)).Settings.DevelopingOrgans);
        }
        finally { File.Delete(path); }
    }
}
