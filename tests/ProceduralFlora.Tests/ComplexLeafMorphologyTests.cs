using System.Xml.Linq;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Tests;

/// <summary>R34A non-monotone blades, circular sections and actual hierarchical attachments.</summary>
public sealed class ComplexLeafMorphologyTests
{
    private static readonly Vec3 Side = new(1,0,0);
    private static ComplexLeafGeometry Complex(ComplexLeafShape kind, double maturity = 1) =>
        ComplexLeafMorphology.Build(new ComplexLeafSpec { Shape=kind },Vec3.Zero,Vec3.UnitY,Side,maturity);
    private static LeafAssembly Compound(CompoundLeafKind kind,int pairs=3,double maturity=1) =>
        CompoundLeafMorphology.Build(kind,Vec3.Zero,Vec3.UnitY,Side,pairs:pairs,maturity:maturity);
    private static LeafAssembly Arrange(LeafArrangement kind) => CompoundLeafMorphology.Arrange(kind,Vec3.Zero,Vec3.UnitY,Side);

    /// <summary>All five nonmonotone planar prototypes have one finite boundary with nonzero area.</summary>
    [Fact]
    public void PlanarShapes()
    {
        var camera=Camera.For(ViewKind.Elevation);
        foreach(var kind in Enum.GetValues<ComplexLeafShape>().Where(k=>k!=ComplexLeafShape.Terete))
        {
            var g=Complex(kind);
            Assert.Empty(g.Sections);
            Assert.NotEqual(g.Blade.Ring[0],g.Blade.Ring[^1]);
            Assert.True(Math.Abs(new Polygon(g.Blade.Ring.Select(camera.Project)).SignedArea())>.1);
            Assert.Single(ComplexLeafMorphology.Project(g,camera).Strokes,s=>s.IsClosed);
        }
    }

    /// <summary>Basal lobes extend behind the attachment; sagittate reaches farther back than hastate.</summary>
    [Fact]
    public void BasalLobes()
    {
        double Min(ComplexLeafShape k){var g=Complex(k).Blade;return g.Ring.Min(p=>p.Y)-g.BladeBase.Y;}
        Assert.True(Min(ComplexLeafShape.Cordate)<0);
        Assert.True(Min(ComplexLeafShape.Reniform)<0);
        Assert.True(Min(ComplexLeafShape.Sagittate)<Min(ComplexLeafShape.Hastate));
    }

    /// <summary>Peltate attachment is in the blade interior and its petiole follows the surface normal.</summary>
    [Fact]
    public void PeltateAttachment()
    {
        var g=Complex(ComplexLeafShape.Peltate).Blade;
        Assert.Equal(Vec3.Zero,g.Petiole[0]);
        Assert.Equal(g.BladeBase,g.Petiole[^1]);
        Assert.Equal(0d,g.BladeBase.Y);
        Assert.True(g.BladeBase.Z>0);
        Assert.True(g.Ring.Min(p=>p.Y)<g.BladeBase.Y);
        Assert.True(g.Ring.Max(p=>p.Y)>g.BladeBase.Y);
    }

    /// <summary>Terete is genuinely circular in cross section, with a nondegenerate end-on projection.</summary>
    [Fact]
    public void TereteSections()
    {
        var g=Complex(ComplexLeafShape.Terete);
        Assert.Empty(g.Blade.Ring);
        Assert.Equal(25,g.Sections.Length);
        Assert.Equal(48,g.Sections[0].Length);
        Assert.Single(g.Sections[^1]);
        Assert.All(g.Sections[0],p=>Assert.InRange(Math.Abs(p.DistanceTo(g.Blade.BladeBase)-.45),0,1e-10));
        Assert.Single(ComplexLeafMorphology.Project(g,Camera.For(ViewKind.Plan)).Strokes,s=>s.IsClosed);
    }

    /// <summary>Complex blades preserve attachment and use differential growth; zero maturity is empty.</summary>
    [Fact]
    public void ComplexGrowth()
    {
        foreach(var kind in Enum.GetValues<ComplexLeafShape>())
        {
            var a=Complex(kind);var b=Complex(kind,.5);var z=Complex(kind,0);
            Assert.Equal(a.Blade.Attachment,b.Blade.Attachment);
            Assert.InRange(Math.Abs(b.Blade.Midrib[^1].DistanceTo(b.Blade.BladeBase)/a.Blade.Midrib[^1].DistanceTo(a.Blade.BladeBase)-.5),0,1e-10);
            Assert.Empty(z.Blade.Ring);Assert.Empty(z.Sections);
        }
    }

    /// <summary>Leaflet counts distinguish terminal and paired structures.</summary>
    [Fact]
    public void CompoundCounts()
    {
        Assert.Equal(3,Compound(CompoundLeafKind.Trifoliate).Leaves.Length);
        Assert.Equal(6,Compound(CompoundLeafKind.EvenPinnate).Leaves.Length);
        Assert.Equal(7,Compound(CompoundLeafKind.OddPinnate).Leaves.Length);
        Assert.Equal(30,Compound(CompoundLeafKind.Bipinnate).Leaves.Length);
        Assert.Equal(5,Compound(CompoundLeafKind.Digitate).Leaves.Length);
        Assert.Equal(5,Compound(CompoundLeafKind.Palmate).Leaves.Length);
    }

    /// <summary>Every leaflet references a real sampled point of its supporting axis.</summary>
    [Fact]
    public void ActualAttachments()
    {
        foreach(var kind in Enum.GetValues<CompoundLeafKind>())
            foreach(var m in new[]{.25,.5,1d})
            {
                var a=Compound(kind,maturity:m);
                Assert.All(a.Leaves,l=>Assert.Contains(l.Geometry.Attachment,a.Axes[l.Axis].Points));
                for(int i=1;i<a.Axes.Length;i++)
                {
                    Assert.InRange(a.Axes[i].Parent,0,i-1);
                    Assert.Contains(a.Axes[i].Points[0],a.Axes[a.Axes[i].Parent].Points);
                }
            }
    }

    /// <summary>Bipinnate subleaflets attach to secondary axes, not directly to the primary rachis.</summary>
    [Fact]
    public void BipinnateHierarchy()
    {
        var a=Compound(CompoundLeafKind.Bipinnate);
        Assert.Equal(7,a.Axes.Length);
        Assert.Equal(-1,a.Axes[0].Parent);
        Assert.All(a.Leaves,l=>Assert.InRange(l.Axis,1,6));
        Assert.All(a.Axes.Skip(1),axis=>Assert.Equal(0,axis.Parent));
    }

    /// <summary>Digitated and palmate prototypes share topology but have different leaflet width.</summary>
    [Fact]
    public void SharedHub()
    {
        var d=Compound(CompoundLeafKind.Digitate);var p=Compound(CompoundLeafKind.Palmate);
        Assert.All(d.Leaves,l=>Assert.Equal(d.Axes[0].Points[^1],l.Geometry.Attachment));
        Assert.All(p.Leaves,l=>Assert.Equal(p.Axes[0].Points[^1],l.Geometry.Attachment));
        Assert.False(d.Leaves[2].Geometry.Ring.SequenceEqual(p.Leaves[2].Geometry.Ring));
    }

    /// <summary>Paired leaves and whorls have their required multiplicity at each stem node.</summary>
    [Fact]
    public void ArrangementMultiplicity()
    {
        foreach(var (kind,count) in new[]{(LeafArrangement.Opposite,2),(LeafArrangement.Alternate,1),(LeafArrangement.AlternateSpiral,1),(LeafArrangement.Whorled,3),(LeafArrangement.Rosette,8)})
        {
            var a=Arrange(kind);
            var groups=a.Leaves.GroupBy(l=>l.Geometry.Attachment).ToArray();
            Assert.Equal(kind==LeafArrangement.Rosette?1:4,groups.Length);
            Assert.All(groups,g=>Assert.Equal(count,g.Count()));
            Assert.All(a.Leaves,l=>Assert.Contains(l.Geometry.Attachment,a.Axes[0].Points));
        }
    }

    /// <summary>Repeated assembly generation is coordinate-identical and zero maturity emits no organs.</summary>
    [Fact]
    public void AssemblyDeterminismAndAbsence()
    {
        var a=Compound(CompoundLeafKind.OddPinnate);var b=Compound(CompoundLeafKind.OddPinnate);
        for(int i=0;i<a.Leaves.Length;i++) Assert.Equal(a.Leaves[i].Geometry.Ring,b.Leaves[i].Geometry.Ring);
        Assert.Empty(Compound(CompoundLeafKind.Bipinnate,maturity:0).Leaves);
        Assert.Empty(Compound(CompoundLeafKind.Bipinnate,maturity:0).Axes);
    }

    /// <summary>Assembly export preserves vector outlines and reference frame under LOD.</summary>
    [Fact]
    public void AssemblyProjectionAndExport()
    {
        var a=Compound(CompoundLeafKind.OddPinnate);
        var camera=Camera.For(ViewKind.Elevation);
        var full=CompoundLeafMorphology.Project(a,camera);
        var simplified=CompoundLeafMorphology.Project(a,camera,DetailLevel.Symbolic);
        Assert.Equal(full.Bounds,simplified.Bounds);
        Assert.Contains(full.Strokes,s=>s.IsClosed);
        Assert.DoesNotContain(simplified.Strokes,s=>s.Kind==StrokeKind.Detail);
        Assert.NotNull(XDocument.Parse(SvgExporter.Export(full,new SvgOptions { FixedScaleDenominator=2 })).Root);
        Assert.Contains("FLORA_OUTLINE",DxfExporter.Export(full));
    }

    /// <summary>Invalid frames, enum values, counts and dimensions fail explicitly.</summary>
    [Fact]
    public void InvalidInput()
    {
        Assert.Throws<ArgumentOutOfRangeException>(()=>Complex((ComplexLeafShape)999));
        Assert.Throws<ArgumentOutOfRangeException>(()=>Complex(ComplexLeafShape.Cordate,double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(()=>Compound(CompoundLeafKind.Bipinnate,9));
        Assert.Throws<ArgumentException>(()=>CompoundLeafMorphology.Build(CompoundLeafKind.Palmate,Vec3.Zero,Vec3.UnitY,Vec3.UnitY));
    }
}
