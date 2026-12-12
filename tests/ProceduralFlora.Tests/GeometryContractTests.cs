using ProceduralFlora.Elements;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Regression checks for numerical and documentation contracts of the geometry API.</summary>
public sealed class GeometryContractTests
{
    private static Polygon Square() => new([new Vec2(0,0),new Vec2(4,0),new Vec2(4,4),new Vec2(0,4)]);

    /// <summary>Extreme, nonfinite and unrepresentable grid indices must not produce hatch fragments.</summary>
    [Fact]
    public void HatchGridRejectsInvalidAndOverflowingRanges()
    {
        var square=Square();
        Assert.NotEmpty(Hatching.Lines(square,0,1));
        Assert.Empty(Hatching.Lines(square,0,double.NaN));
        Assert.Empty(Hatching.Lines(square,double.PositiveInfinity,1));
        Assert.Empty(Hatching.Lines(square,0,1,double.NaN));
        Assert.Empty(Hatching.Lines(square,0,1e-300));
        Assert.Empty(Hatching.Lines(square,0,1,-int.MaxValue));
        Assert.Empty(Hatching.Lines(square,0,1e-4));
        Assert.Empty(Hatching.Lines(square,0,1,-3e9));
        Assert.NotEmpty(Hatching.Lines(square,0,1,-10));
    }

    /// <summary>An explicitly empty layer sequence disables tonal hatching instead of indexing its first layer.</summary>
    [Fact]
    public void EmptyToneLayersProduceNoHatch()
    {
        var square=Square();
        Assert.Empty(Hatching.Tone(square,_=>throw new InvalidOperationException("No sampling required"),1,0,[]));
        var field=new Hatching.ToneField(square,_=>1,1);
        Assert.Empty(Hatching.Tone(field,1,0,[]));
        Assert.Empty(Hatching.Tone(square,_=>1,double.NaN,0));
        Assert.NotEmpty(Hatching.Tone(field,1,0));
    }

    /// <summary>Invalid ground decoration scale and shadow spacing cannot enter a non-progressing loop.</summary>
    [Fact]
    public void GroundAndShadowRejectInvalidGridSteps()
    {
        var rng=Rng.FromString("ground-contract");
        var bounds=Square().Bounds;
        Assert.Throws<ArgumentOutOfRangeException>(()=>Ground.Elevation(bounds,rng,0));
        Assert.Throws<ArgumentOutOfRangeException>(()=>Ground.Elevation(bounds,rng,double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(()=>Ground.Elevation(bounds,rng,1e-300));
        Assert.Throws<ArgumentOutOfRangeException>(()=>Ground.Elevation(BBox.Empty,rng,1));
        Assert.NotEmpty(Ground.Elevation(bounds,rng,1));
        var camera=Camera.For(ViewKind.Axonometric);
        Assert.Empty(ShadowHatcher.Hatch([Square()],camera,-1));
        Assert.Empty(ShadowHatcher.Hatch([Square()],camera,double.NaN));
    }
}
