using System.Globalization;
using System.Xml.Linq;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Verifies destination policies, physical SVG layout and unchanged metre-based CAD coordinates.</summary>
public sealed class ExportProfileTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    /// <summary>Source configuration containing non-default drawing controls that profiles must not mutate.</summary>
    /// <returns>Fresh configuration snapshot.</returns>
    private static PlateConfiguration Configuration() => new(new GenerationSettings { Seed = "Profile specimen", Type = ElementType.Pebble },
        ViewKind.Plan, 42, new RenderOptions { Growth = 0.6, Season = Season.Autumn, OutlineStyle = OutlineStyle.ArtisticLostEdges,
            ShadowFills = true, Dimensions = true, Hatch = HatchStyle.Dashed, Shading = false });

    /// <summary>Constructs a ten-metre-wide drawing with an annotation and optional fill.</summary>
    /// <returns>Vector fixture independent of the procedural generators.</returns>
    private static Plate Sample() => new([new Stroke([new Vec2(0, 0), new Vec2(100, 0)], StrokeKind.Outline),
        new Stroke([new Vec2(10, -5), new Vec2(12, -8)], StrokeKind.Detail),
        new Stroke([new Vec2(0, 4), new Vec2(100, 4)], StrokeKind.Annotation)], "Test & specimen", "Sample", ViewKind.Elevation,
        [new PlateLabel(new Vec2(50, 5), "10 m", 1)])
        { Fills = [new Fill(new Polygon([new Vec2(0, 0), new Vec2(100, 0), new Vec2(10, -10)]), FillKind.Shade)] };

    /// <summary>Reads physical X coordinates of the first outline polyline from a serialized SVG.</summary>
    /// <param name="doc">Parsed SVG.</param>
    /// <returns>Absolute horizontal distance in millimetres.</returns>
    private static double OutlineWidth(XDocument doc)
    {
        var layer = Assert.Single(doc.Descendants(Svg + "g"), e => (string?)e.Attribute("id") == "outline");
        var line = Assert.Single(layer.Elements(Svg + "polyline"));
        var xs = line.Attribute("points")!.Value.Split(' ').Select(p => double.Parse(p.Split(',')[0], CultureInfo.InvariantCulture)).ToArray();
        return xs.Max() - xs.Min();
    }

    /// <summary>Checks that every destination clones mutable generation settings and retains seed-independent appearance fields.</summary>
    /// <param name="profile">Destination under test.</param>
    [Theory]
    [InlineData(ExportProfile.Custom)]
    [InlineData(ExportProfile.Cad)]
    [InlineData(ExportProfile.Plotter)]
    [InlineData(ExportProfile.Illustration)]
    [InlineData(ExportProfile.ArchitecturalPlate)]
    public void SourceConfigurationIsNotMutated(ExportProfile profile)
    {
        var source = Configuration();
        var plan = ExportProfiles.Resolve(source, profile);
        plan.Configuration.Settings.Seed = "changed";
        Assert.Equal("Profile specimen", source.Settings.Seed);
        Assert.Equal(OutlineStyle.ArtisticLostEdges, source.Options.OutlineStyle);
        Assert.Equal(ViewKind.Plan, source.View);
        Assert.Equal(42, plan.Configuration.Azimuth);
        Assert.Equal(Season.Autumn, plan.Configuration.Options.Season);
        Assert.Equal(0.6, plan.Configuration.Options.Growth);
    }

    /// <summary>Verifies that Custom leaves the source view and appearance untouched and uses the legacy serializer defaults.</summary>
    [Fact]
    public void CustomKeepsOriginalOptionsAndSerialization()
    {
        var source = Configuration();
        var plan = ExportProfiles.Resolve(source);
        Assert.Equal(source.Options, plan.Configuration.Options);
        Assert.Equal(source.View, plan.Configuration.View);
        Assert.Equal(new SvgOptions(), plan.Svg);
        var plate = Sample();
        Assert.Same(plate, plan.PreparePlate(plate));
        Assert.Equal(SvgExporter.Export(plate), SvgExporter.Export(plate, plan.Svg));
        Assert.Equal(DxfExporter.Export(plate), DxfExporter.Export(plate, plan.IncludeDxfTitle));
    }

    /// <summary>Verifies the reduced-detail, unfilled CAD rendering policy and omitted title.</summary>
    [Fact]
    public void CadUsesCleanMetreBasedVectorDrawing()
    {
        var plan = ExportProfiles.Resolve(Configuration(), ExportProfile.Cad);
        Assert.Equal(OutlineStyle.ClosedOutlines, plan.Configuration.Options.OutlineStyle);
        Assert.False(plan.Configuration.Options.Shadows);
        Assert.False(plan.Configuration.Options.Shading);
        Assert.False(plan.Configuration.Options.ShowGround);
        Assert.False(plan.Configuration.Options.Dimensions);
        Assert.False(plan.Configuration.Options.ShadowFills);
        Assert.Equal(0, plan.Configuration.Options.TextureDensity);
        Assert.False(plan.IncludeDxfTitle);
        Assert.Null(plan.Svg.Paper);
    }

    /// <summary>Checks the engraving hatch and solid shadow choices required by the illustration policy.</summary>
    [Fact]
    public void IllustrationUsesEngravingAndSolidShadows()
    {
        var plan = ExportProfiles.Resolve(Configuration(), ExportProfile.Illustration);
        Assert.Equal(HatchStyle.Engraving, plan.Configuration.Options.Hatch);
        Assert.True(plan.Configuration.Options.Shading);
        Assert.True(plan.Configuration.Options.ShadowFills);
        Assert.True(plan.Svg.IncludeFills);
        Assert.False(plan.Svg.OptimizeForPlotter);
    }

    /// <summary>Checks the two-view adult sheet, annotations, frame, scale caption and default A3 page.</summary>
    [Fact]
    public void ArchitecturalPlateResolvesAdultSheetWithDimensionsAndFrame()
    {
        var plan = ExportProfiles.Resolve(Configuration(), ExportProfile.ArchitecturalPlate);
        Assert.Equal(ViewKind.Sheet, plan.Configuration.View);
        Assert.Equal(1, plan.Configuration.EffectiveOptions.Growth);
        Assert.True(plan.Configuration.Options.Dimensions);
        Assert.True(plan.Configuration.Options.ShowGround);
        Assert.True(plan.Svg.Frame);
        Assert.True(plan.Svg.ShowScale);
        Assert.Equal(420, plan.Svg.PageWidthMm);
        Assert.Equal(297, plan.Svg.PageHeightMm);
    }

    /// <summary>Ensures the pen-only document contains no background, fill, annotation or text and uses one physical pen width.</summary>
    [Fact]
    public void PlotterProducesOnlyVectorPenStrokes()
    {
        var plan = ExportProfiles.Resolve(Configuration(), ExportProfile.Plotter);
        var source = Sample();
        var plate = plan.PreparePlate(source);
        var doc = XDocument.Parse(SvgExporter.Export(plate, plan.Svg));
        Assert.Empty(doc.Descendants(Svg + "rect"));
        Assert.Empty(doc.Descendants(Svg + "path"));
        Assert.Empty(doc.Descendants(Svg + "text"));
        Assert.Equal(2, doc.Descendants(Svg + "polyline").Count());
        Assert.All(doc.Descendants(Svg + "g"), g => Assert.Equal("0.25", (string?)g.Attribute("stroke-width")));
        Assert.True(plan.Svg.SortWithinLayers);
        Assert.False(plan.Configuration.Options.ShadowFills);
        Assert.Equal(3, source.Strokes.Count);
        Assert.Single(source.Fills);
        Assert.Single(source.Labels);
        Assert.DoesNotContain("\nTEXT\n", DxfExporter.Export(plate, plan.IncludeDxfTitle));
    }

    /// <summary>Checks that explicit ISO paper overrides the architectural default.</summary>
    /// <param name="paper">Requested paper format.</param>
    /// <param name="width">Expected landscape width in millimetres.</param>
    /// <param name="height">Expected landscape height in millimetres.</param>
    [Theory]
    [InlineData(ExportPaper.A4, 297, 210)]
    [InlineData(ExportPaper.A3, 420, 297)]
    [InlineData(ExportPaper.A2, 594, 420)]
    public void ExplicitPaperOverridesProfileDefault(ExportPaper paper, double width, double height)
    {
        var plan = ExportProfiles.Resolve(Configuration(), ExportProfile.ArchitecturalPlate, paper);
        Assert.Equal(width, plan.Svg.PageWidthMm);
        Assert.Equal(height, plan.Svg.PageHeightMm);
    }

    /// <summary>Measures the serialized ten-metre line in SVG page coordinates.</summary>
    /// <param name="denominator">Requested scale denominator.</param>
    /// <param name="expectedMm">Expected line width on paper in millimetres.</param>
    [Theory]
    [InlineData(50, 200)]
    [InlineData(100, 100)]
    [InlineData(200, 50)]
    [InlineData(500, 20)]
    public void FixedScalePreservesPhysicalWidth(double denominator, double expectedMm)
    {
        var plan = ExportProfiles.Resolve(Configuration(), ExportProfile.Cad, ExportPaper.A4, denominator);
        var doc = XDocument.Parse(SvgExporter.Export(Sample(), plan.Svg));
        Assert.Equal(expectedMm, OutlineWidth(doc), 3);
    }

    /// <summary>Requires an exception when a ten-metre drawing cannot fit at 1:20.</summary>
    [Fact]
    public void OversizePrintScaleIsRejectedWithoutSilentFit()
    {
        var plan = ExportProfiles.Resolve(Configuration(), ExportProfile.Cad, ExportPaper.A4, 20);
        Assert.Throws<InvalidOperationException>(() => SvgExporter.Export(Sample(), plan.Svg));
    }

    /// <summary>Checks that automatic rotation permits a two-hundred-millimetre tall drawing.</summary>
    [Fact]
    public void FixedScaleChoosesPortraitWhenItFitsBetter()
    {
        var plate = new Plate([new Stroke([new Vec2(0, 0), new Vec2(0, -100)], StrokeKind.Outline)], "", "", ViewKind.Elevation);
        var options = new SvgOptions { FixedScaleDenominator = 50 };
        var doc = XDocument.Parse(SvgExporter.Export(plate, options));
        var root = doc.Root!;
        Assert.Equal("210mm", (string?)root.Attribute("width"));
        Assert.Equal("297mm", (string?)root.Attribute("height"));
    }

    /// <summary>Checks argument validation in both the resolver and serializer.</summary>
    /// <param name="scale">Nonpositive or nonfinite denominator.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidPrintScaleIsRejected(double scale)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ExportProfiles.Resolve(Configuration(), scaleDenominator: scale));
        Assert.Throws<ArgumentOutOfRangeException>(() => SvgExporter.Export(Sample(), new SvgOptions { FixedScaleDenominator = scale }));
    }

    /// <summary>Checks that invalid margins cannot produce negative drawable dimensions.</summary>
    [Fact]
    public void InvalidPageMarginsAreRejected() => Assert.Throws<ArgumentOutOfRangeException>(() =>
        SvgExporter.Export(Sample(), new SvgOptions { MarginMm = 300 }));

    /// <summary>Checks that undefined enum values do not fall back silently to Custom.</summary>
    [Fact]
    public void InvalidEnumsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ExportProfiles.Resolve(Configuration(), (ExportProfile)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExportProfiles.Resolve(Configuration(), paper: (ExportPaper)999));
    }

    /// <summary>Verifies that a ten-metre line stays ten metres regardless of SVG paper choices.</summary>
    [Fact]
    public void PaperAndScaleDoNotAffectDxfCoordinates()
    {
        var source = Configuration();
        var a = ExportProfiles.Resolve(source, ExportProfile.Cad, ExportPaper.A4, 20);
        var b = ExportProfiles.Resolve(source, ExportProfile.Cad, ExportPaper.A2, 200);
        var plate = Sample();
        Assert.Equal(DxfExporter.Export(plate, a.IncludeDxfTitle), DxfExporter.Export(plate, b.IncludeDxfTitle));
        Assert.Contains("\n11\n10\n", DxfExporter.Export(plate, a.IncludeDxfTitle));
    }

    /// <summary>Checks the printed scale caption and correctly escaped title.</summary>
    [Fact]
    public void ArchitecturalSvgShowsScaleAndTitle()
    {
        var plan = ExportProfiles.Resolve(Configuration(), ExportProfile.ArchitecturalPlate, scaleDenominator: 100);
        var doc = XDocument.Parse(SvgExporter.Export(Sample(), plan.Svg));
        Assert.Contains(doc.Descendants(Svg + "text"), e => e.Value.Contains("1:100"));
        Assert.Contains(doc.Descendants(Svg + "text"), e => e.Value == "Test & specimen");
    }

    /// <summary>Compares two independently generated and serialized plotter plates with identical settings.</summary>
    [Fact]
    public void ProfileRenderingIsDeterministic()
    {
        var plan = ExportProfiles.Resolve(Configuration(), ExportProfile.Plotter);
        Assert.Equal(SvgExporter.Export(plan.Render(), plan.Svg), SvgExporter.Export(plan.Render(), plan.Svg));
    }

    /// <summary>Requires pre-cancelled render and serialization requests to abort without a document.</summary>
    [Fact]
    public void CancelledExportsDoNotSerialize()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.Throws<OperationCanceledException>(() => SvgExporter.Export(Sample(), cancellationToken: cts.Token));
        Assert.Throws<OperationCanceledException>(() => DxfExporter.Export(Sample(), cancellationToken: cts.Token));
        Assert.Throws<OperationCanceledException>(() => ExportProfiles.Resolve(Configuration()).Render(cts.Token));
    }
}
