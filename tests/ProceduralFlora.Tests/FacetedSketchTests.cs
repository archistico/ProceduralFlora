using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks projected facet construction, exact clipping and preservation of the botanical source.</summary>
public sealed class FacetedSketchTests
{
    /// <summary>Returns a rectangular test region.</summary>
    private static Polygon Box(double x0 = -10, double y0 = -8, double x1 = 10, double y1 = 8) =>
        new([new Vec2(x0,y0), new Vec2(x1,y0), new Vec2(x1,y1), new Vec2(x0,y1)]);

    /// <summary>Returns a U-shaped polygon with a gap between its arms.</summary>
    private static Polygon Concave() => new([new Vec2(0,0), new Vec2(12,0), new Vec2(12,12), new Vec2(8,12),
        new Vec2(8,4), new Vec2(4,4), new Vec2(4,12), new Vec2(0,12)]);

    /// <summary>Five convex cells cover the rectangular support, with samples inside the foliage.</summary>
    [Fact]
    public void CellsPartitionSupport()
    {
        var poly = Box();
        var cells = FacetedHatch.Build(poly, _ => .5, 1, 0);
        Assert.Equal(5, cells.Count);
        Assert.Equal(320, cells.Sum(c => Math.Abs(c.Cell.SignedArea())), 7);
        Assert.All(cells, c => Assert.True(poly.Contains(c.Site)));
        Assert.All(cells, c => Assert.All(c.Cell.Points, p => Assert.All(cells, other =>
            Assert.True(p.DistanceTo(c.Site) <= p.DistanceTo(other.Site) + 1e-7))));
    }

    /// <summary>Small regions and invalid spacing do not create an intrusive mesh.</summary>
    [Fact]
    public void TinyRegionsFallBack()
    {
        Assert.Empty(FacetedHatch.Build(Box(0,0,3,3), _ => 1, 1, 0));
        Assert.Empty(FacetedHatch.Build(Box(), _ => 1, 0, 0));
    }

    /// <summary>Samples are inside the actual contour even if its support box contains empty space.</summary>
    [Fact]
    public void ConcaveSamplesStayInside()
    {
        var poly = Concave();
        var cells = FacetedHatch.Build(poly, p => p.X / 12, 1, 0);
        Assert.NotEmpty(cells);
        Assert.All(cells, c => { Assert.True(poly.Contains(c.Site)); Assert.Equal(c.Site.X / 12, c.Tone); });
    }

    /// <summary>Facet directions follow rotation of an equivalent rectangular region.</summary>
    [Fact]
    public void AxisControlsFacetDirection()
    {
        var cells = FacetedHatch.Build(Box(), _ => .6, .5, 0);
        var rotated = FacetedHatch.Build(new Polygon(Box().Points.Select(p => p.Rotate(Math.PI/2))), _ => .6, .5, Math.PI/2);
        Assert.Equal(cells.Count, rotated.Count);
        for (int i = 0; i < cells.Count; i++)
        {
            Assert.Equal(0, cells[i].Site.Rotate(Math.PI/2).DistanceTo(rotated[i].Site), 8);
            Assert.Equal(Math.PI/2, rotated[i].Angle - cells[i].Angle, 8);
        }
        Assert.True(cells.Select(c => c.Angle).Distinct().Count() > 1);
    }

    /// <summary>Lighting samples determine hatch layers, and light paper stays empty.</summary>
    [Fact]
    public void ToneControlsLayers()
    {
        var poly = Box();
        var facet = new FacetedHatch.Facet(Vec2.Zero, poly, .1, 0);
        Assert.Empty(FacetedHatch.Lines(poly, facet, 1));
        var mid = FacetedHatch.Lines(poly, facet with { Tone = .4 }, 1);
        var dark = FacetedHatch.Lines(poly, facet with { Tone = .95 }, 1);
        Assert.NotEmpty(mid);
        Assert.True(dark.Count > mid.Count);
        Assert.All(mid, line => Assert.Equal(0, line[^1].Y - line[0].Y, 8));
    }

    /// <summary>Hatches never bridge a concave gap in the original foliage polygon.</summary>
    [Fact]
    public void HatchClipsToConcaveBoundary()
    {
        var poly = Concave();
        var facet = new FacetedHatch.Facet(new Vec2(2,2), Box(0,0,12,12), 1, 0);
        var lines = FacetedHatch.Lines(poly, facet, .8);
        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.Empty(Clip.Outside(line, poly)));
    }

    /// <summary>Only a substantial difference in tone creates a seam, and a shared edge is drawn once.</summary>
    [Fact]
    public void SeamsAreSelectiveAndUnique()
    {
        var poly = Box();
        var a = new FacetedHatch.Facet(new Vec2(-5,0), Box(-10,-8,0,8), .3, 0);
        var b = new FacetedHatch.Facet(new Vec2(5,0), Box(0,-8,10,8), .4, 0);
        Assert.Empty(FacetedHatch.Seams(poly, [a,b], 1));
        var line = Assert.Single(FacetedHatch.Seams(poly, [a,b with { Tone = .8 }], 1));
        Assert.Equal(16, PolyOps.Length(line), 8);
    }

    /// <summary>Even a shared facet edge across a concave crown is split at the real opening.</summary>
    [Fact]
    public void SeamClipsAtOpening()
    {
        var a = new FacetedHatch.Facet(new Vec2(2,2), Box(0,0,12,6), .3, 0);
        var b = new FacetedHatch.Facet(new Vec2(2,10), Box(0,6,12,12), .8, 0);
        var lines = FacetedHatch.Seams(Concave(), [a,b], 1);
        Assert.Equal(2, lines.Count);
        Assert.All(lines, line => Assert.Equal(4, PolyOps.Length(line), 8));
    }

    /// <summary>Facets and hatches remain subject to foreground occlusion through the original depth item.</summary>
    [Fact]
    public void ForegroundHidesRearFacet()
    {
        var rear = new DepthItem(0);
        rear.Add([new Vec2(-10,0), new Vec2(10,0)], StrokeKind.InternalOutline);
        var front = new DepthItem(1);
        front.Occluders.Add(Box(-2,-2,2,2));
        var drawing = new Drawing();
        drawing.Compose([front,rear]);
        Assert.Equal(2, drawing.Strokes.Count);
        Assert.All(drawing.Strokes, stroke => Assert.Equal(8, PolyOps.Length(stroke.Points), 8));
    }

    /// <summary>The new policy retains texture and user switches, and enables spatial contact without grouping.</summary>
    [Fact]
    public void AppearancePreservesControls()
    {
        var requested = new RenderOptions { DrawingStyle = DrawingStyle.FacetedSketch, TextureDensity = 1.4,
            Shading = false, Shadows = false, ShadowFills = false, Hatch = HatchStyle.Dashed, LostEdges = .7 };
        var actual = DrawingStyles.ResolveAppearance(requested);
        Assert.Equal(5, (int)actual.DrawingStyle);
        Assert.Equal(1.4, actual.TextureDensity);
        Assert.Equal(HatchStyle.Engraving, actual.Hatch);
        Assert.Equal(OutlineStyle.ContinuousSilhouette, actual.OutlineStyle);
        Assert.Equal(0, actual.LostEdges);
        Assert.False(actual.Shading || actual.Shadows || actual.ShadowFills);
        Assert.True(DrawingStyles.UsesContact(actual.DrawingStyle));
        Assert.False(DrawingStyles.GroupsFoliage(actual.DrawingStyle));
    }

    /// <summary>In unshaded rendering, exterior contour vertices are unchanged from the engraving style.</summary>
    [Fact]
    public void ExteriorSurvivesStyleChange()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Seed = "Quercolia ventosa", Type = ElementType.BroadleafTree, Variant = Variant.Round });
        var camera = Camera.For(ViewKind.Elevation, 31);
        var options = new RenderOptions { DrawingStyle = DrawingStyle.ArchitecturalEngraving, Shading = false, Shadows = false, ShowGround = false, Dimensions = false, TextureDensity = 0 };
        var a = SceneRenderer.Render(scene, camera, options);
        var b = SceneRenderer.Render(scene, camera, options with { DrawingStyle = DrawingStyle.FacetedSketch });
        var expected = a.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).SelectMany(s => s.Points).ToArray();
        Assert.NotEmpty(expected);
        Assert.Equal(expected, b.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).SelectMany(s => s.Points).ToArray());
    }

    /// <summary>New enum value survives preset and history serialization and export profiles.</summary>
    [Fact]
    public void StyleRoundTrips()
    {
        var config = new PlateConfiguration(new GenerationSettings { Seed = "Quercolia ventosa" }, ViewKind.Elevation, 31,
            new RenderOptions { DrawingStyle = DrawingStyle.FacetedSketch });
        var preset = PresetLibraryStore.Create("Facets", config);
        Assert.Equal(config.Options, Assert.Single(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([preset]))).Configuration.Options);
        string path = Path.Combine(Path.GetTempPath(), "flora-facets-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            PlateHistoryStore.Write(path, [config]);
            Assert.Equal(config.Options, Assert.Single(PlateHistoryStore.Read(path)).Options);
            foreach (var profile in Enum.GetValues<ExportProfile>())
                Assert.Equal(DrawingStyle.FacetedSketch, ExportProfiles.Resolve(config, profile).Configuration.Options.DrawingStyle);
        }
        finally { File.Delete(path); }
    }

    /// <summary>Shaded faceted drawing exports consistently for the same scene and view.</summary>
    [Fact]
    public void ExportsRepeatably()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Seed = "Quercolia ventosa", Type = ElementType.BroadleafTree, Variant = Variant.Round });
        var camera = Camera.For(ViewKind.Elevation, 31);
        var options = new RenderOptions { DrawingStyle = DrawingStyle.FacetedSketch, Dimensions = false, ShowGround = false };
        var a = SceneRenderer.Render(scene, camera, options);
        var b = SceneRenderer.Render(scene, camera, options);
        Assert.Contains(a.Strokes, s => s.Kind == StrokeKind.Hatch);
        Assert.Equal(SvgExporter.Export(a), SvgExporter.Export(b));
        Assert.Equal(DxfExporter.Export(a), DxfExporter.Export(b));
    }
}
