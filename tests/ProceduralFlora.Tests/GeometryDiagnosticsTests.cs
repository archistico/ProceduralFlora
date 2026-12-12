using System.Text.Json.Nodes;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks diagnostic isolation, actual composition, camera coordinates and supported structure coverage.</summary>
public sealed class GeometryDiagnosticsTests
{
    private static RenderOptions Fast => new() { Shading = false, Shadows = false, ShowGround = false,
        Dimensions = false, TextureDensity = 0 };

    private static FloraScene Tree(ElementType type = ElementType.BroadleafTree) => FloraFactory.Create(new GenerationSettings
        { Type = type, Seed = "Quercolia ventosa" });

    /// <summary>A known rear line crosses a rectangular foreground occluder, with reversed emission order.</summary>
    private sealed class Overlap : SceneElement
    {
        public override string Category => "Fixture";
        public override double Height => 10;
        public override double FootprintRadius => 5;
        public override void Emit(RenderContext ctx, List<DepthItem> items)
        {
            var front = new DepthItem(5);
            front.Occluders.Add(new Polygon([new Vec2(-2,-6), new Vec2(2,-6), new Vec2(2,-4), new Vec2(-2,-4)]));
            var back = new DepthItem(-5);
            back.Add([new Vec2(-5,-5),new Vec2(5,-5)],StrokeKind.Outline);
            items.Add(front); items.Add(back);
        }
        public override void EmitShadows(Vec3 light, List<Polygon> ground) { }
        public override void EmitCasters(ShadowCasters casters, RenderOptions options) =>
            casters.AddCapsule(new Vec3(1,2,3),new Vec3(4,5,6),.5,.75,this,0);
    }

    private static FloraScene Fixture() => new() { Seed = "<fixture>&", Elements = { new Overlap() } };
    private static JsonObject Data(string json) => JsonNode.Parse(json)!.AsObject();

    /// <summary>Capturing an ordinary scene must not change its normal SVG or DXF bytes.</summary>
    [Fact]
    public void NormalExportsAreUnchanged()
    {
        var scene = Tree(); var camera = Camera.For(ViewKind.Elevation,31);
        var options = Fast with { DrawingStyle = DrawingStyle.OrganicSketch, DetailLevel = DetailLevel.Detailed };
        var normal = SceneRenderer.Render(scene,camera,options);
        var inspected = GeometryDiagnostics.Inspect(scene,camera,options);
        Assert.Equal(SvgExporter.Export(normal),SvgExporter.Export(inspected.Plate));
        Assert.Equal(DxfExporter.Export(normal),DxfExporter.Export(inspected.Plate));
        Assert.Equal(SvgExporter.Export(normal),SvgExporter.Export(SceneRenderer.Render(scene,camera,options)));
    }

    /// <summary>Actual paint order is sorted by camera depth rather than emission order.</summary>
    [Fact]
    public void DepthOrderMatchesCompositor()
    {
        var data = Data(GeometryDiagnostics.Inspect(Fixture(),Camera.For(ViewKind.Elevation),Fast).Json);
        var items = data["DepthItems"]!.AsArray();
        Assert.Equal(1,items[0]!["PaintOrder"]!.GetValue<int>());
        Assert.Equal(0,items[1]!["PaintOrder"]!.GetValue<int>());
        var events = data["OcclusionEvents"]!.AsArray();
        Assert.Equal(1,events[0]!["Item"]!.GetValue<int>());
        Assert.Equal(0,events[1]!["Item"]!.GetValue<int>());
    }

    /// <summary>Removing four units of a line creates two fragments, rather than reducing the stroke count.</summary>
    [Fact]
    public void OcclusionMeasuresRemovedInk()
    {
        var inspected = GeometryDiagnostics.Inspect(Fixture(),Camera.For(ViewKind.Elevation),Fast);
        var data = Data(inspected.Json);
        var e = data["OcclusionEvents"]![1]!;
        Assert.Equal(1,e["Before"]!.GetValue<int>());
        Assert.Equal(2,e["After"]!.GetValue<int>());
        Assert.Equal(4,e["RemovedLength"]!.GetValue<double>(),8);
        Assert.Equal(2,data["ComposedStrokes"]!.AsArray().Count);
        Assert.Equal(2,inspected.Plate.Strokes.Count);
    }

    /// <summary>Light-space proxy conversion recovers the actual world coordinates under a rotated light basis.</summary>
    [Fact]
    public void CastersRetainWorldCoordinates()
    {
        var data = Data(GeometryDiagnostics.Inspect(Fixture(),Camera.For(ViewKind.Axonometric,37),Fast with { Shading = true }).Json);
        var c = Assert.Single(data["ShadowCasters"]!.AsArray())!;
        Assert.Equal(1,c["A"]![0]!.GetValue<double>(),8);
        Assert.Equal(2,c["A"]![1]!.GetValue<double>(),8);
        Assert.Equal(3,c["A"]![2]!.GetValue<double>(),8);
        Assert.Equal(4,c["B"]![0]!.GetValue<double>(),8);
        Assert.Equal(5,c["B"]![1]!.GetValue<double>(),8);
        Assert.Equal(6,c["B"]![2]!.GetValue<double>(),8);
        Assert.Equal(.5,c["Radius"]!.GetValue<double>());
    }

    /// <summary>Real colonization axes, foliage and item ownership are captured without invented proxy radii.</summary>
    [Fact]
    public void BroadleafContainsAxesAndMasses()
    {
        var data = Data(GeometryDiagnostics.Inspect(Tree(),Camera.For(ViewKind.Elevation),Fast).Json);
        Assert.NotEmpty(data["Axes"]!.AsArray());
        Assert.NotEmpty(data["FoliageMasses"]!.AsArray());
        Assert.Contains(data["DepthItems"]!.AsArray(),i=>i!["Mass"] is not null);
        Assert.All(data["Axes"]!.AsArray(),a=>Assert.Equal(a!["World"]!.AsArray().Count,a["Radii"]!.AsArray().Count));
    }

    /// <summary>Conifer trunk and spray axes are present and use the selected growth scale.</summary>
    [Fact]
    public void ConiferGrowthScalesAxes()
    {
        var scene = Tree(ElementType.ConiferTree); var camera = Camera.For(ViewKind.Elevation);
        var a = Data(GeometryDiagnostics.Inspect(scene,camera,Fast).Json);
        var b = Data(GeometryDiagnostics.Inspect(scene,camera,Fast with { Growth = .5 }).Json);
        var trunk = a["Axes"]![0]!; var grown = b["Axes"]![0]!;
        Assert.Equal("0/trunk",trunk["Id"]!.GetValue<string>());
        double y = trunk["World"]!.AsArray().Last()![1]!.GetValue<double>();
        double yg = grown["World"]!.AsArray().Last()![1]!.GetValue<double>();
        Assert.Equal(y*Math.Pow(.5,.85),yg,8);
        Assert.NotEmpty(b["FoliageMasses"]!.AsArray());
    }

    /// <summary>Projected coordinates correspond to the captured world-space branch axes at cardinal rotations.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(180)]
    [InlineData(270)]
    public void CameraProjectionMatchesWorld(int azimuth)
    {
        var cam = Camera.For(ViewKind.Elevation,azimuth);
        var data = Data(GeometryDiagnostics.Inspect(Tree(),cam,Fast).Json);
        var axis = data["Axes"]!.AsArray().First()!;
        var w = axis["World"]!.AsArray().Last()!;
        var p = axis["Projected"]!.AsArray().Last()!;
        var actual = cam.Project(new Vec3(w[0]!.GetValue<double>(),w[1]!.GetValue<double>(),w[2]!.GetValue<double>()));
        Assert.Equal(actual.X,p[0]!.GetValue<double>(),8);
        Assert.Equal(actual.Y,p[1]!.GetValue<double>(),8);
        Assert.Equal(10d,data["UnitsPerMeter"]!.GetValue<double>());
    }

    /// <summary>Snapshot content is deterministic apart from explicitly identified elapsed time.</summary>
    [Fact]
    public void SnapshotRepeatable()
    {
        var scene = Fixture(); var cam = Camera.For(ViewKind.Elevation);
        var a = Data(GeometryDiagnostics.Inspect(scene,cam,Fast).Json);
        var b = Data(GeometryDiagnostics.Inspect(scene,cam,Fast).Json);
        a.Remove("DiagnosticRenderMilliseconds"); b.Remove("DiagnosticRenderMilliseconds");
        Assert.True(JsonNode.DeepEquals(a,b));
    }

    /// <summary>HTML safely escapes user seed and includes local SVG panels without remote assets.</summary>
    [Fact]
    public void OfflineHtmlEscapesSeed()
    {
        string html = GeometryDiagnostics.Inspect(Fixture(),Camera.For(ViewKind.Elevation),Fast).Html;
        Assert.Contains("&lt;fixture&gt;&amp;",html);
        Assert.DoesNotContain("<fixture>",html);
        Assert.Contains("data:image/svg+xml;base64,",html);
        Assert.Contains("Composition events",html);
    }

    /// <summary>Composite views are rejected instead of silently reporting a different camera.</summary>
    [Fact]
    public void CompositeViewRejected() => Assert.Throws<ArgumentException>(()=>
        GeometryDiagnostics.Inspect(Fixture(),Camera.For(ViewKind.Sheet),Fast));

    /// <summary>Cancellation does not publish an incomplete snapshot.</summary>
    [Fact]
    public void CancellationIsObserved()
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        Assert.Throws<OperationCanceledException>(()=>GeometryDiagnostics.Inspect(Fixture(),Camera.For(ViewKind.Elevation),Fast,cts.Token));
    }
}
