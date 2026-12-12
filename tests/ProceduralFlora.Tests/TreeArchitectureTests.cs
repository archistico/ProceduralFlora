using System.Text;
using System.Text.Json.Nodes;
using ProceduralFlora.Elements;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;
using ProceduralFlora.Export;

namespace ProceduralFlora.Tests;

/// <summary>Checks the experimental architecture graph, tropism, rendering and snapshot compatibility.</summary>
public sealed class TreeArchitectureTests
{
    private static ColonizationSpec Spec(BranchArchitecture architecture) => new()
    { Architecture = architecture, Height = 100, CrownBase = .3, CrownWidth = .8, Attractors = 900 };
    private static ArchitectureNode[] Build(BranchArchitecture architecture, string seed = "architecture") =>
        TreeArchitecture.Build(Spec(architecture), Rng.FromString(seed));
    private static GenerationSettings Settings(BranchArchitecture architecture) => new()
    { Type = ElementType.BroadleafTree, Variant = Variant.Spreading, Seed = "Quercolia ventosa", Architecture = architecture };
    private static RenderOptions Fast => new() { Shading = false, Shadows = false, Dimensions = false, TextureDensity = 0 };

    /// <summary>The cross-product correction rotates by the prescribed angle for perpendicular unit vectors.</summary>
    [Fact]
    public void TropismAngle()
    {
        var h = TreeArchitecture.TurnToward(new Vec3(1,0,0), Vec3.UnitY, .2);
        Assert.InRange(h.X, Math.Cos(.2)-1e-10, Math.Cos(.2)+1e-10);
        Assert.InRange(h.Y, Math.Sin(.2)-1e-10, Math.Sin(.2)+1e-10);
        Assert.InRange(h.Length, .999999999, 1.000000001);
    }

    /// <summary>Zero, aligned and antiparallel preferred directions have no cross-product correction.</summary>
    [Fact]
    public void TropismDegenerateCases()
    {
        foreach (var t in new[] { Vec3.Zero, Vec3.UnitY, -Vec3.UnitY })
            Assert.Equal(Vec3.UnitY, TreeArchitecture.TurnToward(Vec3.UnitY,t,.3));
    }

    /// <summary>The correction is bounded and cannot overshoot the preferred heading.</summary>
    [Fact]
    public void TropismBounded()
    {
        var h = new Vec3(1,0,0);
        var t = new Vec3(Math.Cos(.1), Math.Sin(.1), 0);
        Assert.True(TreeArchitecture.TurnToward(h,t,100).DistanceTo(t) < 1e-9);
        Assert.InRange(TreeArchitecture.TurnToward(h,Vec3.UnitY,100).Y, Math.Sin(.35)-1e-9, Math.Sin(.35)+1e-9);
    }

    /// <summary>Both graphs have parent-first topology, one grounded root, and finite positive edges.</summary>
    [Fact]
    public void GraphInvariants()
    {
        foreach (var mode in new[]{BranchArchitecture.Monopodial,BranchArchitecture.Sympodial})
        {
            var nodes = Build(mode);
            Assert.Equal(Vec3.Zero,nodes[0].Position);
            Assert.Equal(-1,nodes[0].Parent);
            for (int i=1;i<nodes.Length;i++)
            {
                var n=nodes[i]; Assert.InRange(n.Parent,0,i-1);
                Assert.True(n.Position.Y > nodes[n.Parent].Position.Y);
                Assert.True(double.IsFinite(n.Position.LengthSquared));
                Assert.True(n.Position.DistanceTo(nodes[n.Parent].Position)>0);
                Assert.True(n.Iteration>=nodes[n.Parent].Iteration);
            }
            Assert.InRange(nodes.Max(n=>n.Position.Y),99.999999,100.000001);
        }
    }

    /// <summary>Each monopodial fork has one explicit continuation; sympodial forks have none.</summary>
    [Fact]
    public void ApexIdentity()
    {
        foreach (var mode in new[]{BranchArchitecture.Monopodial,BranchArchitecture.Sympodial})
        {
            var forks = Build(mode).Where(n=>n.Parent>=0).GroupBy(n=>n.Parent).Where(g=>g.Count()==2).ToArray();
            Assert.NotEmpty(forks);
            Assert.All(forks,g=>Assert.Equal(mode==BranchArchitecture.Monopodial?1:0,g.Count(n=>n.Continuation)));
        }
    }

    /// <summary>The seven rounds produce 127 internodes of three edges each and a fixed eight-edge bole.</summary>
    [Fact]
    public void BoundedDerivation()
    {
        var s=Spec(BranchArchitecture.Monopodial);
        Assert.Equal(390,TreeArchitecture.Build(s,Rng.FromString("a")).Length);
        s.Attractors=100000;
        Assert.Equal(774,TreeArchitecture.Build(s,Rng.FromString("a")).Length);
    }

    /// <summary>Architecture is deterministic and independent seeds alter directions.</summary>
    [Fact]
    public void RepeatableGeometry()
    {
        foreach (var mode in new[]{BranchArchitecture.Monopodial,BranchArchitecture.Sympodial})
        {
            Assert.Equal(Build(mode),Build(mode));
            Assert.False(Build(mode).SequenceEqual(Build(mode,"other")));
        }
        Assert.False(Build(BranchArchitecture.Monopodial).SequenceEqual(Build(BranchArchitecture.Sympodial)));
    }

    /// <summary>Factory routes only broadleaf specifications to the experimental constructor.</summary>
    [Fact]
    public void FactoryGraphCount()
    {
        var s=Settings(BranchArchitecture.Monopodial);
        var p=Assert.IsType<ColonizationPlant>(Assert.Single(FloraFactory.Create(s).Elements));
        Assert.Contains(p.NodeCount,new[]{198,390,774});
        Assert.True(p.Height>0 && p.FootprintRadius>0);
        Assert.Equal(BranchArchitecture.Colonization,new GenerationSettings().Architecture);
    }

    /// <summary>Real diagnostic snapshots include different skeletons and foliage for the two architectures.</summary>
    [Fact]
    public void ActualGeometryAndFoliage()
    {
        JsonNode Inspect(BranchArchitecture mode)=>JsonNode.Parse(GeometryDiagnostics.Inspect(FloraFactory.Create(Settings(mode)),Camera.For(ViewKind.Elevation,31),Fast).Json)!;
        var a=Inspect(BranchArchitecture.Monopodial); var b=Inspect(BranchArchitecture.Sympodial);
        Assert.NotEmpty(a["Axes"]!.AsArray()); Assert.NotEmpty(b["Axes"]!.AsArray());
        Assert.NotEmpty(a["FoliageMasses"]!.AsArray()); Assert.NotEmpty(b["FoliageMasses"]!.AsArray());
        Assert.False(JsonNode.DeepEquals(a["Axes"],b["Axes"]));
        Assert.False(JsonNode.DeepEquals(a["FoliageMasses"],b["FoliageMasses"]));
    }

    /// <summary>Both existing optional wood experiments can be combined with the new skeleton.</summary>
    [Fact]
    public void CombinedWoodExperiments()
    {
        var s=Settings(BranchArchitecture.Sympodial); s.HarmonicBranches=true; s.SmoothJunctions=true;
        string Draw()=>SvgExporter.Export(SceneRenderer.Render(FloraFactory.Create(s),Camera.For(ViewKind.Plan,31),Fast));
        Assert.Equal(Draw(),Draw());
    }

    /// <summary>Other botanical families retain the original renderer and generation.</summary>
    [Fact]
    public void OtherFamilyUnchanged()
    {
        string Draw(BranchArchitecture mode)=>SvgExporter.Export(SceneRenderer.Render(FloraFactory.Create(new GenerationSettings
        { Type=ElementType.Agave, Variant=Variant.OpenRosette, Seed="agave", Architecture=mode }),Camera.For(ViewKind.Elevation),Fast));
        Assert.Equal(Draw(BranchArchitecture.Colonization),Draw(BranchArchitecture.Sympodial));
    }

    /// <summary>Presets and history round-trip the enum and older version-one documents default to colonization.</summary>
    [Fact]
    public void PersistenceAndLegacy()
    {
        var c=new PlateConfiguration(Settings(BranchArchitecture.Monopodial),ViewKind.Elevation,0,new RenderOptions());
        byte[] bytes=PresetLibraryStore.Serialize([PresetLibraryStore.Create("ABOP",c)]);
        Assert.Equal(BranchArchitecture.Monopodial,Assert.Single(PresetLibraryStore.Deserialize(bytes)).Configuration.Settings.Architecture);
        var json=JsonNode.Parse(bytes)!;
        json["Entries"]![0]!["Configuration"]!["Settings"]!.AsObject().Remove("Architecture");
        Assert.Equal(BranchArchitecture.Colonization,Assert.Single(PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(json.ToJsonString()))).Configuration.Settings.Architecture);
        string path=Path.Combine(Path.GetTempPath(),"flora-architecture-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            PlateHistoryStore.Write(path,[c]);
            Assert.Equal(BranchArchitecture.Monopodial,Assert.Single(PlateHistoryStore.Read(path)).Settings.Architecture);
            var history=JsonNode.Parse(File.ReadAllText(path))!;
            history["Entries"]![0]!["Settings"]!.AsObject().Remove("Architecture"); File.WriteAllText(path,history.ToJsonString());
            Assert.Equal(BranchArchitecture.Colonization,Assert.Single(PlateHistoryStore.Read(path)).Settings.Architecture);
        }
        finally { File.Delete(path); }
    }
}
