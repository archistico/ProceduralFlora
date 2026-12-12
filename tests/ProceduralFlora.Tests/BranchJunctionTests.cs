using System.Text;
using System.Text.Json.Nodes;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Verifies exact attachment retention, bounded local flares, shared axes and compatible persistence.</summary>
public sealed class BranchJunctionTests
{
    private static Vec3[] Axis() => [new(0,0,0),new(1,2,0),new(0,4,0),new(1,6,1),new(0,8,2),new(1,10,3)];
    private static double[] Radii() => [3,2.7,2.5,2,1.5,1];
    private static GenerationSettings Settings(bool enabled, bool harmonic = false) => new()
    { Type = ElementType.BroadleafTree, Variant = Variant.Spreading, Seed = "Quercolia ventosa", SmoothJunctions = enabled, HarmonicBranches = harmonic };
    private static RenderOptions Fast => new() { Shading = false, Shadows = false, Dimensions = false, TextureDensity = 0 };

    /// <summary>Odd-index attachments survive the decimation and smoothing exactly.</summary>
    [Fact]
    public void AttachmentVerticesArePinned()
    {
        var points = Axis(); var radii = Radii();
        var a = BranchJunctions.Prepare(points,radii,new HashSet<int>{1,3});
        Assert.Equal(points[0],a.Points[0]); Assert.Equal(points[^1],a.Points[^1]);
        Assert.Equal(radii[1],a.Radii[a.Points.IndexOf(points[1])]);
        Assert.Equal(radii[3],a.Radii[a.Points.IndexOf(points[3])]);
        Assert.Equal(a.Points.Count,a.Radii.Count);
        Assert.All(a.Radii,r=>Assert.True(double.IsFinite(r) && r>0));
    }

    /// <summary>At a moderate interior bend, the immediate segments share a tangent without moving the joint.</summary>
    [Fact]
    public void AnchorTangentsAgree()
    {
        Vec3[] points = [new(0,0,0),new(0,2,0),new(2,4,0)];
        var a = BranchJunctions.Prepare(points,[2,1.5,1],new HashSet<int>{1});
        int i = a.Points.IndexOf(points[1]);
        Assert.Equal(5,a.Points.Count);
        Assert.Equal(1.5,a.Radii[i]);
        var incoming = (a.Points[i]-a.Points[i-1]).Normalized();
        var outgoing = (a.Points[i+1]-a.Points[i]).Normalized();
        Assert.Equal(1,incoming.Dot(outgoing),10);
    }

    /// <summary>Unrelated samples do not become anchors merely because their projections intersect.</summary>
    [Fact]
    public void NoAnchorWithoutTopology()
    {
        var points = Axis(); var a = BranchJunctions.Prepare(points,Radii(),new HashSet<int>());
        Assert.DoesNotContain(points[1],a.Points);
        Assert.DoesNotContain(points[3],a.Points);
    }

    /// <summary>A lateral branch starts at its true joint and widens no more than 35 percent.</summary>
    [Fact]
    public void FlareIsBoundedAndLocal()
    {
        Vec3[] points = [new(0,3,0),new(2,4,0),new(4,5,0),new(6,6,0),new(8,7,0)];
        var a = BranchJunctions.Prepare(points,[1,1,1,1,1],new HashSet<int>(),3);
        Assert.Equal(points[0],a.Points[0]); Assert.Equal(points[^1],a.Points[^1]);
        Assert.Equal(1.35,a.Radii[0],10); Assert.Equal(1,a.Radii[^1],10);
        Assert.All(a.Radii,r=>Assert.InRange(r,1,1.350000001));
    }

    /// <summary>Parent radius caps a flare and a thicker child is never artificially narrowed.</summary>
    [Fact]
    public void ParentCap()
    {
        Vec3[] points = [new(0,2,0),new(4,3,0)];
        var capped = BranchJunctions.Prepare(points,[1,1],new HashSet<int>(),1.2);
        Assert.Equal(1.08,capped.Radii[0],10);
        var unchanged = BranchJunctions.Prepare(points,[1,1],new HashSet<int>(),.8);
        Assert.Equal(1,unchanged.Radii[0],10);
    }

    /// <summary>The taper inserts intermediate samples even on a two-point lateral axis.</summary>
    [Fact]
    public void ShortBranchHasTransition()
    {
        var a = BranchJunctions.Prepare([new(0,1,0),new(1,1,0)],[1,1],new HashSet<int>(),3);
        Assert.True(a.Points.Count >= 5);
        Assert.Equal(1,a.Radii[^1],10);
        Assert.True(a.Radii.Zip(a.Radii.Skip(1),(x,y)=>x>=y).All(x=>x));
    }

    /// <summary>Zero-length or hairline axes cannot acquire an artificial thick collar.</summary>
    [Fact]
    public void DegenerateAndThinBranches()
    {
        var a = BranchJunctions.Prepare([Vec3.Zero,Vec3.Zero],[1,1],new HashSet<int>(),3);
        Assert.Equal(new[]{1d,1d},a.Radii.ToArray());
        var b = BranchJunctions.Prepare([Vec3.Zero,new Vec3(1,0,0)],[.1,.1],new HashSet<int>(),3);
        Assert.Equal(new[]{.1,.1},b.Radii.ToArray());
    }

    /// <summary>The compact fade is monotone, continuous at the endpoints and zero beyond the collar.</summary>
    [Fact]
    public void SmoothstepProfile()
    {
        Assert.Equal(1,BranchJunctions.Falloff(-1));
        Assert.Equal(.5,BranchJunctions.Falloff(.5),10);
        Assert.Equal(0,BranchJunctions.Falloff(1)); Assert.Equal(0,BranchJunctions.Falloff(2));
        var samples = Enumerable.Range(0,101).Select(i=>BranchJunctions.Falloff(i/100.0)).ToArray();
        Assert.True(samples.Zip(samples.Skip(1),(a,b)=>a>=b).All(x=>x));
    }

    /// <summary>A local window follows arc distance, not other nearby segments of a folded axis.</summary>
    [Fact]
    public void LocalWindowRejectsRemoteCrossing()
    {
        Vec3[] points = [new(0,0,0),new(0,2,0),new(0,4,0),new(3,5,0),new(3,2,0),new(.1,2,0)];
        Assert.Equal((0,2),BranchJunctions.LocalWindow(points,points[1],1));
        Assert.Throws<ArgumentException>(()=>BranchJunctions.LocalWindow(points,new Vec3(.05,2,0),1));
    }

    /// <summary>Real parent axes contain the exact child start, with harmonic morphology and juvenile growth enabled.</summary>
    [Fact]
    public void DiagnosticAxesShareAttachments()
    {
        var scene = FloraFactory.Create(Settings(true,true));
        foreach (double growth in new[]{.65,1d})
        {
            var json = JsonNode.Parse(GeometryDiagnostics.Inspect(scene,Camera.For(ViewKind.Elevation,31),Fast with { Growth=growth }).Json)!;
            var axes = json["Axes"]!.AsArray();
            var byId = axes.ToDictionary(a=>a!["Id"]!.GetValue<string>(),a=>a!);
            var children = axes.Where(a=>a!["Parent"] is not null).ToArray();
            if (growth==1) Assert.NotEmpty(children);
            foreach(var child in children)
            {
                if (!byId.TryGetValue(child!["Parent"]!.GetValue<string>(),out var parent))
                {
                    // A parent prefix with only one reached node is not emitted at juvenile growth.
                    Assert.True(growth < 1);
                    continue;
                }
                Assert.Contains(parent["World"]!.AsArray(),p=>JsonNode.DeepEquals(p,child["World"]![0]));
            }
        }
    }

    /// <summary>The same prepared axes and foliage are independent of camera azimuth.</summary>
    [Fact]
    public void WorldGeometryIndependentOfCamera()
    {
        var scene = FloraFactory.Create(Settings(true));
        JsonNode Snapshot(int azimuth) => JsonNode.Parse(GeometryDiagnostics.Inspect(scene,Camera.For(ViewKind.Elevation,azimuth),Fast).Json)!;
        var a = Snapshot(0); var b = Snapshot(90);
        var aa=a["Axes"]!.AsArray(); var bb=b["Axes"]!.AsArray();
        Assert.Equal(aa.Count,bb.Count);
        for(int i=0;i<aa.Count;i++)
        {
            Assert.True(JsonNode.DeepEquals(aa[i]!["World"],bb[i]!["World"]));
            Assert.True(JsonNode.DeepEquals(aa[i]!["Radii"],bb[i]!["Radii"]));
        }
    }

    /// <summary>The experiment changes the prepared axes but not the generated foliage or topology counts.</summary>
    [Fact]
    public void FoliageAndTopologyUnchanged()
    {
        var a=FloraFactory.Create(Settings(false)); var b=FloraFactory.Create(Settings(true));
        var pa=Assert.IsType<ColonizationPlant>(Assert.Single(a.Elements)); var pb=Assert.IsType<ColonizationPlant>(Assert.Single(b.Elements));
        Assert.Equal(pa.NodeCount,pb.NodeCount); Assert.Equal(pa.Iterations,pb.Iterations);
        var cam=Camera.For(ViewKind.Elevation,31);
        var ja=JsonNode.Parse(GeometryDiagnostics.Inspect(a,cam,Fast).Json)!;
        var jb=JsonNode.Parse(GeometryDiagnostics.Inspect(b,cam,Fast).Json)!;
        Assert.True(JsonNode.DeepEquals(ja["FoliageMasses"],jb["FoliageMasses"]));
        Assert.False(JsonNode.DeepEquals(ja["Axes"],jb["Axes"]));
    }

    /// <summary>Normal SVG and DXF are unaffected by diagnostic capture in the experimental mode.</summary>
    [Fact]
    public void DiagnosticOutputParity()
    {
        var scene=FloraFactory.Create(Settings(true)); var cam=Camera.For(ViewKind.Axonometric,37);
        var options=Fast with { Leafless=true };
        var normal=SceneRenderer.Render(scene,cam,options); var diagnostic=GeometryDiagnostics.Inspect(scene,cam,options).Plate;
        Assert.Equal(SvgExporter.Export(normal),SvgExporter.Export(diagnostic));
        Assert.Equal(DxfExporter.Export(normal),DxfExporter.Export(diagnostic));
    }

    /// <summary>The registered wood casters use endpoints sampled from the actual prepared axes.</summary>
    [Fact]
    public void ShadowProxyEndpointsFollowPreparedAxes()
    {
        var settings=Settings(true); settings.Leafless=true;
        var json=JsonNode.Parse(GeometryDiagnostics.Inspect(FloraFactory.Create(settings),Camera.For(ViewKind.Elevation,31),Fast with { Shading=true, Leafless=true }).Json)!;
        static Vec3 Read(JsonNode p)=>new(p[0]!.GetValue<double>(),p[1]!.GetValue<double>(),p[2]!.GetValue<double>());
        var points=json["Axes"]!.AsArray().SelectMany(a=>a!["World"]!.AsArray()).Select(p=>Read(p!)).ToArray();
        var casters=json["ShadowCasters"]!.AsArray(); Assert.NotEmpty(casters);
        foreach(var caster in casters)
        {
            var a=Read(caster!["A"]!); var b=Read(caster["B"]!);
            Assert.Contains(points,p=>p.DistanceTo(a)<1e-7);
            Assert.Contains(points,p=>p.DistanceTo(b)<1e-7);
            Assert.True(caster["Radius"]!.GetValue<double>()>0);
        }
    }

    /// <summary>A camera-aligned axis retains finite projected tube coordinates even when projected length collapses.</summary>
    [Fact]
    public void EndOnProjectionRemainsFinite()
    {
        var cam=Camera.For(ViewKind.Elevation,0);
        Vec3[] points=[Vec3.Zero,cam.Toward*2,cam.Toward*4];
        var a=BranchJunctions.Prepare(points,[1,1,.5],new HashSet<int>{1},2);
        var (left,right)=PolyOps.Tube(a.Points.Select(cam.Project).ToList(),a.Radii);
        Assert.All(left.Concat(right),p=>Assert.True(double.IsFinite(p.X)&&double.IsFinite(p.Y)));
    }

    /// <summary>Unsupported families retain the original normal export.</summary>
    [Fact]
    public void AgaveUnaffected()
    {
        string Draw(bool enabled)=>SvgExporter.Export(SceneRenderer.Render(FloraFactory.Create(new GenerationSettings
        { Type=ElementType.Agave, Variant=Variant.OpenRosette, Seed="agave", SmoothJunctions=enabled }),Camera.For(ViewKind.Plan),Fast));
        Assert.Equal(Draw(false),Draw(true));
    }

    /// <summary>The new optional flag round-trips and older version-one preset/history documents default to false.</summary>
    [Fact]
    public void PersistenceAndLegacy()
    {
        var config=new PlateConfiguration(Settings(true),ViewKind.Elevation,0,new RenderOptions());
        var bytes=PresetLibraryStore.Serialize([PresetLibraryStore.Create("Joints",config)]);
        Assert.True(Assert.Single(PresetLibraryStore.Deserialize(bytes)).Configuration.Settings.SmoothJunctions);
        var json=JsonNode.Parse(bytes)!;
        json["Entries"]![0]!["Configuration"]!["Settings"]!.AsObject().Remove("SmoothJunctions");
        Assert.False(Assert.Single(PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(json.ToJsonString()))).Configuration.Settings.SmoothJunctions);
        string path=Path.Combine(Path.GetTempPath(),"flora-junction-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            PlateHistoryStore.Write(path,[config]); Assert.True(Assert.Single(PlateHistoryStore.Read(path)).Settings.SmoothJunctions);
            var history=JsonNode.Parse(File.ReadAllText(path))!;
            history["Entries"]![0]!["Settings"]!.AsObject().Remove("SmoothJunctions");
            File.WriteAllText(path,history.ToJsonString()); Assert.False(Assert.Single(PlateHistoryStore.Read(path)).Settings.SmoothJunctions);
        }
        finally { File.Delete(path); }
    }
}
