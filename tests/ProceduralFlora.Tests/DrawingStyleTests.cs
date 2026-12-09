using System.Text;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks the opt-in drawing policy independently of botanical generation.</summary>
public sealed class DrawingStyleTests
{
    /// <summary>Creates a reproducible snapshot with a non-default drawing style.</summary>
    private static PlateConfiguration Configuration() => new(new GenerationSettings { Seed = "Quercolia ventosa" },
        ViewKind.Elevation, 31, new RenderOptions { DrawingStyle = DrawingStyle.DepthStudy });

    /// <summary>Creates a closed rectangular mass with a known camera depth and no artistic lost edges.</summary>
    /// <param name="x">Left projected coordinate.</param>
    /// <param name="depth">Depth from the camera convention (larger is closer).</param>
    /// <returns>Depth item participating in foliage classification.</returns>
    private static DepthItem Mass(double x, double depth)
    {
        var poly = new Polygon([new Vec2(x, 0), new Vec2(x + 4, 0), new Vec2(x + 4, 4), new Vec2(x, 4)]);
        var item = new DepthItem(depth);
        item.Occluders.Add(poly);
        FoliageOutlines.Add(item, poly, new RenderOptions(), poly.Bounds.Center, new Vec2(-1, 0), 0,
            null, new Perlin(Rng.FromString("depth")), 0.35, 0.2);
        return item;
    }

    /// <summary>Default rendering remains the original style and does not introduce a DXF layer.</summary>
    [Fact]
    public void DefaultIsBotanicalAndPreservesLegacyLayerTable()
    {
        Assert.Equal(DrawingStyle.BotanicalDetailed, new RenderOptions().DrawingStyle);
        var stroke = new Stroke([new(0, 0), new(1, 1)], StrokeKind.Outline, BoundaryRole.Internal);
        Assert.Same(stroke, DrawingStyles.StyleStroke(DrawingStyle.BotanicalDetailed, stroke));
        var plate = new Plate([stroke], "", "", ViewKind.Elevation);
        Assert.DoesNotContain("FLORA_INTERNALOUTLINE", DxfExporter.Export(plate));
    }

    /// <summary>Checks the partial-shadow curve, including its unchanged endpoints and monotonicity.</summary>
    [Fact]
    public void ShadowCurvePreservesLightAndDarkEndpoints()
    {
        double previous = 0;
        for (int i = 0; i <= 100; i++)
        {
            double s = i / 100.0;
            double enhanced = DrawingStyles.ShadowStrength(DrawingStyle.DepthStudy, s);
            Assert.Equal(s, DrawingStyles.ShadowStrength(DrawingStyle.BotanicalDetailed, s));
            Assert.InRange(enhanced, s, Math.Min(1, s + 0.15 + 1e-12));
            Assert.True(enhanced >= previous);
            previous = enhanced;
        }
        Assert.Equal(0.65, DrawingStyles.ShadowStrength(DrawingStyle.DepthStudy, 0.5), 10);
        Assert.Equal(1, previous);
    }

    /// <summary>Tests a real caster: only points behind it relative to the light receive enhanced shadow.</summary>
    [Fact]
    public void LightDirectionAndOwnerDetermineShadowNotCameraDepth()
    {
        var owner = new object();
        var receiver = new object();
        var light = new Vec3(0, -1, 0);
        var casters = new ShadowCasters(light);
        casters.AddSphere(new Vec3(0, 5, 0), 2, 0.5, owner, 0);
        casters.Build();
        var options = new RenderOptions { Light = light, Lighting = LightMode.Sun, DrawingStyle = DrawingStyle.DepthStudy };
        foreach (double azimuth in new[] { 0d, 180d })
        {
            var ctx = new RenderContext(Camera.For(ViewKind.Elevation, azimuth), options) { Casters = casters };
            Assert.Equal(0.65, ctx.ShadowAt(Vec3.Zero, receiver, 0), 10);
            Assert.Equal(0, ctx.ShadowAt(new Vec3(0, 10, 0), receiver, 0));
            Assert.Equal(0, ctx.ShadowAt(Vec3.Zero, owner, 0));
            Assert.Equal(0, ctx.ShadowAt(new Vec3(5, 0, 0), receiver, 0));
        }
    }

    /// <summary>Checks that reversing camera-space depth reverses the visible overlap boundary.</summary>
    [Fact]
    public void OverlapBoundaryFollowsFrontMass()
    {
        foreach (double azimuth in new[] { 0d, 180d })
        {
            var camera = Camera.For(ViewKind.Elevation, azimuth);
            // Fixed projected rectangles isolate depth ordering from changes in projected shape.
            var left = Mass(0, camera.Depth(new Vec3(0, 0, -3)));
            var right = Mass(2, camera.Depth(new Vec3(0, 0, 3)));
            DepthItem[] items = [right, left];
            FoliageOutlines.Resolve(items);
            var drawing = new Drawing();
            drawing.Compose(items);
            drawing.Cleanup();
            var internalEdge = Assert.Single(drawing.Strokes, s => s.Boundary == BoundaryRole.Internal);
            Assert.All(internalEdge.Points, p => Assert.Equal(azimuth == 0 ? 2 : 4, p.X, 8));
            Assert.Equal(20, drawing.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).Sum(s => PolyOps.Length(s.Points)), 8);
            var styled = DrawingStyles.StyleStroke(DrawingStyle.DepthStudy, internalEdge);
            Assert.Equal(StrokeKind.InternalOutline, styled.Kind);
            Assert.Same(internalEdge.Points, styled.Points);
        }
    }

    /// <summary>Checks that silhouettes, fine texture, hatch and structural strokes retain their original category.</summary>
    [Fact]
    public void HierarchyDoesNotRemoveFineDetailOrReclassifySilhouette()
    {
        foreach (var (kind, boundary) in new[] { (StrokeKind.Outline, BoundaryRole.Silhouette),
            (StrokeKind.Outline, BoundaryRole.None), (StrokeKind.Detail, BoundaryRole.None),
            (StrokeKind.Hatch, BoundaryRole.None), (StrokeKind.Annotation, BoundaryRole.None) })
        {
            var stroke = new Stroke([new(0, 0), new(1, 1)], kind, boundary);
            Assert.Same(stroke, DrawingStyles.StyleStroke(DrawingStyle.DepthStudy, stroke));
        }
    }

    /// <summary>Checks the real rendering pipeline with shading disabled: style changes only pen categories.</summary>
    [Fact]
    public void SameSceneWithoutShadingRetainsEveryVertexAndRole()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Seed = "Quercolia ventosa", Type = ElementType.BroadleafTree, Variant = Variant.Round });
        var camera = Camera.For(ViewKind.Elevation, 31);
        var options = new RenderOptions { Shading = false, Shadows = false, LostEdges = 0, Dimensions = false, ShowGround = false };
        var a = SceneRenderer.Render(scene, camera, options);
        var b = SceneRenderer.Render(scene, camera, options with { DrawingStyle = DrawingStyle.DepthStudy });
        Assert.Equal(a.Bounds, b.Bounds);
        Assert.Equal(a.Strokes.Count, b.Strokes.Count);
        Assert.Contains(b.Strokes, s => s.Kind == StrokeKind.InternalOutline);
        for (int i = 0; i < a.Strokes.Count; i++)
        {
            Assert.Equal(a.Strokes[i].Points.ToArray(), b.Strokes[i].Points.ToArray());
            Assert.Equal(a.Strokes[i].Boundary, b.Strokes[i].Boundary);
            Assert.Equal(DrawingStyles.StyleStroke(DrawingStyle.DepthStudy, a.Strokes[i]).Kind, b.Strokes[i].Kind);
        }
    }

    /// <summary>Checks SVG hierarchy and DXF layer mapping while preserving physical geometry.</summary>
    [Fact]
    public void ExportSeparatesInteriorPenAndRespectsUniformPlotterWidth()
    {
        var plate = new Plate([new Stroke([new(0, 0), new(4, 4)], StrokeKind.Outline, BoundaryRole.Silhouette),
            new Stroke([new(0, 4), new(4, 0)], StrokeKind.InternalOutline, BoundaryRole.Internal)], "", "", ViewKind.Elevation);
        string Width(XDocument doc, string id) => (string)doc.Descendants().Single(e => (string?)e.Attribute("id") == id).Attribute("stroke-width")!;
        var svg = XDocument.Parse(SvgExporter.Export(plate));
        Assert.Equal("0.35", Width(svg, "outline"));
        Assert.Equal("0.28", Width(svg, "internaloutline"));
        var plotter = XDocument.Parse(SvgExporter.Export(plate, new SvgOptions { UniformPenWidthMm = 0.25 }));
        Assert.Equal("0.25", Width(plotter, "internaloutline"));
        Assert.Contains("0\nLINE\n8\nFLORA_INTERNALOUTLINE\n", DxfExporter.Export(plate));
    }

    /// <summary>Checks preset roundtrip and backwards compatibility of snapshots with no style field.</summary>
    [Fact]
    public void PresetStyleRoundTripsAndOldPresetDefaultsToBotanical()
    {
        var data = PresetLibraryStore.Serialize([PresetLibraryStore.Create("study", Configuration())]);
        Assert.Equal(DrawingStyle.DepthStudy, Assert.Single(PresetLibraryStore.Deserialize(data)).Configuration.Options.DrawingStyle);
        var json = JsonNode.Parse(Encoding.UTF8.GetString(data))!;
        json["Entries"]![0]!["Configuration"]!["Options"]!.AsObject().Remove("DrawingStyle");
        Assert.Equal(DrawingStyle.BotanicalDetailed, Assert.Single(PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(json.ToJsonString()))).Configuration.Options.DrawingStyle);
    }

    /// <summary>Checks history roundtrip and compatibility with older history snapshots.</summary>
    [Fact]
    public void HistoryStyleRoundTripsAndOldHistoryDefaultsToBotanical()
    {
        string path = Path.Combine(Path.GetTempPath(), "flora-style-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            PlateHistoryStore.Write(path, [Configuration()]);
            Assert.Equal(DrawingStyle.DepthStudy, Assert.Single(PlateHistoryStore.Read(path)).Options.DrawingStyle);
            var json = JsonNode.Parse(File.ReadAllText(path))!;
            json["Entries"]![0]!["Options"]!.AsObject().Remove("DrawingStyle");
            File.WriteAllText(path, json.ToJsonString());
            Assert.Equal(DrawingStyle.BotanicalDetailed, Assert.Single(PlateHistoryStore.Read(path)).Options.DrawingStyle);
        }
        finally { File.Delete(path); }
    }

    /// <summary>Checks that all destination profiles retain style selection, but may override appearance controls.</summary>
    [Fact]
    public void ExportProfilesRetainSelectedStyle()
    {
        var configuration = Configuration();
        foreach (var profile in Enum.GetValues<ExportProfile>())
            Assert.Equal(DrawingStyle.DepthStudy, ExportProfiles.Resolve(configuration, profile).Configuration.Options.DrawingStyle);
        Assert.False(ExportProfiles.Resolve(configuration, ExportProfile.Cad).Configuration.Options.Shading);
    }

    /// <summary>Checks rejection of undefined style identifiers at validation and render entry points.</summary>
    [Fact]
    public void UnknownStyleIsRejected()
    {
        var configuration = Configuration();
        configuration = configuration with { Options = configuration.Options with { DrawingStyle = (DrawingStyle)999 } };
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Validate(configuration));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExportProfiles.Resolve(configuration));
        Assert.Throws<ArgumentOutOfRangeException>(() => SceneRenderer.Render(new FloraScene(), Camera.For(ViewKind.Elevation), configuration.Options));
    }
}
