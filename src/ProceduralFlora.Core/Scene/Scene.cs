using ProceduralFlora.Processing;
using ProceduralFlora.Elements;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Scene;

/// <summary>A set of elements standing on the ground plane.</summary>
public sealed class FloraScene
{
    /// <summary>Ordered mutable scene elements in world coordinates; populate before rendering.</summary>
    public List<SceneElement> Elements { get; } = [];
    /// <summary>Display title assigned to the generated scene.</summary>
    public string Title { get; set; } = "";
    /// <summary>Descriptive subtitle associated with the generated scene.</summary>
    public string Subtitle { get; set; } = "";
    /// <summary>Seed used by scene-dependent procedural decorations.</summary>
    public string Seed { get; set; } = "";
}

/// <summary>Horizontal alignment of a text label relative to its baseline anchor.</summary>
public enum TextAnchor
{
    /// <summary>Places the beginning of the text at the baseline anchor.</summary>
    Start,
    /// <summary>Centres the text on the baseline anchor.</summary>
    Middle,
    /// <summary>Places the end of the text at the baseline anchor.</summary>
    End,
}

/// <summary>
/// A text on the plate. <see cref="Position"/> is the anchor point on the baseline, <see cref="Size"/> the cap
/// height in world units, <see cref="Rotation"/> in degrees clockwise on screen (-90 = reading bottom-up).
/// </summary>
/// <param name="Position">Baseline anchor in drawing coordinates.</param>
/// <param name="Text">Label content.</param>
/// <param name="Size">Nominal cap height in world units.</param>
/// <param name="Anchor">Horizontal alignment relative to the anchor.</param>
/// <param name="Rotation">Clockwise screen rotation in degrees.</param>
/// <param name="Italic">Whether the renderer requests italic text.</param>
public sealed record PlateLabel(Vec2 Position, string Text, double Size, TextAnchor Anchor = TextAnchor.Middle,
                                double Rotation = 0, bool Italic = false)
{
    /// <summary>Creates a copy of the label at a translated position.</summary>
    /// <param name="d">Screen-space translation.</param>
    /// <returns>Translated label.</returns>
    public PlateLabel Translate(Vec2 d) => this with { Position = Position + d };

    /// <summary>Estimates a label&#x27;s bounding box including its anchor and rotation.</summary>
    /// <returns>Approximate bounds in drawing units; not exact font metrics.</returns>
    public BBox ApproxBounds()
    {
        double w = Size * 0.62 * Text.Length, h = Size * 1.3;
        double x0 = Anchor switch { TextAnchor.Start => 0, TextAnchor.End => -w, _ => -w / 2 };
        var corners = new[] { new Vec2(x0, -h), new Vec2(x0 + w, -h), new Vec2(x0 + w, h * 0.3), new Vec2(x0, h * 0.3) };
        double a = Rotation * Math.PI / 180;
        return BBox.From(corners.Select(c => Position + c.Rotate(a)));
    }
}

/// <summary>Result of a rendering: flat list of 2D strokes (screen space, world units, y down) plus labels.</summary>
public sealed class Plate
{
    /// <summary>Constructs a flat drawing plate with labels and a fixed or computed frame.</summary>
    /// <param name="strokes">Projected vector strokes.</param>
    /// <param name="title">Plate title.</param>
    /// <param name="subtitle">Plate subtitle.</param>
    /// <param name="view">View represented by the plate.</param>
    /// <param name="labels">Optional text labels.</param>
    /// <param name="paperScale">Relative size factor used for annotations.</param>
    /// <param name="bounds">Optional nonempty fixed frame.</param>
    public Plate(List<Stroke> strokes, string title, string subtitle, ViewKind view,
                 List<PlateLabel>? labels = null, double paperScale = 1, BBox? bounds = null)
    {
        Strokes = strokes;
        Labels = labels ?? [];
        Title = title;
        Subtitle = subtitle;
        View = view;
        PaperScale = paperScale;
        if (bounds is { IsEmpty: false } fixedBounds)
        {
            _bounds = fixedBounds;
            return;
        }
        var b = BBox.Empty;
        foreach (var s in strokes) b = b.Union(s.Bounds);
        foreach (var l in Labels) b = b.Union(l.ApproxBounds());
        _bounds = b.IsEmpty ? new BBox(0, 0, 1, 1) : b;
    }

    /// <summary>Projected strokes in drawing order; do not mutate a published plate.</summary>
    public List<Stroke> Strokes { get; }
    /// <summary>Optional fills, painted in order under the strokes (paper-coloured surfaces and ink shadows).</summary>
    public List<Fill> Fills { get; init; } = [];
    /// <summary>Projected text annotations, independent of solid fills and strokes.</summary>
    public List<PlateLabel> Labels { get; }
    /// <summary>Title used by preview and export serializers.</summary>
    public string Title { get; }
    /// <summary>Secondary description below the title.</summary>
    public string Subtitle { get; }
    /// <summary>Projection or multi-view arrangement represented by this plate.</summary>
    public ViewKind View { get; }
    private readonly BBox _bounds;
    /// <summary>Fixed or computed stroke/label frame, expanded to include the optional scale figure.</summary>
    public BBox Bounds
    {
        get
        {
            var bounds = _bounds;
            foreach (var fill in Fills)
                if (fill.Kind == FillKind.ScaleFigure) bounds = bounds.Union(fill.Shape.Bounds);
            return bounds;
        }
    }
    /// <summary>Size factor of the scene (1 ≈ an 11 m tree); used to size texts and annotations.</summary>
    public double PaperScale { get; }

    /// <summary>World units per meter (1 unit = 10 cm).</summary>
    public const double UnitsPerMeter = 10;

    /// <summary>Translates strokes, fills and labels into a new plate.</summary>
    /// <param name="d">Screen-space translation.</param>
    /// <param name="preserveFrame">True to translate the reference frame instead of recomputing it from retained marks.</param>
    /// <returns>Translated plate with recomputed or translated reference bounds.</returns>
    public Plate Translate(Vec2 d, bool preserveFrame = false) => new(
        Strokes.Select(s => new Stroke(s.Points.Select(p => p + d).ToList(), s.Kind, s.Boundary)).ToList(),
        Title, Subtitle, View, Labels.Select(l => l.Translate(d)).ToList(), PaperScale,
        preserveFrame ? new BBox(Bounds.MinX + d.X, Bounds.MinY + d.Y, Bounds.MaxX + d.X, Bounds.MaxY + d.Y) : null)
    {
        Fills = Fills.Select(f => f with { Shape = f.Shape.Translate(d), Holes = f.Holes.Select(h => h.Translate(d)).ToArray() }).ToList(),
    };
}

/// <summary>Projects generated elements into a vector plate, resolving visibility and optional annotations.</summary>
public static class SceneRenderer
{
    /// <summary>Renders a scene. Sheet and growth-series views are assembled from several single views.</summary>
    /// <param name="scene">Generated scene.</param>
    /// <param name="camera">Requested camera and view kind.</param>
    /// <param name="options">Rendering and appearance settings.</param>
    /// <param name="frame">Optional fixed bounds for a single view.</param>
    /// <returns>Rendered vector plate.</returns>
    /// <param name="cancellationToken">Optional cooperative cancellation token.</param>
    public static Plate Render(FloraScene scene, Camera camera, RenderOptions options, BBox? frame = null,
        CancellationToken cancellationToken = default)
    {
        using var operation = WorkCancellation.Enter(cancellationToken);
        var plate = camera.Kind switch
        {
            ViewKind.Sheet => RenderSheet(scene, camera.AzimuthDeg, options),
            ViewKind.GrowthSeries => RenderSeries(scene, camera.AzimuthDeg, options),
            _ => RenderSingle(scene, camera, options, frame),
        };
        WorkCancellation.Check();
        return plate;
    }

    /// <summary>Estimates a paper annotation scale from the scene extent.</summary>
    /// <param name="scene">Scene whose dimensions are measured.</param>
    /// <returns>Dimensionless scale between 0.12 and 4.</returns>
    public static double PaperScaleOf(FloraScene scene)
    {
        double extent = 1;
        foreach (var e in scene.Elements)
        {
            WorkCancellation.Check();
            double horizontal = Math.Sqrt(e.Position.X * e.Position.X + e.Position.Z * e.Position.Z) + e.FootprintRadius;
            extent = Math.Max(extent, Math.Max(e.Height, horizontal * 2));
        }
        return Math.Clamp(extent / 110.0, 0.12, 4);
    }

    /// <summary>Projects scene elements, resolves occlusions and builds the single-view plate.</summary>
    /// <param name="scene">Generated scene.</param>
    /// <param name="camera">Orthographic camera.</param>
    /// <param name="options">Rendering options.</param>
    /// <param name="frame">Optional fixed bounds for consistent framing.</param>
    /// <returns>Vector plate including enabled annotations and fills.</returns>
    /// <param name="cancellationToken">Optional cooperative cancellation token.</param>
    public static Plate RenderSingle(FloraScene scene, Camera camera, RenderOptions options, BBox? frame = null, CancellationToken cancellationToken = default)
        => RenderSingleCore(scene, camera, options, frame, cancellationToken, null);

    /// <summary>Single-view pipeline shared by normal rendering and opt-in diagnostic capture.</summary>
    /// <param name="scene">Generated scene.</param>
    /// <param name="camera">Single orthographic view.</param>
    /// <param name="options">Requested render options, resolved by view policy inside this call.</param>
    /// <param name="frame">Optional fixed plate bounds.</param>
    /// <param name="cancellationToken">Cooperative cancellation token; default inherits the current operation.</param>
    /// <param name="diagnostics">Optional diagnostic observer.</param>
    /// <returns>Vector plate after occlusion, annotations and detail filtering.</returns>
    internal static Plate RenderSingleCore(FloraScene scene, Camera camera, RenderOptions options, BBox? frame,
        CancellationToken cancellationToken, DiagnosticCapture? diagnostics)
    {
        using var operation = WorkCancellation.Enter(cancellationToken);
        DetailLevels.Validate(options.DetailLevel);
        double requestedTexture = options.TextureDensity;
        bool requestedLocalDepth = options.LocalSurfaceDepth;
        options = PlanSymbols.Resolve(options, camera.Kind);
        bool independentPlan = camera.Kind == ViewKind.Plan && options.PlanStyle != PlanStyle.Inherit;
        // Paper-surface fills still use a global painter order. Never mix that order with local line visibility.
        options = options with { LocalSurfaceDepth = requestedLocalDepth && !options.ShadowFills && !independentPlan };
        var planOverlay = new List<Stroke>();
        var skeletonItems = new HashSet<DepthItem>();
        // pen-scale: keep hatch density constant on paper whatever the size of the scene
        double paperScale = PaperScaleOf(scene);
        options = options with { HatchSpacing = options.HatchSpacing * paperScale };
        // drafting convention: light from the upper left of this very view; plan shadows are kept short
        var groundLight = options.Light;
        if (options.Lighting == LightMode.Drafting)
        {
            options = options with { Light = RenderContext.DraftingLight(camera) };
            groundLight = camera.Kind == ViewKind.Plan ? RenderContext.DraftingLight(camera, 6) : options.Light;
        }
        double growth = Math.Clamp(options.Growth, 0.02, 1);

        ShadowCasters? casters = null;
        if (options.Shading)
        {
            casters = new ShadowCasters(options.Light, DrawingStyles.UsesContact(options.DrawingStyle));
            foreach (var e in scene.Elements) e.EmitCasters(casters, options);
            casters.Build();
        }
        var ctx = new RenderContext(camera, options) { Casters = casters, Diagnostics = diagnostics };
        diagnostics?.Begin(scene, camera, options, casters);
        var drawing = new Drawing();

        var items = new List<DepthItem>();
        foreach (var e in scene.Elements)
        {
            WorkCancellation.Check();
            int first = items.Count;
            bool woodySymbol = independentPlan && (e is ColonizationPlant || e is LayeredConifer);
            var elementContext = independentPlan && !woodySymbol
                ? new RenderContext(camera, options with { TextureDensity = requestedTexture }) { Diagnostics = diagnostics } : ctx;
            diagnostics?.BeginElement(e);
            e.Emit(elementContext, items);
            var elementItems = items.Skip(first).ToArray();
            var foliage = woodySymbol && options.PlanStyle == PlanStyle.Stippled
                ? elementItems.Where(it => it.FoliageBoundary is not null).Select(it => (Item: it, Polygon: it.FoliageBoundary!)).ToArray()
                : Array.Empty<(DepthItem Item, Polygon Polygon)>();
            FoliageOutlines.Resolve(elementItems, options.LocalSurfaceDepth);
            if (woodySymbol)
            {
                foreach (var it in elementItems) PlanSymbols.Filter(it, options.PlanStyle);
                foreach (var region in foliage)
                    region.Item.Strokes.AddRange(PlanSymbols.Stipples(region.Polygon, paperScale, requestedTexture));
                if (options.PlanStyle == PlanStyle.Stippled)
                    foreach (var it in elementItems)
                    foreach (var region in it.MaterialOccluders)
                    foreach (var fill in region.SurfaceFills())
                    foreach (var stroke in PlanSymbols.Stipples(fill.Shape,paperScale,requestedTexture))
                    foreach (var piece in region.ClipLine(stroke.Points,true))
                        it.Add(piece,StrokeKind.Detail);
                if (PlanSymbols.ShowsBranches(options.PlanStyle))
                {
                    var axes = e.PlanBranches(ctx);
                    planOverlay.AddRange(axes);
                    if (options.PlanStyle == PlanStyle.BranchSkeleton && axes.Count > 0)
                        foreach (var it in elementItems) skeletonItems.Add(it);
                }
                var centre = ctx.Project(e.Position);
                double k = Math.Max(0.12, paperScale * 0.8);
                planOverlay.Add(new Stroke([centre - new Vec2(k, 0), centre + new Vec2(k, 0)], StrokeKind.Detail));
                planOverlay.Add(new Stroke([centre - new Vec2(0, k), centre + new Vec2(0, k)], StrokeKind.Detail));
            }
            diagnostics?.Identify(first, elementItems);
            // elements without a growth model are simply scaled around their base
            if (growth < 0.999 && !e.SupportsGrowth)
            {
                var pivot = ctx.Project(e.Position);
                double k = Math.Pow(growth, 0.85);
                double? depthPivot = options.LocalSurfaceDepth && elementItems.Any(it => it.SurfaceDepth.HasValue)
                    ? ctx.Depth(e.Position) : null;
                for (int i = first; i < items.Count; i++)
                {
                    bool omit = skeletonItems.Remove(items[i]);
                    items[i] = Scale(items[i], pivot, k, depthPivot);
                    if (omit) skeletonItems.Add(items[i]);
                }
            }
        }

        // nothing is drawn below the ground line in elevation
        if (camera.Kind == ViewKind.Elevation)
        {
            const double big = 1e5;
            var below = new Polygon([new Vec2(-big, 0.02), new Vec2(big, 0.02), new Vec2(big, big), new Vec2(-big, big)]);
            foreach (var it in items) it.OccludeOwn(below);
        }

        var content = BBox.Empty;
        foreach (var it in items)
        {
            WorkCancellation.Check();
            if (it.Decoration) continue;
            foreach (var s in it.Strokes) content = content.Union(s.Bounds);
        }

        // cast shadows, drawn first so that everything else hides them
        if (options.Shadows && camera.Toward.Y > 0.2)
        {
            var polys = new List<Polygon>();
            foreach (var e in scene.Elements) e.EmitShadows(groundLight, polys, options);
            // STANDARD plates hatch plan shadows with horizontal lines
            double? angle = options.Hatch == HatchStyle.Dashed ? 0 : null;
            drawing.AddRange(ShadowHatcher.Hatch(polys, camera, options.HatchSpacing * (angle is null ? 1.5 : 1.25), angle));
            if (options.ShadowFills)
                foreach (var pg in polys) drawing.Fills.Add(new Fill(ProjectShadow(pg, camera), FillKind.CastShadow));
        }

        Fill? figure = options.ShowScaleFigure && camera.Kind == ViewKind.Elevation && !content.IsEmpty
            ? ModulorFigure.Place(content, paperScale) : null;

        if (options.ShowGround && camera.Kind == ViewKind.Elevation && !content.IsEmpty)
        {
            var groundBox = frame is { IsEmpty: false } f ? content.Union(new BBox(f.MinX, content.MinY, f.MaxX, content.MaxY)) : content;
            var ground = Ground.Elevation(groundBox, Rng.FromString(scene.Seed + "/ground"), paperScale);
            if (figure is not null)
            {
                // Extend only the baseline when needed, leaving the seeded ground texture unchanged.
                var end = ground[0].Points[^1];
                double right = figure.Shape.Bounds.MaxX + 2 * paperScale;
                if (end.X < right) ground.Add(new Stroke([end, new Vec2(right, 0)], StrokeKind.Ground));
                // Remove grass marks crossing the figure so the silhouette and its holes stay clear.
                ground.RemoveAll(s => s.Kind == StrokeKind.Detail &&
                    BoundaryGeometry.Intersects(s.Bounds, figure.Shape.Bounds));
            }
            drawing.AddRange(ground);
        }

        var composedItems = (skeletonItems.Count == 0 ? items : items.Where(it => !skeletonItems.Contains(it))).ToArray();
        bool materialRegions = composedItems.Any(it => it.MaterialOccluders.Count > 0);
        bool localActive = options.LocalSurfaceDepth && !materialRegions && composedItems.Any(it => it.SurfaceDepth.HasValue);
        diagnostics?.DepthMode(requestedLocalDepth, localActive, !requestedLocalDepth ? "Disabled" :
            options.ShadowFills ? "Solid fills" : independentPlan ? "Independent plan convention" :
            materialRegions ? "Catalog multi-ring scalar depth" : localActive ? "Local caps" : "No supported profiles");
        diagnostics?.BeforeCompose(items, skeletonItems, drawing.Strokes);
        if (localActive)
            drawing.ComposeLocalDepth(composedItems, diagnostics is null ? null : diagnostics.RecordOcclusion);
        else drawing.Compose(composedItems, options.ShadowFills, diagnostics is null ? null : diagnostics.RecordOcclusion);
        diagnostics?.AfterCompose(drawing.Strokes);
        drawing.Cleanup(0.03 * paperScale, 0.08 * paperScale);
        drawing.AddRange(planOverlay);

        var labels = new List<PlateLabel>();
        if (options.Dimensions && !content.IsEmpty && camera.Kind is ViewKind.Elevation or ViewKind.Plan)
        {
            // in plan the dimensions must clear the cast shadow too
            var (strokes, texts) = camera.Kind == ViewKind.Elevation
                ? Annotations.Elevation(content, paperScale)
                : Annotations.Plan(content, content.Union(drawing.Bounds), paperScale, camera.AzimuthDeg);
            drawing.AddRange(strokes);
            labels.AddRange(texts);
        }
        if (figure is not null) drawing.Fills.Add(figure);
        // Apply pen hierarchy only after geometric visibility and cleanup have been resolved.
        if (options.DrawingStyle != DrawingStyle.BotanicalDetailed)
            for (int i = 0; i < drawing.Strokes.Count; i++)
            {
                WorkCancellation.Check();
                drawing.Strokes[i] = DrawingStyles.StyleStroke(options.DrawingStyle, drawing.Strokes[i]);
            }
        WorkCancellation.Check();
        var plate = new Plate(drawing.Strokes, scene.Title, scene.Subtitle, camera.Kind, labels, paperScale, frame) { Fills = drawing.Fills };
        var result = DetailLevels.Apply(plate, options.DetailLevel, planOverlay);
        diagnostics?.Finish(result);
        return result;
    }

    /// <summary>Projects an XZ ground-plane shadow polygon into camera coordinates.</summary>
    /// <param name="ground">Ground-plane polygon whose second coordinate represents world Z.</param>
    /// <param name="camera">Camera defining the drawing projection.</param>
    /// <returns>Projected polygon at world Y = 0.</returns>
    private static Polygon ProjectShadow(Polygon ground, Camera camera) =>
        new(ground.Points.Select(g => camera.Project(new Vec3(g.X, 0, g.Y))));

    /// <summary>Scales a resolved depth item in the drawing plane about a pivot.</summary>
    /// <param name="item">Depth item with resolved foliage boundaries.</param>
    /// <param name="pivot">Fixed drawing-space point.</param>
    /// <param name="k">Uniform scale factor.</param>
    /// <returns>New depth item with transformed occluders, strokes and fills.</returns>
    /// <remarks>Preserves legacy depth, decoration flag and stroke roles; registered local caps scale with their projected polygon. Deferred foliage metadata is not copied; resolve boundaries first.</remarks>
    /// <param name="depthPivot">Optional base depth for scaling local visibility coordinates; null retains the legacy scalar.</param>
    private static DepthItem Scale(DepthItem item, Vec2 pivot, double k, double? depthPivot)
    {
        var scaled = new DepthItem(depthPivot is double d ? d + (item.Depth - d) * k : item.Depth) { Decoration = item.Decoration };
        if (depthPivot is double dp && item.SurfaceDepth is { } profile)
            scaled.SurfaceDepth = profile.Scale(pivot, dp, k);
        foreach (var o in item.Occluders) scaled.Occluders.Add(new Polygon(o.Points.Select(p => pivot + (p - pivot) * k)));
        foreach (var region in item.MaterialOccluders) scaled.MaterialOccluders.Add(new MaterialRegion(region.Rings.Select(o => new Polygon(o.Points.Select(p => pivot + (p-pivot)*k)))));
        foreach (var s in item.Strokes) scaled.Strokes.Add(new Stroke(s.Points.Select(p => pivot + (p - pivot) * k).ToList(), s.Kind, s.Boundary));
        foreach (var f in item.Fills) scaled.Fills.Add(new Polygon(f.Points.Select(p => pivot + (p - pivot) * k)));
        return scaled;
    }

    /// <summary>
    /// The classic architectural tree sheet: elevation and plan, each with its caption. Side by side (plan
    /// vertically centred), or stacked as in the STANDARD plates: plan under the elevation, on the same vertical axis.
    /// </summary>
    /// <param name="scene">Generated scene.</param>
    /// <param name="azimuth">Camera azimuth in degrees.</param>
    /// <param name="options">Rendering and sheet layout options.</param>
    /// <returns>Combined vector plate.</returns>
    /// <param name="cancellationToken">Optional cooperative cancellation token.</param>
    public static Plate RenderSheet(FloraScene scene, double azimuth, RenderOptions options, CancellationToken cancellationToken = default)
    {
        using var operation = WorkCancellation.Enter(cancellationToken);
        var elevation = RenderSingle(scene, Camera.For(ViewKind.Elevation, azimuth), options);
        var plan = RenderSingle(scene, Camera.For(ViewKind.Plan, azimuth), options);
        double p = elevation.PaperScale;
        double gap = 18 * p;
        var eb = elevation.Bounds;
        var pb = plan.Bounds;
        bool stacked = options.Layout == SheetLayout.Stacked;
        var shift = stacked
            ? new Vec2(0, eb.MaxY + gap - pb.MinY)                       // same x: plan and elevation correspond
            : new Vec2(eb.MaxX + gap - pb.MinX, eb.Center.Y - pb.Center.Y);
        bool reduced = options.DetailLevel != DetailLevel.Illustrative;
        var planMoved = plan.Translate(shift, preserveFrame: reduced);
        var strokes = new List<Stroke>(elevation.Strokes);
        strokes.AddRange(planMoved.Strokes);
        var fills = new List<Fill>(elevation.Fills);
        fills.AddRange(planMoved.Fills);
        var labels = new List<PlateLabel>(elevation.Labels);
        labels.AddRange(planMoved.Labels);
        if (options.Dimensions || !stacked)
        {
            if (stacked)
            {
                double ex = eb.MaxX + 4 * p;
                labels.Add(new PlateLabel(new Vec2(ex, eb.MaxY - 2 * p), "ELEVATION", 1.9 * p, TextAnchor.Start));
                labels.Add(new PlateLabel(new Vec2(ex, planMoved.Bounds.MaxY - 2 * p), "PLAN", 1.9 * p, TextAnchor.Start));
            }
            else
            {
                double captionY = Math.Max(eb.MaxY, planMoved.Bounds.MaxY) + 6 * p;
                labels.Add(new PlateLabel(new Vec2(eb.Center.X, captionY), "ELEVATION", 1.9 * p));
                labels.Add(new PlateLabel(new Vec2(planMoved.Bounds.Center.X, captionY), "PLAN", 1.9 * p));
            }
        }
        WorkCancellation.Check();
        BBox? sheetFrame = null;
        if (reduced)
        {
            var bounds = eb.Union(planMoved.Bounds);
            foreach (var label in labels) bounds = bounds.Union(label.ApproxBounds());
            sheetFrame = bounds;
        }
        return new Plate(strokes, scene.Title, scene.Subtitle, ViewKind.Sheet, labels, p, sheetFrame) { Fills = fills };
    }

    /// <summary>The same plant at several stages of growth, standing on one ground line, with heights.</summary>
    /// <param name="scene">Generated adult scene.</param>
    /// <param name="azimuth">Camera azimuth in degrees.</param>
    /// <param name="options">Rendering options.</param>
    /// <returns>Combined growth-series plate.</returns>
    /// <param name="cancellationToken">Optional cooperative cancellation token.</param>
    public static Plate RenderSeries(FloraScene scene, double azimuth, RenderOptions options, CancellationToken cancellationToken = default)
    {
        using var operation = WorkCancellation.Enter(cancellationToken);
        int n = Math.Clamp(options.SeriesStages, 2, 8);
        var camera = Camera.For(ViewKind.Elevation, azimuth);
        var stageOptions = options with { Dimensions = false, ShowGround = false, ShowScaleFigure = false };
        var plates = new Plate[n];
        var token = WorkCancellation.Token;
        Parallel.For(0, n, new ParallelOptions { CancellationToken = token, MaxDegreeOfParallelism = Math.Min(2, Environment.ProcessorCount) }, i =>
        {
            double g = (i + 1.0) / n;
            plates[i] = RenderSingle(scene, camera, stageOptions with { Growth = g }, cancellationToken: token);
        });
        double p = plates[^1].PaperScale;
        double gap = 10 * p;
        var strokes = new List<Stroke>();
        var fills = new List<Fill>();
        var labels = new List<PlateLabel>();
        double x = 0;
        bool reduced = options.DetailLevel != DetailLevel.Illustrative;
        var reference = BBox.Empty;
        string[] roman = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII"];
        for (int i = 0; i < n; i++)
        {
            WorkCancellation.Check();
            var b = plates[i].Bounds;
            var moved = plates[i].Translate(new Vec2(x - b.MinX, 0), preserveFrame: reduced);
            if (reduced) reference = reference.Union(moved.Bounds);
            strokes.AddRange(moved.Strokes);
            fills.AddRange(moved.Fills);
            double height = -moved.Bounds.MinY / Plate.UnitsPerMeter;
            double cx = moved.Bounds.Center.X;
            labels.Add(new PlateLabel(new Vec2(cx, 10 * p), roman[i], 3.2 * p, Italic: true));
            labels.Add(new PlateLabel(new Vec2(cx, 15 * p), height.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m", 2.4 * p));
            x += b.Width + gap;
        }
        var all = reference;
        foreach (var s in strokes) all = all.Union(s.Bounds);
        if (options.ShowGround && !all.IsEmpty)
            strokes.InsertRange(0, Ground.Elevation(all, Rng.FromString(scene.Seed + "/ground"), p));
        if (options.Dimensions && !all.IsEmpty)
        {
            var (bar, barLabels) = Annotations.ScaleBar(new Vec2(all.MinX, 20 * p), all.Width, p * 1.4);
            strokes.AddRange(bar);
            labels.AddRange(barLabels);
        }
        WorkCancellation.Check();
        BBox? seriesFrame = null;
        if (reduced)
        {
            var bounds = all;
            foreach (var stroke in strokes) bounds = bounds.Union(stroke.Bounds);
            foreach (var label in labels) bounds = bounds.Union(label.ApproxBounds());
            seriesFrame = bounds;
        }
        return new Plate(strokes, scene.Title, scene.Subtitle, ViewKind.GrowthSeries, labels, p, seriesFrame) { Fills = fills };
    }
}
