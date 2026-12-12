using System.Text;
using System.Text.Json.Nodes;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;
using ProceduralFlora.Processing;

namespace ProceduralFlora.Tests;

/// <summary>Local-depth cap, analytic vector clipping, fallback and persistence regression cases.</summary>
public sealed class LocalSurfaceDepthTests
{
    private static Polygon Box(double x0, double x1, double y0 = -1, double y1 = 1) => new(
        [new Vec2(x0,y0),new Vec2(x1,y0),new Vec2(x1,y1),new Vec2(x0,y1)]);
    private static Stroke Line(double x0, double x1, double y = 0) => new(
        [new Vec2(x0,y),new Vec2(x1,y)],StrokeKind.Detail,BoundaryRole.Internal);
    private static SurfaceDepthProfile Cap(double x = 0, double baseDepth = 0, double radius = 2, double thickness = 4) =>
        new(new Vec2(x,0),new Vec2(1/radius,0),new Vec2(0,1/radius),baseDepth,thickness);
    private static RenderOptions Fast => new() { LocalSurfaceDepth = true, Shading = false, Shadows = false,
        ShowGround = false, Dimensions = false, TextureDensity = 0 };
    private static FloraScene Tree(ElementType type = ElementType.BroadleafTree) => FloraFactory.Create(new GenerationSettings
        { Type = type, Seed = "Quercolia ventosa" });
    private static double Length(IEnumerable<Stroke> lines) => lines.Sum(s=>PolyOps.Length(s.Points));

    /// <summary>Cap depths vary from centre to rim without extending the existing polygon coverage.</summary>
    [Fact]
    public void CapDepthIsBounded()
    {
        var c = Cap();
        Assert.Equal(4,c.At(Vec2.Zero),10);
        Assert.Equal(3,c.At(new Vec2(1,0)),10);
        Assert.Equal(0,c.At(new Vec2(2,0)),10);
        Assert.Equal(0,c.At(new Vec2(3,0)),10);
    }

    /// <summary>Growth scales the projected coordinates and the local depth about the world base.</summary>
    [Fact]
    public void UniformScaleTransformsBothDepthAndScreen()
    {
        var c = Cap(5,7); var pivot = new Vec2(2,3); double d = 4, k = .37;
        var p = new Vec2(6,.5); var scaled = c.Scale(pivot,d,k);
        Assert.Equal(d+k*(c.At(p)-d),scaled.At(pivot+(p-pivot)*k),10);
        Assert.Equal(c.RadiusSquared(p),scaled.RadiusSquared(pivot+(p-pivot)*k),10);
    }

    /// <summary>A cap nearer at its centre than a constant-depth line removes only the middle interval.</summary>
    [Fact]
    public void TwoAnalyticCrossingsSplitLine()
    {
        var source = new DepthItem(3); var front = new DepthItem(0) { SurfaceDepth = Cap() };
        var line = Line(-3,3);
        var visible = LocalSurfaceDepth.Visible(line,source,front,Box(-3,3),false);
        Assert.Equal(2,visible.Count);
        Assert.Equal(-1,visible[0].Points[^1].X,6);
        Assert.Equal(1,visible[1].Points[0].X,6);
        Assert.Equal(4,Length(visible),6);
        Assert.All(visible,s=>{ Assert.Equal(line.Kind,s.Kind); Assert.Equal(line.Boundary,s.Boundary); });
    }

    /// <summary>Two overlapping caps can reverse their nominal scalar painter order within one overlap.</summary>
    [Fact]
    public void TwoCapsExchangeFrontOwnership()
    {
        var a = new DepthItem(0) { SurfaceDepth = Cap(-.5) };
        var b = new DepthItem(1) { SurfaceDepth = Cap(.5) };
        var poly = Box(-1,1);
        a.Occluders.Add(poly); b.Occluders.Add(poly);
        a.Strokes.Add(Line(-1,1)); b.Strokes.Add(Line(-1,1));
        var drawing = new Drawing(); drawing.ComposeLocalDepth([a,b]);
        Assert.Equal(2,drawing.Strokes.Count);
        Assert.Equal(-1,drawing.Strokes[0].Points[0].X,8);
        Assert.Equal(0,drawing.Strokes[0].Points[^1].X,6);
        Assert.Equal(0,drawing.Strokes[1].Points[0].X,6);
        Assert.Equal(1,drawing.Strokes[1].Points[^1].X,8);
        Assert.Equal(2,Length(drawing.Strokes),6);
        Assert.Single(a.Strokes); Assert.Single(b.Strokes);
    }

    /// <summary>Coverage remains the actual polygon even where the cap would otherwise obscure a line.</summary>
    [Fact]
    public void PolygonLimitsCoverage()
    {
        var source = new DepthItem(0); var front = new DepthItem(1) { SurfaceDepth = Cap() };
        var result = LocalSurfaceDepth.Visible(Line(-3,3),source,front,Box(.25,.5),true);
        Assert.Equal(2,result.Count);
        Assert.Equal(.25,result[0].Points[^1].X,8);
        Assert.Equal(.5,result[1].Points[0].X,8);
    }

    /// <summary>Analytic intersections detect a short hidden interval without a sampling-grid requirement.</summary>
    [Fact]
    public void NarrowOcclusionIntervalIsNotMissed()
    {
        var source = new DepthItem(3.9999); var front = new DepthItem(0) { SurfaceDepth = Cap() };
        var pieces = LocalSurfaceDepth.Visible(Line(-3,3),source,front,Box(-3,3),false);
        Assert.Equal(2,pieces.Count);
        Assert.InRange(6-Length(pieces),.0199,.0201);
    }

    /// <summary>A tangent contact alone, with the source owning ties, leaves the input stroke unchanged.</summary>
    [Fact]
    public void TangentAndUnchangedVertices()
    {
        var source = new DepthItem(4); var front = new DepthItem(0) { SurfaceDepth = Cap() };
        var line = Line(-3,3);
        Assert.Same(line,Assert.Single(LocalSurfaceDepth.Visible(line,source,front,Box(-3,3),false)));
    }

    /// <summary>Equal local depth uses deterministic stable ownership rather than deleting both strokes.</summary>
    [Fact]
    public void EqualCapsHaveOneOwner()
    {
        var a = new DepthItem(0) { SurfaceDepth = Cap() }; var b = new DepthItem(0) { SurfaceDepth = Cap() };
        a.Occluders.Add(Box(-2,2)); b.Occluders.Add(Box(-2,2));
        a.Strokes.Add(Line(-1,1)); b.Strokes.Add(Line(-1,1));
        var d = new Drawing(); d.ComposeLocalDepth([a,b]);
        Assert.Same(b.Strokes[0],Assert.Single(d.Strokes));
    }

    /// <summary>A clipped closed ring remains open and joins its visible pieces across the original seam.</summary>
    [Fact]
    public void ClosedRingDoesNotBridgeHiddenPart()
    {
        var ring = new Stroke(Box(-2,2).ToClosedPolyline(),StrokeKind.Outline,BoundaryRole.Silhouette);
        var source = new DepthItem(0); var front = new DepthItem(1) { SurfaceDepth = Cap(2) };
        var result = LocalSurfaceDepth.Visible(ring,source,front,Box(1.5,2.5,-.5,.5),true);
        var kept = Assert.Single(result);
        Assert.False(kept.IsClosed); Assert.Equal(BoundaryRole.Silhouette,kept.Boundary);
        Assert.Equal(11,Length(result),7);
    }

    /// <summary>Unsupported scalar-only composition agrees with the existing painter on a known fixture.</summary>
    [Fact]
    public void ScalarFallbackMatchesPainter()
    {
        var a = new DepthItem(0); var b = new DepthItem(1);
        a.Strokes.Add(Line(-3,3)); b.Occluders.Add(Box(-1,1));
        var original = new Drawing(); original.Compose([a,b]);
        var experimental = new Drawing(); experimental.ComposeLocalDepth([a,b]);
        Assert.Equal(original.Strokes.SelectMany(s=>s.Points).ToArray(),experimental.Strokes.SelectMany(s=>s.Points).ToArray());
    }

    /// <summary>Actual broadleaf diagnostic capture reports local caps and matches the ordinary SVG/DXF path.</summary>
    [Fact]
    public void BroadleafUsesLocalDepthAndDeterministicExports()
    {
        var scene = Tree(); var cam = Camera.For(ViewKind.Elevation,31);
        var options = Fast with { DrawingStyle = DrawingStyle.OrganicSketch };
        var inspected = GeometryDiagnostics.Inspect(scene,cam,options);
        var json = JsonNode.Parse(inspected.Json)!;
        Assert.True(json["LocalDepthActive"]!.GetValue<bool>());
        Assert.Contains(json["DepthItems"]!.AsArray(),i=>i!["LocalCap"] is not null);
        Assert.Equal("Per source item",json["OcclusionMetric"]!.GetValue<string>());
        var plate = SceneRenderer.Render(scene,cam,options);
        Assert.NotEmpty(plate.Strokes);
        Assert.Equal(SvgExporter.Export(plate),SvgExporter.Export(inspected.Plate));
        Assert.Equal(DxfExporter.Export(plate),DxfExporter.Export(inspected.Plate));
    }

    /// <summary>Growing conifer caps remain registered in the current camera and are not adult-sized.</summary>
    [Fact]
    public void GrowingConiferCapsScale()
    {
        var scene = Tree(ElementType.ConiferTree); var cam = Camera.For(ViewKind.Elevation,31);
        var a = JsonNode.Parse(GeometryDiagnostics.Inspect(scene,cam,Fast).Json)!;
        var b = JsonNode.Parse(GeometryDiagnostics.Inspect(scene,cam,Fast with { Growth = .5 }).Json)!;
        var cap = a["DepthItems"]!.AsArray().First(i=>i!["LocalCap"] is not null)!["LocalCap"]!;
        var grown = b["DepthItems"]!.AsArray().First(i=>i!["LocalCap"] is not null)!["LocalCap"]!;
        Assert.Equal(cap["Thickness"]!.GetValue<double>()*Math.Pow(.5,.85),grown["Thickness"]!.GetValue<double>(),8);
    }

    /// <summary>Solid fills and independent plan symbols retain the old renderer and report why.</summary>
    [Fact]
    public void IncompatibleModesFallBackWithoutChangingOutput()
    {
        var scene = Tree();
        foreach (var (cam,opt,reason) in new[] {
            (Camera.For(ViewKind.Elevation),Fast with { ShadowFills = true },"Solid fills"),
            (Camera.For(ViewKind.Plan),Fast with { PlanStyle = PlanStyle.CrownAndBranches },"Independent plan convention") })
        {
            var inspected = GeometryDiagnostics.Inspect(scene,cam,opt);
            var json = JsonNode.Parse(inspected.Json)!;
            Assert.False(json["LocalDepthActive"]!.GetValue<bool>());
            Assert.Equal(reason,json["LocalDepthReason"]!.GetValue<string>());
            Assert.Equal(SvgExporter.Export(SceneRenderer.Render(scene,cam,opt with { LocalSurfaceDepth = false })),SvgExporter.Export(inspected.Plate));
        }
    }

    /// <summary>Unsupported agaves at partial growth retain the original renderer and scale.</summary>
    [Fact]
    public void UnsupportedFamilyIsUnchanged()
    {
        var scene = Tree(ElementType.Agave); var cam = Camera.For(ViewKind.Axonometric,37);
        var options = Fast with { Growth = .4 };
        var inspected = GeometryDiagnostics.Inspect(scene,cam,options);
        Assert.Equal("No supported profiles",JsonNode.Parse(inspected.Json)!["LocalDepthReason"]!.GetValue<string>());
        Assert.Equal(SvgExporter.Export(SceneRenderer.Render(scene,cam,options with { LocalSurfaceDepth = false })),SvgExporter.Export(inspected.Plate));
    }

    /// <summary>New preferences survive preset and history round-trips; missing v1 fields retain the default.</summary>
    [Fact]
    public void OptionalPreferenceRoundTrips()
    {
        var config = new PlateConfiguration(new GenerationSettings { Seed = "local-depth" },ViewKind.Elevation,0,Fast);
        var preset = PresetLibraryStore.Create("Local depth",config);
        var bytes = PresetLibraryStore.Serialize([preset]);
        Assert.True(Assert.Single(PresetLibraryStore.Deserialize(bytes)).Configuration.Options.LocalSurfaceDepth);
        var json = JsonNode.Parse(bytes)!;
        json["Entries"]![0]!["Configuration"]!["Options"]!.AsObject().Remove("LocalSurfaceDepth");
        Assert.False(Assert.Single(PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(json.ToJsonString()))).Configuration.Options.LocalSurfaceDepth);
        var path = Path.Combine(Path.GetTempPath(),"flora-local-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            PlateHistoryStore.Write(path,[config]);
            Assert.True(Assert.Single(PlateHistoryStore.Read(path)).Options.LocalSurfaceDepth);
            var old = JsonNode.Parse(File.ReadAllText(path))!;
            old["Entries"]![0]!["Options"]!.AsObject().Remove("LocalSurfaceDepth");
            File.WriteAllText(path,old.ToJsonString());
            Assert.False(Assert.Single(PlateHistoryStore.Read(path)).Options.LocalSurfaceDepth);
        }
        finally { File.Delete(path); }
    }
}
