using System.Text;
using System.Text.Json.Nodes;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks bounded angular deformation, connected axes, persistence and actual render integration.</summary>
public sealed class BranchMorphologyTests
{
    private static Vec3[] Nodes() =>
    [
        new(0,0,0), new(0,2,0), new(0,4,0), new(0,6,0), new(0,8,0), new(0,10,0),
        new(2,7,0), new(4,8,0), new(6,9,0), new(8,10,0), new(10,11,0),
        new(7,10,2), new(8,11,4), new(4,0,3), new(4,2,3)
    ];
    private static BranchAxis[] Axes() =>
    [new([0,1,2,3,4,5],-1), new([3,6,7,8,9,10],0), new([8,11,12],1), new([13,14],-1)];
    private static Vec3[] Shape(double limit = .6, string seed = "branches") =>
        BranchMorphology.Deform(Nodes(), Axes(), Rng.FromString(seed), limit);
    private static GenerationSettings Settings(bool enabled) => new()
    { Seed = "Quercolia ventosa", Type = ElementType.BroadleafTree, Variant = Variant.Spreading, HarmonicBranches = enabled };
    private static RenderOptions Fast => new() { Shading = false, Shadows = false, Dimensions = false, TextureDensity = 0 };

    /// <summary>A disabled displacement budget preserves all original node coordinates.</summary>
    [Fact]
    public void ZeroBudgetIsIdentity() => Assert.Equal(Nodes(), Shape(0));

    /// <summary>All original roots remain fixed and every node obeys the displacement budget.</summary>
    [Fact]
    public void RootsAndBudget()
    {
        var before = Nodes(); var after = Shape();
        Assert.Equal(before.Length, after.Length);
        Assert.Equal(before[0], after[0]); Assert.Equal(before[13], after[13]);
        Assert.Contains(Enumerable.Range(0,before.Length), i => before[i].DistanceTo(after[i]) > 1e-5);
        Assert.All(Enumerable.Range(0,before.Length), i => Assert.InRange(before[i].DistanceTo(after[i]),0,.600000001));
        Assert.All(after, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y) && double.IsFinite(p.Z) && p.Y >= 0));
    }

    /// <summary>Branch directions stay local to their source, including first edges attached to parent axes.</summary>
    [Fact]
    public void ConnectedEdgesRemainLocal()
    {
        var before = Nodes(); var after = Shape(10);
        foreach (var axis in Axes())
        for (int i = 1; i < axis.Nodes.Count; i++)
        {
            int a = axis.Nodes[i-1], b = axis.Nodes[i];
            var oldEdge = before[b]-before[a]; var edge = after[b]-after[a];
            Assert.InRange(edge.Length / oldEdge.Length,.95,1.05);
            Assert.True(edge.Normalized().Dot(oldEdge.Normalized()) > .90);
        }
    }

    /// <summary>Fixed seed gives identical geometry; another seed changes the local angular phases.</summary>
    [Fact]
    public void DeterministicAndSeeded()
    {
        Assert.Equal(Shape(), Shape());
        Assert.False(Shape().SequenceEqual(Shape(seed:"another")));
    }

    /// <summary>Axis deformation neither changes the input array nor consumes the parent random stream.</summary>
    [Fact]
    public void SourceAndRandomStreamRemainUnchanged()
    {
        var input = Nodes(); var rng = Rng.FromString("branches");
        _ = BranchMorphology.Deform(input,Axes(),rng,.6);
        Assert.Equal(Nodes(),input);
        Assert.Equal(Rng.FromString("branches").NextUInt(),rng.NextUInt());
    }

    /// <summary>Malformed parent ownership is rejected instead of disconnecting the skeleton.</summary>
    [Fact]
    public void InvalidAttachmentRejected()
    {
        var axes = Axes(); axes[2] = new BranchAxis([8,11,12],0);
        Assert.Throws<ArgumentException>(()=>BranchMorphology.Deform(Nodes(),axes,Rng.FromString("bad"),1));
    }

    /// <summary>Ground protection prevents any previously nonnegative node becoming buried.</summary>
    [Fact]
    public void GroundGuard()
    {
        Vec3[] nodes = Enumerable.Range(0,18).Select(i=>new Vec3(i,0,0)).ToArray();
        var axes = new BranchAxis[] { new(Enumerable.Range(0,18).ToArray(),-1) };
        var result = BranchMorphology.Deform(nodes,axes,Rng.FromString("ground"),10);
        Assert.Equal(nodes[0],result[0]);
        Assert.All(result,p=>Assert.True(p.Y>=0));
    }

    /// <summary>Space colonization node count and iteration history remain unchanged by the optional deformation.</summary>
    [Fact]
    public void FactoryPreservesTopologyCounts()
    {
        var original = Assert.IsType<ColonizationPlant>(Assert.Single(FloraFactory.Create(Settings(false)).Elements));
        var experimental = Assert.IsType<ColonizationPlant>(Assert.Single(FloraFactory.Create(Settings(true)).Elements));
        Assert.Equal(original.NodeCount,experimental.NodeCount);
        Assert.Equal(original.Iterations,experimental.Iterations);
        Assert.True(experimental.Height > 0 && experimental.FootprintRadius > 0);
    }

    /// <summary>Diagnostic axes and foliage are derived from deformed geometry, not an output-only line filter.</summary>
    [Fact]
    public void ActualAxesAndFoliageChange()
    {
        var cam = Camera.For(ViewKind.Elevation,31);
        var a = JsonNode.Parse(GeometryDiagnostics.Inspect(FloraFactory.Create(Settings(false)),cam,Fast).Json)!;
        var b = JsonNode.Parse(GeometryDiagnostics.Inspect(FloraFactory.Create(Settings(true)),cam,Fast).Json)!;
        Assert.NotEmpty(a["Axes"]!.AsArray()); Assert.NotEmpty(b["Axes"]!.AsArray());
        Assert.Equal(a["Axes"]!.AsArray().Count,b["Axes"]!.AsArray().Count);
        Assert.False(JsonNode.DeepEquals(a["Axes"],b["Axes"]));
        Assert.NotEmpty(b["FoliageMasses"]!.AsArray());
        Assert.False(JsonNode.DeepEquals(a["FoliageMasses"],b["FoliageMasses"]));
    }

    /// <summary>Repeated experimental generation is stable, including projected rendering.</summary>
    [Fact]
    public void ExperimentalSvgRepeatable()
    {
        string Draw() => SvgExporter.Export(SceneRenderer.Render(FloraFactory.Create(Settings(true)),Camera.For(ViewKind.Plan,31),Fast));
        Assert.Equal(Draw(),Draw());
    }

    /// <summary>Agave does not use woody axis deformation and keeps its output unchanged.</summary>
    [Fact]
    public void UnsupportedFamilyUnchanged()
    {
        string Draw(bool enabled) => SvgExporter.Export(SceneRenderer.Render(FloraFactory.Create(new GenerationSettings
        { Type = ElementType.Agave, Variant = Variant.OpenRosette, Seed = "agave", HarmonicBranches = enabled }),Camera.For(ViewKind.Elevation),Fast));
        Assert.Equal(Draw(false),Draw(true));
    }

    /// <summary>The preset flag round-trips and older version-one documents default to the original generator.</summary>
    [Fact]
    public void PresetRoundTripAndLegacy()
    {
        var config = new PlateConfiguration(Settings(true),ViewKind.Elevation,0,new RenderOptions());
        byte[] bytes = PresetLibraryStore.Serialize([PresetLibraryStore.Create("Experiment",config)]);
        Assert.True(Assert.Single(PresetLibraryStore.Deserialize(bytes)).Configuration.Settings.HarmonicBranches);
        var json = JsonNode.Parse(bytes)!;
        json["Entries"]![0]!["Configuration"]!["Settings"]!.AsObject().Remove("HarmonicBranches");
        Assert.False(Assert.Single(PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(json.ToJsonString()))).Configuration.Settings.HarmonicBranches);
    }

    /// <summary>The history flag round-trips and older version-one histories keep their original morphology.</summary>
    [Fact]
    public void HistoryRoundTripAndLegacy()
    {
        string path = Path.Combine(Path.GetTempPath(),"flora-harmonic-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            var config = new PlateConfiguration(Settings(true),ViewKind.Elevation,0,new RenderOptions());
            PlateHistoryStore.Write(path,[config]);
            Assert.True(Assert.Single(PlateHistoryStore.Read(path)).Settings.HarmonicBranches);
            var json = JsonNode.Parse(File.ReadAllText(path))!;
            json["Entries"]![0]!["Settings"]!.AsObject().Remove("HarmonicBranches");
            File.WriteAllText(path,json.ToJsonString());
            Assert.False(Assert.Single(PlateHistoryStore.Read(path)).Settings.HarmonicBranches);
        }
        finally { File.Delete(path); }
    }
}
