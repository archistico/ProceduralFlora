using System.Security.Cryptography;
using System.Text;
using ProceduralFlora.Export;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks seeded generation and rendering across element types and views.</summary>
public sealed class GenerationTests
{
    private static RenderOptions FastOptions => new()
    {
        Shading = false, Shadows = false, TextureDensity = 0, Dimensions = false, ShowGround = false
    };

    /// <summary>Supplies every element type to the generation theory.</summary>
    public static IEnumerable<object[]> AllTypes => Enum.GetValues<ElementType>().Select(t => new object[] { t });

    /// <summary>Checks that seeds reproduce their sequence and forking leaves the parent sequence intact.</summary>
    [Fact]
    public void Seed_RepeatsSequence_AndForkDoesNotConsumeParent()
    {
        var a = Rng.FromString("Quercolia ventosa");
        var b = Rng.FromString("Quercolia ventosa");
        var fork = a.Fork("leaves");
        for (int i = 0; i < 32; i++)
        {
            _ = fork.NextUInt();
            Assert.Equal(a.NextUInt(), b.NextUInt());
        }
        var c = a.Fork("leaves");
        var d = b.Fork("leaves");
        for (int i = 0; i < 32; i++) Assert.Equal(c.NextUInt(), d.NextUInt());
    }

    /// <summary>Checks that each element type renders finite coordinates in elevation.</summary>
    [Theory]
    [MemberData(nameof(AllTypes))]
    public void EachElementType_GeneratesFiniteElevation(ElementType type)
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = type, Seed = "Quercolia ventosa", Companions = 3 });
        Assert.NotEmpty(scene.Elements);
        foreach (var e in scene.Elements)
        {
            Assert.True(double.IsFinite(e.Height) && e.Height > 0);
            Assert.True(double.IsFinite(e.FootprintRadius) && e.FootprintRadius >= 0);
        }
        CheckPlate(SceneRenderer.Render(scene, Camera.For(ViewKind.Elevation), FastOptions));
    }

    /// <summary>Compares vector exports from repeated renders with identical inputs.</summary>
    [Theory]
    [InlineData(ViewKind.Elevation)]
    [InlineData(ViewKind.Plan)]
    [InlineData(ViewKind.Axonometric)]
    [InlineData(ViewKind.Sheet)]
    public void SameSeed_SameOptions_ProducesIdenticalVectorExports(ViewKind view)
    {
        Plate Generate() => SceneRenderer.Render(FloraFactory.Create(new GenerationSettings
        {
            Type = ElementType.BroadleafTree, Variant = Variant.Round, Seed = "Quercolia ventosa"
        }), Camera.For(view, 25), FastOptions);
        var a = Generate();
        var b = Generate();
        CheckPlate(a);
        CheckPlate(b);
        Assert.Equal(Fingerprint(SvgExporter.Export(a, new SvgOptions { OptimizeForPlotter = false })),
            Fingerprint(SvgExporter.Export(b, new SvgOptions { OptimizeForPlotter = false })));
        Assert.Equal(Fingerprint(DxfExporter.Export(a)), Fingerprint(DxfExporter.Export(b)));
    }

    /// <summary>Checks that representative form and view combinations produce finite plates.</summary>
    [Theory]
    [InlineData(ElementType.BroadleafTree, Variant.Round, ViewKind.Elevation)]
    [InlineData(ElementType.ConiferTree, Variant.Tiered, ViewKind.Plan)]
    [InlineData(ElementType.PalmTree, Variant.Fan, ViewKind.Axonometric)]
    public void RepresentativeFullRendering_ProducesFinitePlate(ElementType type, Variant variant, ViewKind view)
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = type, Variant = variant, Seed = "Quercolia ventosa" });
        CheckPlate(SceneRenderer.Render(scene, Camera.For(view), new RenderOptions { ShadowFills = true }));
    }

    private static string Fingerprint(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static void CheckPlate(Plate plate)
    {
        Assert.NotEmpty(plate.Strokes);
        Assert.False(plate.Bounds.IsEmpty);
        Assert.True(double.IsFinite(plate.Bounds.MinX) && double.IsFinite(plate.Bounds.MinY));
        Assert.True(double.IsFinite(plate.Bounds.MaxX) && double.IsFinite(plate.Bounds.MaxY));
        foreach (var s in plate.Strokes)
        {
            Assert.True(s.Points.Count >= 2);
            Assert.All(s.Points, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y)));
        }
        foreach (var fill in plate.Fills)
        {
            Assert.True(fill.Shape.Count >= 3);
            Assert.All(fill.Shape.Points, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y)));
        }
    }
}
