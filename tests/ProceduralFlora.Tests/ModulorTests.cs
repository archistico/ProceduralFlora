using System.Text;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks source geometry, real scale, projection, export and compatibility of the Modulor annotation.</summary>
public sealed class ModulorTests
{
    private static Fill Figure() => ModulorFigure.Place(new BBox(-20, -100, 20, 0), 1);
    private static Plate Sample() => new([new Stroke([new Vec2(-20, 0), new Vec2(20, -100)], StrokeKind.Outline)], "", "", ViewKind.Elevation)
    { Fills = [Figure()] };
    private static PlateConfiguration Configuration() => new(new GenerationSettings { Seed = "modulor" }, ViewKind.Elevation, 0,
        new RenderOptions { ShowScaleFigure = true });

    /// <summary>Checks the supplied contour, its two apertures, ground level and metric height.</summary>
    [Fact]
    public void SourceGeometryHasRealScaleAndHoles()
    {
        var f = Figure();
        Assert.Equal(465, f.Shape.Count);
        Assert.Equal(new[] { 44, 34 }, f.Holes.Select(h => h.Count));
        Assert.Equal(0, f.Shape.Bounds.MaxY, 8);
        Assert.Equal(22.6, f.Shape.Bounds.Height, 8);
        Assert.True(f.Shape.Bounds.MinX > 20);
        Assert.All(f.Holes, h => Assert.All(h.Points, p => Assert.True(f.Shape.Contains(p))));
    }

    /// <summary>Checks that fitting and translation include the complete silhouette and its holes.</summary>
    [Fact]
    public void FigureParticipatesInBoundsAndTranslation()
    {
        var plate = Sample();
        var figure = Assert.Single(plate.Fills);
        Assert.Equal(figure.Shape.Bounds.MaxX, plate.Bounds.MaxX);
        var d = new Vec2(10, -5);
        var translated = Assert.Single(plate.Translate(d).Fills);
        Assert.Equal(figure.Shape.Points[0] + d, translated.Shape.Points[0]);
        Assert.Equal(figure.Holes[0].Points[0] + d, translated.Holes[0].Points[0]);
    }

    /// <summary>Checks that only elevations and the elevation component of sheets get one figure.</summary>
    [Fact]
    public void FigureFollowsProjectionAndCheckbox()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = ElementType.Pebble, Seed = "modulor" });
        var options = new RenderOptions { ShowScaleFigure = true, Dimensions = false, Shading = false, Shadows = false };
        foreach (var view in Enum.GetValues<ViewKind>())
        {
            var plate = SceneRenderer.Render(scene, Camera.For(view, 0), options);
            Assert.Equal(view is ViewKind.Elevation or ViewKind.Sheet ? 1 : 0,
                plate.Fills.Count(f => f.Kind == FillKind.ScaleFigure));
        }
        var disabled = SceneRenderer.Render(scene, Camera.For(ViewKind.Elevation, 0), options with { ShowScaleFigure = false });
        Assert.DoesNotContain(disabled.Fills, f => f.Kind == FillKind.ScaleFigure);
    }

    /// <summary>Checks black compound SVG fill and three closed subpaths.</summary>
    [Fact]
    public void SvgRetainsTransparentApertures()
    {
        var doc = XDocument.Parse(SvgExporter.Export(Sample()));
        var path = Assert.Single(doc.Descendants().Where(e => (string?)e.Attribute("data-kind") == "scale-figure"));
        Assert.Equal("#000000", (string?)path.Attribute("fill"));
        Assert.Equal("evenodd", (string?)path.Attribute("fill-rule"));
        Assert.Equal(3, ((string)path.Attribute("d")!).Count(c => c == 'Z'));
    }

    /// <summary>Checks that DXF includes the outer and inner contours as closed annotation polylines.</summary>
    [Fact]
    public void DxfRetainsThreeClosedContours()
    {
        var text = DxfExporter.Export(Sample(), false);
        Assert.Equal(3, text.Split("0\nPOLYLINE\n8\nFLORA_ANNOTATION\n").Length - 1);
        Assert.Equal(3, text.Split("70\n1\n0\nVERTEX\n").Length - 1);
    }

    /// <summary>Checks that a pre-R17 preset without the additive field remains readable.</summary>
    [Fact]
    public void OlderPresetDefaultsFigureOff()
    {
        var json = JsonNode.Parse(Encoding.UTF8.GetString(PresetLibraryStore.Serialize([PresetLibraryStore.Create("sample", Configuration())])))!;
        json["Entries"]![0]!["Configuration"]!["Options"]!.AsObject().Remove("ShowScaleFigure");
        Assert.False(Assert.Single(PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(json.ToJsonString()))).Configuration.Options.ShowScaleFigure);
    }

    /// <summary>Checks that a pre-R17 history without the additive field remains readable.</summary>
    [Fact]
    public void OlderHistoryDefaultsFigureOff()
    {
        string path = Path.Combine(Path.GetTempPath(), "flora-modulor-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            PlateHistoryStore.Write(path, [Configuration()]);
            var json = JsonNode.Parse(File.ReadAllText(path))!;
            json["Entries"]![0]!["Options"]!.AsObject().Remove("ShowScaleFigure");
            File.WriteAllText(path, json.ToJsonString());
            Assert.False(Assert.Single(PlateHistoryStore.Read(path)).Options.ShowScaleFigure);
        }
        finally { File.Delete(path); }
    }

    /// <summary>Checks that pen-only profiles do not reserve space for an omitted filled annotation.</summary>
    [Fact]
    public void PlotterDisablesScaleFigure()
    {
        Assert.False(ExportProfiles.Resolve(Configuration(), ExportProfile.Plotter).Configuration.Options.ShowScaleFigure);
    }
}
