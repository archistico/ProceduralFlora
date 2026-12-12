using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Shared multi-ring material rendering regressions.</summary>
public sealed class MaterialRegionRenderingTests
{
    private static Polygon Box(double lo,double hi)=>new([new Vec2(lo,lo),new Vec2(hi,lo),new Vec2(hi,hi),new Vec2(lo,hi)]);
    private static MaterialRegion Holed()=>new([Box(0,10),Box(3,7)]);

    /// <summary>A line behind a foreground region survives both outside the region and in its real hole.</summary>
    [Fact]
    public void HolePreservesBackgroundAndPartitionsHatches()
    {
        var region=Holed(); Vec2[] line=[new(-2,5),new(12,5)];
        var outside=region.ClipLine(line,false);var inside=region.ClipLine(line,true);
        Assert.Equal(3,outside.Count);Assert.Equal(2,inside.Count);
        Assert.True(outside[1][0].DistanceTo(new(3,5))<1e-9);Assert.True(outside[1][^1].DistanceTo(new(7,5))<1e-9);
        Assert.Equal(6,inside.Sum(PolyOps.Length),9);
        Assert.Equal(8,outside.Sum(PolyOps.Length),9);
        Assert.False(region.Contains(new(5,5)));Assert.True(region.Contains(new(3,5)));
        // A coincident hole rim belongs to the foreground, not to the hidden line.
        Assert.Empty(region.ClipLine([new(3,3),new(3,7)],false));
    }

    /// <summary>Even-odd nesting and paper fill masks represent an island without erasing its surrounding void.</summary>
    [Fact]
    public void NestedIslandHasSeparatePaperMask()
    {
        var outer=Box(0,10);var hole=Box(2,8);var island=Box(4,6);
        var region=new MaterialRegion([hole,island,outer]);
        var fills=region.SurfaceFills().ToArray();
        Assert.Equal(2,fills.Length);
        Assert.Same(hole,Assert.Single(fills.Single(f=>ReferenceEquals(f.Shape,outer)).Holes));
        Assert.Empty(fills.Single(f=>ReferenceEquals(f.Shape,island)).Holes);
        Assert.True(region.Contains(new(5,5)));Assert.False(region.Contains(new(3,3)));
        var kept=region.ClipLine([new(-1,5),new(11,5)],false);
        Assert.Equal(4,kept.Count);
    }

    /// <summary>Both compositor entry points preserve the void; local depth falls back to scalar for multi-ring regions.</summary>
    [Fact]
    public void CompositorsKeepHoleAndFillMask()
    {
        var behind=new DepthItem(0);behind.Add([new(-2,5),new(12,5)],StrokeKind.Detail);
        behind.Fills.Add(Box(-2,12));
        var front=new DepthItem(1);front.MaterialOccluders.Add(Holed());
        var d=new Drawing();d.Compose([behind,front],true);
        Assert.Equal(3,d.Strokes.Count);Assert.Equal(2,d.Fills.Count);
        Assert.Equal(FillKind.Surface,d.Fills[1].Kind);Assert.Single(d.Fills[1].Holes);
        var plate=new Plate(d.Strokes,"","",ViewKind.Elevation){Fills=d.Fills};
        Assert.Contains("fill-rule=\"evenodd\"",SvgExporter.Export(plate,new SvgOptions { IncludeFills=true }));
        var local=new Drawing();local.ComposeLocalDepth([behind,front]);
        Assert.Equal(d.Strokes.SelectMany(s=>s.Points).ToArray(),local.Strokes.SelectMany(s=>s.Points).ToArray());
    }

    /// <summary>Near-boundary ownership is consistent through region clipping and composition.</summary>
    [Fact]
    public void BoundaryToleranceSurvivesBroadPhase()
    {
        var region=Holed();
        var near=new Vec2(-5e-9,5);
        Assert.True(region.Contains(near));
        Assert.False(region.Contains(new(-2e-8,5)));
        Vec2[] line=[new(-5e-9,2),new(-5e-9,8)];
        Assert.Empty(region.ClipLine(line,false));
        var behind=new DepthItem(0);behind.Add(line.ToList(),StrokeKind.Detail);
        var front=new DepthItem(1);front.MaterialOccluders.Add(region);
        var drawing=new Drawing();drawing.Compose([behind,front]);
        Assert.Empty(drawing.Strokes);
    }

    /// <summary>An empty material region leaves all background strokes untouched.</summary>
    [Fact]
    public void EmptyMaterialDoesNotClipBackground()
    {
        var region=new MaterialRegion(Array.Empty<Polygon>());
        Vec2[] line=[new(-1,0),new(1,0)];
        Assert.False(region.Contains(new(0,0)));
        Assert.Empty(region.ClipLine(line,true));
        Assert.Equal(line,Assert.Single(region.ClipLine(line,false)).ToArray());
    }

}
