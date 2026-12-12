using System.Text;
using System.Text.Json.Nodes;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Verifies conservative post-visibility detail reduction and persisted manual level selection.</summary>
public sealed class DetailLevelTests
{
    /// <summary>Builds a plate containing every line category and optional fills.</summary>
    private static Plate Sample()
    {
        var strokes = new List<Stroke>
        {
            new([new Vec2(0,0), new Vec2(0,-20)], StrokeKind.Outline, BoundaryRole.Silhouette),
            new([new Vec2(1,0), new Vec2(1,-12)], StrokeKind.Outline),
            new([new Vec2(2,-4), new Vec2(2,-12)], StrokeKind.InternalOutline, BoundaryRole.Internal),
            new([new Vec2(3,-4), new Vec2(3,-12)], StrokeKind.InternalOutline),
            new([new Vec2(-2,0), new Vec2(12,0)], StrokeKind.Ground),
            new([new Vec2(5,-4), new Vec2(8,-4)], StrokeKind.Shadow),
            new([new Vec2(-2,-20), new Vec2(-2,0)], StrokeKind.Annotation),
        };
        for (int i = 0; i < 8; i++)
        {
            strokes.Add(new Stroke([new Vec2(i+2,-8), new Vec2(i+3,-9)], StrokeKind.Detail));
            strokes.Add(new Stroke([new Vec2(i+2,-6), new Vec2(i+3,-7)], StrokeKind.Hatch));
        }
        var poly = new Polygon([new Vec2(1,-1),new Vec2(2,-1),new Vec2(2,-2),new Vec2(1,-2)]);
        return new Plate(strokes, "sample", "", ViewKind.Elevation, [new PlateLabel(new Vec2(3,3), "2 m", 1)])
        { Fills = [new Fill(poly, FillKind.Shade), new Fill(poly, FillKind.Surface), ModulorFigure.Place(new BBox(0,-20,12,0), 1)] };
    }

    /// <summary>The default level must not alter a plate or allocate a replacement.</summary>
    [Fact]
    public void FullLevelIsIdentity()
    {
        var plate = Sample();
        Assert.Equal(DetailLevel.Illustrative, new RenderOptions().DetailLevel);
        Assert.Same(plate, DetailLevels.Apply(plate, DetailLevel.Illustrative));
    }

    /// <summary>Reduction masks are nested and retain the original stroke objects.</summary>
    [Fact]
    public void LevelsAreNestedSubsets()
    {
        var full = Sample();
        var low = DetailLevels.Apply(full, DetailLevel.Symbolic);
        var mid = DetailLevels.Apply(full, DetailLevel.Architectural);
        var high = DetailLevels.Apply(full, DetailLevel.Detailed);
        Assert.All(low.Strokes, s => Assert.Contains(s, mid.Strokes));
        Assert.All(mid.Strokes, s => Assert.Contains(s, high.Strokes));
        Assert.All(high.Strokes, s => Assert.Contains(s, full.Strokes));
        Assert.True(low.Strokes.Count < mid.Strokes.Count && mid.Strokes.Count < high.Strokes.Count && high.Strokes.Count < full.Strokes.Count);
    }

    /// <summary>Intermediate levels retain the intended ordinal quotas for each category.</summary>
    [Fact]
    public void IntermediateQuotasAreIndependent()
    {
        var plate = Sample();
        var a = DetailLevels.Apply(plate, DetailLevel.Architectural);
        var d = DetailLevels.Apply(plate, DetailLevel.Detailed);
        Assert.Equal(2, a.Strokes.Count(s => s.Kind == StrokeKind.Detail));
        Assert.Equal(4, a.Strokes.Count(s => s.Kind == StrokeKind.Hatch));
        Assert.Equal(4, d.Strokes.Count(s => s.Kind == StrokeKind.Detail));
        Assert.Equal(6, d.Strokes.Count(s => s.Kind == StrokeKind.Hatch));
        Assert.All(plate.Strokes.Where(s => s.Boundary != BoundaryRole.None), s => { Assert.Contains(s, a.Strokes); Assert.Contains(s, d.Strokes); });
    }

    /// <summary>Symbolic mode retains outer geometry, annotations, ground and the metric scale figure.</summary>
    [Fact]
    public void SymbolicPreservesStructuralReference()
    {
        var original = Sample();
        var plate = DetailLevels.Apply(original, DetailLevel.Symbolic);
        Assert.DoesNotContain(plate.Strokes, s => s.Kind is StrokeKind.Detail or StrokeKind.Hatch or StrokeKind.Shadow or StrokeKind.InternalOutline);
        Assert.Contains(plate.Strokes, s => s.Boundary == BoundaryRole.Silhouette);
        Assert.Contains(plate.Strokes, s => s.Kind == StrokeKind.Ground);
        Assert.Contains(plate.Strokes, s => s.Kind == StrokeKind.Annotation);
        Assert.Equal(original.Labels.ToArray(), plate.Labels.ToArray());
        Assert.Equal(original.Bounds, plate.Bounds);
        Assert.Equal(FillKind.ScaleFigure, Assert.Single(plate.Fills).Kind);
    }

    /// <summary>Diagrammatic axes and centre marks are not thinned even when represented as detail strokes.</summary>
    [Fact]
    public void ProtectedOverlaySurvives()
    {
        var plate = Sample();
        var overlays = plate.Strokes.Where(s => s.Kind == StrokeKind.Detail).ToArray();
        var reduced = DetailLevels.Apply(plate, DetailLevel.Symbolic, overlays);
        Assert.All(overlays, s => Assert.Contains(s, reduced.Strokes));
    }

    /// <summary>A plate consisting only of detail marks does not disappear in symbolic mode.</summary>
    [Fact]
    public void DetailOnlyPlateHasFallback()
    {
        var stroke = new Stroke([new Vec2(0,0),new Vec2(1,1)], StrokeKind.Detail);
        var plate = new Plate([stroke], "", "", ViewKind.Plan);
        Assert.Same(stroke, Assert.Single(DetailLevels.Apply(plate, DetailLevel.Symbolic).Strokes));
    }

    /// <summary>Real elevation retains identical classified silhouette vertices and measurement frame.</summary>
    [Fact]
    public void RealElevationRetainsSilhouette()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = ElementType.BroadleafTree, Seed = "Quercolia ventosa" });
        var camera = Camera.For(ViewKind.Elevation, 31);
        var options = new RenderOptions { Shading = false, Shadows = false, ShowScaleFigure = true, DrawingStyle = DrawingStyle.OrganicSketch };
        var full = SceneRenderer.Render(scene, camera, options);
        var reduced = SceneRenderer.Render(scene, camera, options with { DetailLevel = DetailLevel.Symbolic });
        var silhouette = full.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).SelectMany(s => s.Points).ToArray();
        Assert.NotEmpty(silhouette);
        Assert.Equal(silhouette, reduced.Strokes.Where(s => s.Boundary == BoundaryRole.Silhouette).SelectMany(s => s.Points).ToArray());
        Assert.Equal(full.Bounds, reduced.Bounds);
        Assert.Equal(full.Labels.ToArray(), reduced.Labels.ToArray());
        Assert.Equal(Assert.Single(full.Fills).Shape.Bounds, Assert.Single(reduced.Fills).Shape.Bounds);
    }

    /// <summary>Projected branch axes remain present when a plan convention and a reduced LOD are combined.</summary>
    [Fact]
    public void SkeletonConventionIsPreserved()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = ElementType.ConiferTree, Seed = "Quercolia ventosa" });
        var camera = Camera.For(ViewKind.Plan, 31);
        var options = new RenderOptions { PlanStyle = PlanStyle.BranchSkeleton, Dimensions = false };
        var full = SceneRenderer.Render(scene, camera, options);
        var low = SceneRenderer.Render(scene, camera, options with { DetailLevel = DetailLevel.Symbolic });
        Assert.NotEmpty(full.Strokes);
        Assert.Equal(full.Strokes.SelectMany(s => s.Points).ToArray(), low.Strokes.SelectMany(s => s.Points).ToArray());
    }

    /// <summary>Reduced sheet panels retain placement and captions of their full-level reference.</summary>
    [Fact]
    public void SheetKeepsPanelPlacement()
    {
        var scene = FloraFactory.Create(new GenerationSettings { Type = ElementType.Agave, Seed = "lod-sheet" });
        var camera = Camera.For(ViewKind.Sheet, 31);
        var options = new RenderOptions { Shading = false, Shadows = false, ShowScaleFigure = true };
        var full = SceneRenderer.Render(scene, camera, options);
        var low = SceneRenderer.Render(scene, camera, options with { DetailLevel = DetailLevel.Symbolic });
        Assert.Equal(full.Labels.Count, low.Labels.Count);
        for (int i = 0; i < full.Labels.Count; i++)
        {
            Assert.Equal(full.Labels[i].Text, low.Labels[i].Text);
            Assert.Equal(full.Labels[i].Position.X, low.Labels[i].Position.X, 8);
            Assert.Equal(full.Labels[i].Position.Y, low.Labels[i].Position.Y, 8);
        }
        Assert.Equal(full.Bounds.Width, low.Bounds.Width, 8);
        Assert.Equal(full.Bounds.Height, low.Bounds.Height, 8);
    }

    /// <summary>Manual detail levels survive preset and history round-trips and all export profile resolutions.</summary>
    [Fact]
    public void SavedLevelRoundTrips()
    {
        var config = new PlateConfiguration(new GenerationSettings { Seed = "lod" }, ViewKind.Sheet, 31,
            new RenderOptions { DetailLevel = DetailLevel.Architectural, PlanStyle = PlanStyle.Stippled, DrawingStyle = DrawingStyle.OrganicSketch });
        var preset = PresetLibraryStore.Create("LOD", config);
        Assert.Equal(config.Options, Assert.Single(PresetLibraryStore.Deserialize(PresetLibraryStore.Serialize([preset]))).Configuration.Options);
        string path = Path.Combine(Path.GetTempPath(), "flora-lod-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            PlateHistoryStore.Write(path, [config]);
            Assert.Equal(config.Options, Assert.Single(PlateHistoryStore.Read(path)).Options);
            foreach (var profile in Enum.GetValues<ExportProfile>())
                Assert.Equal(DetailLevel.Architectural, ExportProfiles.Resolve(config, profile).Configuration.Options.DetailLevel);
        }
        finally { File.Delete(path); }
    }

    /// <summary>Older version-one presets and histories without the optional level retain their original rendering.</summary>
    [Fact]
    public void MissingLevelDefaultsToOriginal()
    {
        var config = new PlateConfiguration(new GenerationSettings { Seed = "legacy" }, ViewKind.Plan, 0, new RenderOptions());
        var json = JsonNode.Parse(PresetLibraryStore.Serialize([PresetLibraryStore.Create("Legacy", config)]))!;
        json["Entries"]![0]!["Configuration"]!["Options"]!.AsObject().Remove("DetailLevel");
        Assert.Equal(DetailLevel.Illustrative, Assert.Single(PresetLibraryStore.Deserialize(Encoding.UTF8.GetBytes(json.ToJsonString()))).Configuration.Options.DetailLevel);
        string path = Path.Combine(Path.GetTempPath(), "flora-lod-legacy-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            PlateHistoryStore.Write(path, [config]);
            var history = JsonNode.Parse(File.ReadAllText(path))!;
            history["Entries"]![0]!["Options"]!.AsObject().Remove("DetailLevel");
            File.WriteAllText(path, history.ToJsonString());
            Assert.Equal(DetailLevel.Illustrative, Assert.Single(PlateHistoryStore.Read(path)).Options.DetailLevel);
        }
        finally { File.Delete(path); }
    }

    /// <summary>Undefined levels are rejected rather than silently interpreted as another level.</summary>
    [Fact]
    public void InvalidLevelRejected()
    {
        var invalid = (DetailLevel)999;
        Assert.Throws<ArgumentOutOfRangeException>(() => DetailLevels.Apply(Sample(), invalid));
        var config = new PlateConfiguration(new GenerationSettings { Seed = "invalid" }, ViewKind.Plan, 0, new RenderOptions { DetailLevel = invalid });
        Assert.Throws<InvalidDataException>(() => PlateHistoryStore.Validate(config));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExportProfiles.Resolve(config));
    }
}
