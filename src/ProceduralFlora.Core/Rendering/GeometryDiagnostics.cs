using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Rendering;

/// <summary>Opt-in single-view diagnostics from the actual rendering pipeline. No persistent or global state.</summary>
public static class GeometryDiagnostics
{
    /// <summary>Renders once and captures intermediate geometry, composition events and the final plate.</summary>
    /// <param name="scene">Generated scene to inspect.</param>
    /// <param name="camera">Elevation, plan or axonometric camera; composite views are not supported.</param>
    /// <param name="options">Requested drawing settings.</param>
    /// <param name="cancellationToken">Cooperative cancellation token.</param>
    /// <returns>Normal plate and independent JSON/HTML diagnostic documents.</returns>
    public static (Plate Plate, string Json, string Html) Inspect(FloraScene scene, Camera camera, RenderOptions options,
        CancellationToken cancellationToken = default)
    {
        using var operation = WorkCancellation.Enter(cancellationToken);
        if (camera.Kind is not (ViewKind.Elevation or ViewKind.Plan or ViewKind.Axonometric))
            throw new ArgumentException("Diagnostics require one orthographic view.", nameof(camera));
        var capture = new DiagnosticCapture();
        var plate = SceneRenderer.RenderSingleCore(scene, camera, options, null, cancellationToken, capture);
        var json = capture.Json();
        var html = capture.Html(plate);
        WorkCancellation.Check();
        return (plate, json, html);
    }
}

/// <summary>Render-local collector. Copies coordinates into plain arrays; never mutates render geometry.</summary>
internal sealed class DiagnosticCapture
{
    private const int MaxVertices = 1_000_000;
    private const int MaxRecords = 50_000;
    private int _vertices, _records, _element = -1;
    private Camera _camera = null!;
    private string _seed = "", _style = "", _plan = "", _lod = "";
    private double _growth;
    private double[] _light = [], _toward = [];
    private bool _shading, _contact, _localRequested, _localActive;
    private string _localReason = "Disabled";
    private long _renderMilliseconds;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly List<ElementData> _elements = [];
    private readonly List<AxisData> _axes = [];
    private readonly List<MassData> _masses = [];
    private readonly List<CasterData> _casters = [];
    private readonly List<ItemData> _items = [];
    private readonly List<OcclusionData> _events = [];
    private readonly Dictionary<DepthItem, int> _ids = [];
    private readonly Dictionary<DepthItem, int> _massIds = [];
    private readonly Dictionary<int, int> _massByItemIndex = [];
    private readonly Dictionary<int, int> _elementByItemIndex = [];
    private StrokeData[] _background = [], _composed = [], _final = [];
    private FillData[] _finalFills = [];

    /// <summary>Element identity in generator order and base position in world units.</summary>
    private sealed record ElementData(int Id, string Category, string Generator, double[] Position);
    /// <summary>Copied world-space axis, projected points and optional aligned radius samples.</summary>
    private sealed record AxisData(string Id, string? Parent, int Element, double[][] World, double[][] Projected, double[] Radii);
    /// <summary>Original projected foliage region and optional grouping proxy radius.</summary>
    private sealed record MassData(int Id, int Element, double[] WorldCenter, double? GroupingRadius, double[][] Polygon);
    /// <summary>Registered light occluder in world and camera coordinates.</summary>
    private sealed record CasterData(int Id, int Owner, double[] A, double[] B, double Radius, double Density, double[][] Projected);
    /// <summary>Independent polyline coordinates and semantic classifications.</summary>
    private sealed record StrokeData(string Kind, string Boundary, double[][] Points);
    /// <summary>Copied fill rings including optional holes, preserving painter order.</summary>
    private sealed record FillData(string Kind, double[][] Shape, double[][][] Holes);
    /// <summary>Actual compositor input with scene-local emission and paint-order identifiers.</summary>
    private sealed record ItemData(int Id, int Element, int? Mass, double Depth, int? PaintOrder, bool Decoration,
        double[][][] Occluders, StrokeData[] Strokes, double[][][] SolidShadows, CapData? LocalCap)
    {
        /// <summary>Copied multi-ring material regions; null when the item has none.</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public double[][][][]? MaterialRegions { get; init; }
    }
    /// <summary>Local camera-depth cap parameters in drawing units; sufficient to reproduce local depth samples.</summary>
    private sealed record CapData(double[] Center, double[] UnitX, double[] UnitY, double BaseDepth, double Thickness);

    /// <summary>Records the requested and actual compositor modes, including fallback reason.</summary>
    /// <param name="requested">Whether the caller requested local depth.</param>
    /// <param name="active">Whether local depth is actually used.</param>
    /// <param name="reason">Reason for the effective mode or fallback.</param>
    internal void DepthMode(bool requested, bool active, string reason)
    { _localRequested = requested; _localActive = active; _localReason = reason; }
    /// <summary>Measured change in previously composed ink when an item occludes it.</summary>
    private sealed record OcclusionData(int Item, int Before, int After, double LengthBefore, double LengthAfter, double RemovedLength);

    /// <summary>Records effective camera and light settings plus the actual registered shadow proxies.</summary>
    /// <param name="scene">Generated scene.</param>
    /// <param name="camera">Current single-view camera.</param>
    /// <param name="options">Effective rendering options.</param>
    /// <param name="casters">Optional scene shadow registry.</param>
    internal void Begin(FloraScene scene, Camera camera, RenderOptions options, ShadowCasters? casters)
    {
        _seed = scene.Seed; _camera = camera; _style = options.DrawingStyle.ToString();
        _plan = options.PlanStyle.ToString(); _lod = options.DetailLevel.ToString(); _growth = Math.Clamp(options.Growth, 0.02, 1);
        _light = V(options.Light); _toward = V(camera.Toward); _shading = options.Shading;
        _contact = options.Shading && DrawingStyles.UsesContact(options.DrawingStyle);
        casters?.Capture(this);
    }

    /// <summary>Starts the next element in generator order, providing stable scene-local IDs.</summary>
    /// <param name="element">Element about to emit geometry.</param>
    internal void BeginElement(SceneElement element)
    {
        Reserve(1); _element++;
        _elements.Add(new(_element, element.Category, element.GetType().Name, V(element.Position)));
    }

    /// <summary>Copies a generated world-space axis and any available per-vertex radii.</summary>
    /// <param name="id">Axis identifier within the element.</param>
    /// <param name="parent">Optional parent axis identifier.</param>
    /// <param name="points">World-space axis samples before the optional uniform scaling.</param>
    /// <param name="radii">Radius samples in world units.</param>
    /// <param name="pivot">World-space scaling pivot.</param>
    /// <param name="scale">Uniform scale applied to coordinates and radii.</param>
    internal void Axis(string id, string? parent, IReadOnlyList<Vec3> points, IReadOnlyList<double> radii, Vec3 pivot, double scale)
    {
        Reserve(points.Count * 2 + radii.Count);
        var world = points.Select(p => pivot + (p - pivot) * scale).ToArray();
        _axes.Add(new($"{_element}/{id}", parent is null ? null : $"{_element}/{parent}", _element,
            world.Select(V).ToArray(), world.Select(p => V(_camera.Project(p))).ToArray(), radii.Select(r => r * scale).ToArray()));
    }

    /// <summary>Copies a foliage boundary and its actual centre; grouping radius is null when no such proxy is used.</summary>
    /// <param name="item">Emitted depth item associated with the mass.</param>
    /// <param name="polygon">Projected boundary before uniform scaling.</param>
    /// <param name="center">World-space centre before uniform scaling.</param>
    /// <param name="radius">Optional grouping proxy radius in world units.</param>
    /// <param name="pivot">World-space scaling pivot.</param>
    /// <param name="scale">Uniform scale factor.</param>
    internal void Mass(DepthItem item, Polygon polygon, Vec3 center, double? radius, Vec3 pivot, double scale)
    {
        Reserve(polygon.Count + 1);
        var origin = _camera.Project(pivot);
        int id = _masses.Count;
        _massIds.Add(item, id);
        _masses.Add(new(id, _element, V(pivot + (center - pivot) * scale), radius * scale,
            polygon.Points.Select(p => V(origin + (p - origin) * scale)).ToArray()));
    }

    /// <summary>Copies a registered spherical or capsular shadow proxy; these are not exact surfaces.</summary>
    /// <param name="owner">Registered caster owner index.</param>
    /// <param name="a">First world-space endpoint.</param>
    /// <param name="b">Second endpoint, equal to a for a sphere.</param>
    /// <param name="radius">Proxy radius in world units.</param>
    /// <param name="density">Registered attenuation factor.</param>
    internal void Caster(int owner, Vec3 a, Vec3 b, double radius, double density)
    {
        Reserve(4);
        _casters.Add(new(_casters.Count, owner, V(a), V(b), radius, density, [V(_camera.Project(a)), V(_camera.Project(b))]));
    }

    /// <summary>Associates emission indices before any uniform growth scaling replaces depth items.</summary>
    /// <param name="first">First global emission index for this element.</param>
    /// <param name="items">Depth items emitted by this element.</param>
    internal void Identify(int first, IReadOnlyList<DepthItem> items)
    {
        for (int i = 0; i < items.Count; i++)
        {
            WorkCancellation.Check();
            _elementByItemIndex.Add(first + i, _element);
            if (_massIds.TryGetValue(items[i], out int mass)) _massByItemIndex.Add(first + i, mass);
        }
        _massIds.Clear();
    }

    /// <summary>Copies the actual input of the global compositor after local clipping and plan filtering.</summary>
    /// <param name="items">All emitted depth items.</param>
    /// <param name="omitted">Items excluded from the compositor by view policy.</param>
    /// <param name="background">Existing background strokes.</param>
    internal void BeforeCompose(List<DepthItem> items, HashSet<DepthItem> omitted, List<Stroke> background)
    {
        _background = Copy(background);
        var order = items.Where(i => !omitted.Contains(i)).OrderBy(i => i.Depth)
            .Select((item, index) => (item, index)).ToDictionary(x => x.item, x => x.index);
        for (int i = 0; i < items.Count; i++)
        {
            WorkCancellation.Check(); Reserve(0);
            var item = items[i]; _ids.Add(item, i);
            _items.Add(new(i, _elementByItemIndex.GetValueOrDefault(i, -1),
                _massByItemIndex.TryGetValue(i, out int m) ? m : null, item.Depth,
                order.TryGetValue(item, out int o) ? o : null, item.Decoration,
                item.Occluders.Select(Copy).ToArray(), Copy(item.Strokes), item.Fills.Select(Copy).ToArray(),
                item.SurfaceDepth is { } p ? new CapData([p.Center.X,p.Center.Y], [p.UnitX.X,p.UnitX.Y],
                    [p.UnitY.X,p.UnitY.Y],p.BaseDepth,p.Thickness) : null)
            { MaterialRegions = item.MaterialOccluders.Count == 0 ? null : item.MaterialOccluders.Select(r=>r.Rings.Select(Copy).ToArray()).ToArray() });
        }
    }

    /// <summary>Records observed change in previously composed ink, before appending the current item.</summary>
    /// <param name="item">Item identified in the compositor snapshot.</param>
    /// <param name="before">Stroke count before clipping.</param>
    /// <param name="lengthBefore">Stroke length before clipping in drawing units.</param>
    /// <param name="after">Stroke count after clipping.</param>
    /// <param name="lengthAfter">Stroke length after clipping in drawing units.</param>
    internal void RecordOcclusion(DepthItem item, int before, double lengthBefore, int after, double lengthAfter)
    {
        Reserve(0);
        _events.Add(new(_ids[item], before, after, lengthBefore, lengthAfter, Math.Max(0, lengthBefore - lengthAfter)));
    }

    /// <summary>Copies global composition output before cleanup, annotations, plan overlays and LOD.</summary>
    /// <param name="strokes">Composed vector strokes.</param>
    internal void AfterCompose(List<Stroke> strokes) => _composed = Copy(strokes);

    /// <summary>Copies the final linework and fills, and records elapsed diagnostic render time.</summary>
    /// <param name="plate">Final rendered plate.</param>
    internal void Finish(Plate plate)
    {
        _final = Copy(plate.Strokes);
        _finalFills = plate.Fills.Select(f => new FillData(f.Kind.ToString(), Copy(f.Shape), f.Holes.Select(Copy).ToArray())).ToArray();
        _clock.Stop(); _renderMilliseconds = _clock.ElapsedMilliseconds;
    }

    /// <summary>Serializes a versioned snapshot with explicit numeric coordinate arrays and no live object references.</summary>
    internal string Json() => JsonSerializer.Serialize(new
    {
        SchemaVersion = 1, UnitsPerMeter = Plate.UnitsPerMeter, Seed = _seed,
        View = _camera.Kind.ToString(), _camera.AzimuthDeg, _camera.ElevationDeg,
        CameraToward = _toward, CameraRight = V(_camera.Right), CameraUp = V(_camera.Up), LightTravelDirection = _light, DrawingStyle = _style, PlanStyle = _plan,
        DetailLevel = _lod, Growth = _growth, ShadingEnabled = _shading, ContactEnabled = _contact,
        LocalDepthRequested = _localRequested, LocalDepthActive = _localActive, LocalDepthReason = _localReason,
        OcclusionMetric = _localActive ? "Per source item" : "Previously composed ink",
        Elements = _elements, Axes = _axes, FoliageMasses = _masses, ShadowCasters = _casters,
        DepthItems = _items, Background = _background, OcclusionEvents = _events,
        ComposedStrokes = _composed, FinalStrokes = _final, FinalFills = _finalFills, FinalFillCount = _finalFills.Length,
        DiagnosticRenderMilliseconds = _renderMilliseconds
    });

    /// <summary>Produces a self-contained offline report with aligned vector panels and the normal final SVG.</summary>
    /// <param name="plate">Final rendered plate used for reference and export.</param>
    /// <returns>Standalone HTML with diagnostic vector panels.</returns>
    internal string Html(Plate plate)
    {
        var b = plate.Bounds;
        foreach (var item in _items)
        {
            foreach (var poly in item.Occluders) b = b.Union(BBox.From(poly.Select(P)));
            if(item.MaterialRegions is { } regions) foreach(var region in regions) foreach(var ring in region) b=b.Union(BBox.From(ring.Select(P)));
        }
        foreach (var axis in _axes) b = b.Union(BBox.From(axis.Projected.Select(P)));
        foreach (var mass in _masses) b = b.Union(BBox.From(mass.Polygon.Select(P)));
        foreach (var fill in plate.Fills) b = b.Union(fill.Shape.Bounds);
        foreach (var caster in _casters)
            foreach (var point in caster.Projected.Select(P))
                b = b.Union(new BBox(point.X-caster.Radius, point.Y-caster.Radius, point.X+caster.Radius, point.Y+caster.Radius));
        double margin = Math.Max(1, Math.Max(b.Width,b.Height)*0.04);
        string frame = $"{F(b.MinX-margin)} {F(b.MinY-margin)} {F(b.Width+2*margin)} {F(b.Height+2*margin)}";
        double pen = Math.Max(b.Width,b.Height)/500;
        var h = new StringBuilder("<!doctype html><html lang='en'><meta charset='utf-8'><title>ProceduralFlora diagnostics</title><style>body{font:15px system-ui;background:#f4f3ef;color:#242b28;margin:24px}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(320px,1fr));gap:16px}section{background:white;border:1px solid #d5dad6;padding:14px;border-radius:8px}svg,img{width:100%;height:420px;object-fit:contain;background:#f6f2e8}table{border-collapse:collapse;width:100%;font-size:13px}td,th{padding:5px;border-bottom:1px solid #ddd;text-align:right}th:first-child,td:first-child{text-align:left}h2{font-size:18px}small{color:#58625b}</style><h1>Geometry Diagnostics · R32</h1>");
        h.Append($"<p>{WebUtility.HtmlEncode(_seed)} · {_camera.Kind} · {F(_camera.AzimuthDeg)}° · {_style} / {_plan} / {_lod} · growth {F(_growth)}. World units: 10/m. Camera depth increases toward viewer; light travel direction is separate.</p><p>{_elements.Count} elements · {_axes.Count} axes · {_masses.Count} foliage regions · {_casters.Count} registered casters · {_items.Count} depth items · {_events.Count} composition events · {_composed.Length} composed / {_final.Length} final strokes.</p>");
        h.Append($"<p>Local surface depth requested: {_localRequested}; active: {_localActive}; reason: {WebUtility.HtmlEncode(_localReason)}. {(_localActive ? "Occlusion events measure each source item before and after all candidate occluders (background excluded)." : "Occlusion events measure previously composed ink.")}</p><main>");
        void Open(string title, string note) => h.Append($"<section><h2>{title}</h2><small>{note}</small><svg xmlns='http://www.w3.org/2000/svg' viewBox='{frame}' stroke-linecap='round' stroke-linejoin='round'>");
        void Close() => h.Append("</svg></section>");
        void Line(double[][] points, string color, double width, bool closed = false, string fill = "none", double opacity = 1)
        {
            WorkCancellation.Check();
            if (points.Length < 2) return;
            h.Append($"<{(closed ? "polygon" : "polyline")} points='");
            foreach (var p in points) h.Append(F(p[0])).Append(',').Append(F(p[1])).Append(' ');
            h.Append($"' stroke='{color}' stroke-width='{F(width)}' fill='{fill}' opacity='{F(opacity)}'/>");
        }
        Open("01 · Axes", "Smoothed colonization chains; conifer trunk, leader and sampled spray axes. Not all families expose axes.");
        foreach (var a in _axes) Line(a.Projected,"#416b95",pen*1.5);
        Close();
        void Region(double[][][] rings,string fill)
        {
            h.Append($"<path fill='{fill}' fill-rule='evenodd' stroke='#374b50' stroke-width='{F(pen*.7)}' d='");
            foreach(var ring in rings)
            {
                if(ring.Length==0)continue;
                h.Append("M");
                foreach(var point in ring) h.Append(F(point[0])).Append(' ').Append(F(point[1])).Append(' ');
                h.Append("Z ");
            }
            h.Append("'/>");
        }
        Open("02 · Foliage regions", "Original projected foliage boundaries, before global composition. IDs in JSON.");
        foreach (var m in _masses)
        {
            h.Append($"<g><title>Mass {m.Id}, element {m.Element}</title>");
            Line(m.Polygon,"#507759",pen,true,"#9eb99f",.45);
            h.Append("</g>");
        }
        foreach(var item in _items)
            if(item.MaterialRegions is { } regions) foreach(var region in regions) Region(region,"#9eb99f");
        Close();
        Open("03 · Camera depth", _localActive
            ? "Nominal scalar order for reference only; local visibility can reverse it. Hover for cap depth range."
            : "Actual occluder polygons, in painter order (blue distant, orange near). Omitted skeleton items excluded.");
        var ordered = _items.Where(i=>i.PaintOrder.HasValue).OrderBy(i=>i.PaintOrder).ToArray();
        foreach (var i in ordered)
        {
            double t = ordered.Length <= 1 ? .5 : i.PaintOrder!.Value/(double)(ordered.Length-1);
            string color = $"rgb({(int)(72+150*t)},{(int)(130-35*t)},{(int)(185-120*t)})";
            string cap = i.LocalCap is { } p ? $"; local cap {F(p.BaseDepth)} .. {F(p.BaseDepth+p.Thickness)}" : "";
            h.Append($"<g><title>Item {i.Id}; nominal depth {F(i.Depth)}; order {i.PaintOrder}; element {i.Element}{cap}</title>");
            foreach (var poly in i.Occluders) Line(poly,"#374b50",pen*.7,true,color);
            if(i.MaterialRegions is { } regions) foreach(var region in regions) Region(region,color);
            h.Append("</g>");
        }
        Close();
        Open("04 · Shadow proxies", "Registered spheres/capsules projected into this camera. Not the exact visible surfaces or a shadow heatmap.");
        foreach (var c in _casters)
        {
            WorkCancellation.Check();
            if (c.Radius <= 0) continue;
            var a = c.Projected[0]; var z = c.Projected[1];
            h.Append($"<line x1='{F(a[0])}' y1='{F(a[1])}' x2='{F(z[0])}' y2='{F(z[1])}' stroke='#9c6c54' stroke-width='{F(2*c.Radius)}' opacity='.18'/>");
            h.Append($"<circle cx='{F(a[0])}' cy='{F(a[1])}' r='{F(c.Radius)}' fill='none' stroke='#9c6c54' stroke-width='{F(pen*.7)}'/>");
            if (a[0] != z[0] || a[1] != z[1])
                h.Append($"<circle cx='{F(z[0])}' cy='{F(z[1])}' r='{F(c.Radius)}' fill='none' stroke='#9c6c54' stroke-width='{F(pen*.7)}'/>");
        }
        Close();
        Open("05 · Before global composition", "Already locally clipped/classified. Includes background; omitted plan-skeleton items excluded.");
        foreach(var s in _background) Line(s.Points,"#666",pen*.7);
        foreach(var i in ordered) foreach(var s in i.Strokes) Line(s.Points,"#555",pen*.7);
        Close();
        Open("06 · After global composition", "Actual surviving ink before cleanup, overlay, annotations and LOD.");
        foreach(var s in _composed) Line(s.Points,"#343831",pen*.7);
        Close();
        Open("07 · Final solid shadow layers", "Actual fill order, including paper surfaces masking earlier shadows. Empty if solid fills are off; scale figure omitted.");
        foreach (var fill in _finalFills)
        {
            WorkCancellation.Check();
            if (fill.Kind == nameof(FillKind.ScaleFigure)) continue;
            string color = fill.Kind == nameof(FillKind.Surface) ? "#f6f2e8" : "#b8b8b8";
            Line(fill.Shape,color,0,true,color);
        }
        Close();
        var svg = SvgExporter.Export(plate, new SvgOptions { OptimizeForPlotter = false });
        h.Append("<section><h2>08 · Normal final plate</h2><small>Standard SVG exporter, independently fitted to paper.</small><img alt='Final vector plate' src='data:image/svg+xml;base64,").Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(svg))).Append("'></section></main><h2>Composition events</h2><p>Lengths in drawing units. Fragments can increase in count while total length decreases.</p><table><thead><tr><th>Item</th><th>Depth</th><th>Before</th><th>After</th><th>Removed length</th></tr></thead><tbody>");
        foreach(var e in _events) { WorkCancellation.Check(); h.Append($"<tr><td>{e.Item}</td><td>{F(_items[e.Item].Depth)}</td><td>{e.Before}</td><td>{e.After}</td><td>{F(e.RemovedLength)}</td></tr>"); }
        h.Append("</tbody></table><p>Diagnostic render time includes instrumentation; not a normal-render benchmark. IDs are local to this run, not cross-release identities.</p></html>");
        return h.ToString();
    }

    /// <summary>Checks cancellation and enforces the cumulative capture budget.</summary>
    /// <param name="vertices">Additional coordinate vertices or scalar samples to account for.</param>
    private void Reserve(int vertices)
    {
        WorkCancellation.Check();
        if ((_vertices += vertices) > MaxVertices || ++_records > MaxRecords)
            throw new InvalidOperationException("Diagnostic capture limit exceeded; use a simpler scene. No partial diagnostic output is returned.");
    }
    /// <summary>Copies a projected vector without serializing computed vector properties.</summary>
    private static double[] V(Vec2 p) => [p.X,p.Y];
    /// <summary>Copies a world vector without serializing computed vector properties.</summary>
    private static double[] V(Vec3 p) => [p.X,p.Y,p.Z];
    /// <summary>Reconstructs a projected point for bounds calculation.</summary>
    private static Vec2 P(double[] p) => new(p[0],p[1]);
    /// <summary>Formats report geometry with invariant decimal notation.</summary>
    private static string F(double v) => v.ToString("0.######",CultureInfo.InvariantCulture);
    /// <summary>Copies a polygon ring into budgeted numeric coordinates.</summary>
    private double[][] Copy(Polygon p) { Reserve(p.Count); return p.Points.Select(V).ToArray(); }
    /// <summary>Copies linework without retaining references to mutable rendering objects.</summary>
    private StrokeData[] Copy(IEnumerable<Stroke> strokes) => strokes.Select(s =>
    {
        Reserve(s.Points.Count); return new StrokeData(s.Kind.ToString(),s.Boundary.ToString(),s.Points.Select(V).ToArray());
    }).ToArray();
}
