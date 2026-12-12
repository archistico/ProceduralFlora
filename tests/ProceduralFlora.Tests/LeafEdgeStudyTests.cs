using System.Xml.Linq;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Tests;

/// <summary>R34B special edge and stem geometry, separate from original plant generation.</summary>
public sealed class LeafEdgeStudyTests
{
    private static LeafEdgeGeometry Build(LeafEdgeKind kind,double maturity=1) =>
        LeafEdgeStudy.Build(new LeafEdgeSpec {Kind=kind},Vec3.Zero,Vec3.UnitY,new Vec3(1,0,0),maturity);

    private static StemLeafGeometry Stem(StemLeafKind kind) => StemLeafStudy.Build(kind,Vec3.Zero,Vec3.UnitY,new Vec3(1,0,0));

    /// <summary>All special specimens have finite nondegenerate boundary samples.</summary>
    [Fact]
    public void SpecialBladesHaveArea()
    {
        foreach(var kind in Enum.GetValues<LeafEdgeKind>())
        {
            var g=Build(kind).Blade;
            Assert.All(g.Ring,p=>Assert.True(double.IsFinite(p.X)&&double.IsFinite(p.Y)&&double.IsFinite(p.Z)));
            Assert.NotEqual(g.Ring[0],g.Ring[^1]);
            Assert.True(Math.Abs(new Polygon(g.Ring.Select(Camera.For(ViewKind.Elevation).Project)).SignedArea())>.05);
        }
    }

    /// <summary>The deep distal notch terminates the midrib below the actual lobe maxima.</summary>
    [Fact]
    public void NotchesStopMidribAtSinus()
    {
        var shallow=Build(LeafEdgeKind.Emarginate).Blade;
        var deep=Build(LeafEdgeKind.Obcordate).Blade;
        foreach(var g in new[]{shallow,deep})
        {
            Assert.Contains(g.Ring,p=>(p-g.Midrib[^1]).Length<1e-10);
            Assert.True(g.Ring.Max(p=>p.Y)>g.Midrib[^1].Y);
        }
        Assert.True(deep.Midrib[^1].Y<shallow.Midrib[^1].Y);
    }

    /// <summary>The two pointed tips have the same maximum length but different shoulder geometry.</summary>
    [Fact]
    public void CuspidateAndMucronateDiffer()
    {
        var c=Build(LeafEdgeKind.Cuspidate).Blade;
        var m=Build(LeafEdgeKind.Mucronate).Blade;
        Assert.Equal(c.Midrib[^1],m.Midrib[^1]);
        Assert.False(c.Ring.SequenceEqual(m.Ring));
    }

    /// <summary>Pinnatifid incision valleys retain a positive connected median strip.</summary>
    [Fact]
    public void PinnatifidRetainsStrip()
    {
        var g=Build(LeafEdgeKind.Pinnatifid).Blade;
        Assert.All(g.Ring.Skip(1).Take(191),p=>Assert.True(p.X>0));
        Assert.True(g.Ring.Max(p=>p.X)>.3);
        Assert.True(g.Ring.Where(p=>p.Y>.7&&p.Y<.9&&p.X>0).Min(p=>p.X)<.14);
    }

    /// <summary>Irregular margins are deterministic but not mirror copies.</summary>
    [Fact]
    public void LacerationsAreAsymmetric()
    {
        var g=Build(LeafEdgeKind.Lacerate).Blade;
        Assert.Equal(g.Ring,Build(LeafEdgeKind.Lacerate).Blade.Ring);
        Assert.Contains(g.Ring.Take(193),p=>!g.Ring.Any(q=>Math.Abs(q.Y-p.Y)<1e-10&&Math.Abs(q.X+p.X)<1e-10));
    }

    /// <summary>The palmate incision has one connected ring and fan veins meeting the blade base.</summary>
    [Fact]
    public void PalmatifidIsOneLamina()
    {
        var g=Build(LeafEdgeKind.Palmatifid).Blade;
        Assert.Equal(g.BladeBase,g.Ring[0]);
        Assert.All(g.Veins,v=>Assert.Equal(g.BladeBase,v[0]));
        Assert.Single(LeafMorphology.Project(g,Camera.For(ViewKind.Elevation)).Strokes,s=>s.IsClosed);
    }

    /// <summary>Oblique bases differ longitudinally while preserving the median axis.</summary>
    [Fact]
    public void ObliqueBaseShiftsLongitudinally()
    {
        var g=Build(LeafEdgeKind.Oblique).Blade;
        var p=g.Ring[48]; var q=g.Ring[^48];
        Assert.True(p.X>0&&q.X<0);
        Assert.True(p.Y>q.Y);
        Assert.Equal(g.BladeBase,g.Midrib[0]);
    }

    /// <summary>Rolled material has nonzero underside displacement on both sides, not duplicate planar edges.</summary>
    [Fact]
    public void RevoluteHasActualRoll()
    {
        var g=Build(LeafEdgeKind.Revolute);
        Assert.Equal(9,g.Sections.Length);
        Assert.Equal(2,g.FoldRails.Length);
        var section=g.Sections[4];
        Assert.True(section[0].Z<-.03&&section[^1].Z<-.03);
        Assert.Equal(0d,section[24].Z);
        Assert.All(g.FoldRails.SelectMany(x=>x),p=>Assert.Equal(0d,p.Z));
    }

    /// <summary>All edge experiments preserve the attachment and scale longitudinal maturity.</summary>
    [Fact]
    public void DevelopmentPreservesAttachment()
    {
        foreach(var kind in Enum.GetValues<LeafEdgeKind>())
        {
            Assert.Empty(Build(kind,0).Blade.Ring);
            var adult=Build(kind).Blade;var young=Build(kind,.5).Blade;
            Assert.Equal(adult.Attachment,young.Attachment);
            Assert.InRange(Math.Abs(young.Midrib[^1].Y/adult.Midrib[^1].Y-.5),0,1e-10);
        }
    }

    /// <summary>Open collars have a gap and their lamina begins at an actual collar vertex.</summary>
    [Fact]
    public void OpenCollarsAttachAtSharedVertex()
    {
        foreach(var kind in new[]{StemLeafKind.Clasping,StemLeafKind.Sheath})
        {
            var g=Stem(kind);
            Assert.NotEqual(g.OuterEdge[0],g.OuterEdge[^1]);
            Assert.Equal(64,g.Panels.Length);
            Assert.NotNull(g.Blade);
            Assert.Equal(g.OuterEdge[32],g.Blade!.Attachment);
            Assert.All(g.Panels,p=>Assert.Equal(4,p.Length));
        }
        Assert.True(Stem(StemLeafKind.Sheath).InnerEdge.Min(p=>p.Y)<Stem(StemLeafKind.Clasping).InnerEdge.Min(p=>p.Y));
    }

    /// <summary>The perfoliate material has an actual hole around the stem, closed by the last panel.</summary>
    [Fact]
    public void PerfoliateHoleIsNotFilled()
    {
        var g=Stem(StemLeafKind.Perfoliate);
        Assert.Null(g.Blade);
        Assert.Equal(64,g.Panels.Length);
        Assert.Equal(g.InnerEdge[0],g.Panels[^1][1]);
        Assert.All(g.InnerEdge,p=>Assert.InRange(p.Length,.101999999,.102000001));
        Assert.All(g.OuterEdge,p=>Assert.True(p.Length>.29));
        var camera=Camera.For(ViewKind.Plan);
        Assert.All(g.Panels,p=>Assert.False(new Polygon(p.Select(camera.Project)).Contains(Vec2.Zero)));
    }

    /// <summary>All added specimens are vector-exportable in the advertised views.</summary>
    [Fact]
    public void AddedSpecimensExport()
    {
        foreach(var kind in Enum.GetValues<LeafEdgeKind>())
        {
            var plate=LeafEdgeStudy.Project(Build(kind),Camera.For(ViewKind.Elevation));
            Assert.NotEmpty(plate.Strokes);
            Assert.NotNull(XDocument.Parse(SvgExporter.Export(plate,new SvgOptions {FixedScaleDenominator=2})).Root);
            Assert.Contains("FLORA_OUTLINE",DxfExporter.Export(plate));
        }
        foreach(var kind in Enum.GetValues<StemLeafKind>())
        {
            var plate=StemLeafStudy.Project(Stem(kind),Camera.For(ViewKind.Axonometric,25));
            Assert.NotEmpty(plate.Strokes);
            Assert.NotNull(XDocument.Parse(SvgExporter.Export(plate,new SvgOptions {FixedScaleDenominator=2})).Root);
        }
    }

    /// <summary>Invalid frames, enum values, dimensions and maturity fail explicitly.</summary>
    [Fact]
    public void RejectsInvalidInput()
    {
        Assert.Throws<ArgumentOutOfRangeException>(()=>Build((LeafEdgeKind)999));
        Assert.Throws<ArgumentOutOfRangeException>(()=>Build(LeafEdgeKind.Revolute,1.1));
        Assert.Throws<ArgumentException>(()=>StemLeafStudy.Build(StemLeafKind.Clasping,Vec3.Zero,Vec3.UnitY,Vec3.UnitY));
        Assert.Throws<ArgumentOutOfRangeException>(()=>StemLeafStudy.Build(StemLeafKind.Sheath,Vec3.Zero,Vec3.UnitY,new Vec3(1,0,0),0));
    }
}
