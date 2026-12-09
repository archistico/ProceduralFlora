using ProceduralFlora.Processing;
using ProceduralFlora.Geometry;

namespace ProceduralFlora.Rendering;

/// <summary>Semantic class of a stroke: decides pen weight on screen and layer in SVG/DXF.</summary>
public enum StrokeKind
{
    /// <summary>Visible structural and silhouette boundaries.</summary>
    Outline,
    /// <summary>Interior surface or botanical detail.</summary>
    Detail,
    /// <summary>Tonal hatching strokes.</summary>
    Hatch,
    /// <summary>Projected cast-shadow linework.</summary>
    Shadow,
    /// <summary>Architectural ground decoration.</summary>
    Ground,
    /// <summary>Dimension lines, scale bar, north arrow.</summary>
    Annotation,
    /// <summary>Visible classified interior foliage boundary, using a lighter architectural pen.</summary>
    InternalOutline,
}

/// <summary>Classified geometric boundary; kept on the exact polygon rather than simplified.</summary>
public enum BoundaryRole
{
    /// <summary>Ordinary stroke without boundary protection.</summary>
    None,
    /// <summary>Exterior edge of a visible shape.</summary>
    Silhouette,
    /// <summary>Boundary within a shape, such as an overlap between foliage masses.</summary>
    Internal,
}

/// <summary>Ordered projected polyline, with style and optional geometric boundary classification.</summary>
public sealed class Stroke
{
    private BBox? _bounds;

    /// <summary>Creates a vector stroke with its semantic kind and optional protected boundary role.</summary>
    /// <param name="points">Ordered vertices; repeat the start for an explicitly closed ring.</param>
    /// <param name="kind">Stroke category used for styling and export layers.</param>
    /// <param name="boundary">Boundary classification used to protect exact geometry.</param>
    public Stroke(List<Vec2> points, StrokeKind kind, BoundaryRole boundary = BoundaryRole.None)
    {
        Points = points;
        Kind = kind;
        Boundary = boundary;
    }

    /// <summary>Ordered projected vertices; treat as immutable once bounds are queried.</summary>
    public List<Vec2> Points { get; }
    /// <summary>Explicitly closed path with at least three distinct vertices.
    /// An almost closed path, or a clipped fragment, is not implicitly closed.</summary>
    public bool IsClosed => Points.Count >= 4 && Points[0] == Points[^1] &&
        Points.Take(Points.Count - 1).Distinct().Take(3).Count() == 3;
    /// <summary>Semantic style and export layer.</summary>
    public StrokeKind Kind { get; }
    /// <summary>Exact-boundary protection applied during clipping and simplification.</summary>
    public BoundaryRole Boundary { get; }
    /// <summary>Cached axis-aligned bounds of the stroke vertices.</summary>
    public BBox Bounds => _bounds ??= BBox.From(Points);
}

/// <summary>
/// A group of strokes that sits at a given depth, together with the outlines that hide whatever is behind it.
/// Items are composed back-to-front (painter's algorithm on vector lines).
/// </summary>
public sealed class DepthItem
{
    /// <summary>Creates a group of geometry at the specified camera depth.</summary>
    /// <param name="depth">Depth value; larger values are closer to the viewer.</param>
    public DepthItem(double depth) => Depth = depth;

    /// <summary>Camera depth of the group; larger is closer.</summary>
    public double Depth { get; }
    /// <summary>Decorations (fallen leaves...) are drawn but not measured by dimension lines.</summary>
    public bool Decoration { get; init; }
    /// <summary>Projected polygons that hide earlier geometry.</summary>
    public List<Polygon> Occluders { get; } = [];
    /// <summary>Projected strokes in drawing order.</summary>
    public List<Stroke> Strokes { get; } = [];
    /// <summary>Optional solid fills of the darkest shadow zones (see <see cref="RenderOptions.ShadowFills"/>).</summary>
    public List<Polygon> Fills { get; } = [];
    internal Polygon? FoliageBoundary { get; set; }
    internal FoliageVolume? FoliageVolume { get; set; }
    internal Func<Vec2, bool>? FoliageKeep { get; set; }
    internal double FoliageMinLength { get; set; }
    internal List<Polygon> FoliageLocalOccluders { get; } = [];

    /// <summary>Appends a stroke if it has at least two vertices.</summary>
    /// <param name="pts">Ordered stroke vertices.</param>
    /// <param name="kind">Semantic stroke kind.</param>
    public void Add(List<Vec2> pts, StrokeKind kind)
    {
        if (pts.Count >= 2) Strokes.Add(new Stroke(pts, kind));
    }

    /// <summary>Appends each valid polyline with the same stroke kind.</summary>
    /// <param name="lines">Sequence of polylines.</param>
    /// <param name="kind">Semantic stroke kind.</param>
    public void AddRange(IEnumerable<List<Vec2>> lines, StrokeKind kind)
    {
        foreach (var l in lines) Add(l, kind);
    }

    /// <summary>Hides, inside this item, the parts of its own strokes covered by <paramref name="poly"/>.</summary>
    /// <param name="poly">Local occluder polygon.</param>
    public void OccludeOwn(Polygon poly)
    {
        if (FoliageBoundary is not null) FoliageLocalOccluders.Add(poly);
        var kept = Drawing.OccludeList(Strokes, poly);
        Strokes.Clear();
        Strokes.AddRange(kept);
    }
}

/// <summary>What a fill paints: the paper colour (it hides the fills behind it) or ink.</summary>
public enum FillKind
{
    /// <summary>Paper-coloured surface of a foreground object.</summary>
    Surface,
    /// <summary>Solid ink in the darkest shadow zones of an object.</summary>
    Shade,
    /// <summary>Shadow cast on the ground.</summary>
    CastShadow,
    /// <summary>Solid black architectural scale figure shown next to elevation views.</summary>
    ScaleFigure,
}

/// <summary>A filled polygon. Fills are painted in list order (painter's algorithm) under all the strokes.</summary>
public sealed record Fill(Polygon Shape, FillKind Kind)
{
    /// <summary>Optional interior rings excluded by the even-odd fill rule; used by the Modulor silhouette.</summary>
    public IReadOnlyList<Polygon> Holes { get; init; } = [];
}

/// <summary>A flat list of strokes with vector hidden-line removal.</summary>
public sealed class Drawing
{
    /// <summary>Projected strokes in drawing order.</summary>
    public List<Stroke> Strokes { get; } = [];
    /// <summary>Fills in painting order; empty unless fills are enabled.</summary>
    public List<Fill> Fills { get; } = [];

    /// <summary>Appends a stroke to the drawing.</summary>
    /// <param name="s">Stroke to append.</param>
    public void Add(Stroke s) => Strokes.Add(s);
    /// <summary>Appends strokes to the drawing.</summary>
    /// <param name="s">Sequence of strokes.</param>
    public void AddRange(IEnumerable<Stroke> s) => Strokes.AddRange(s);

    /// <summary>Removes portions of existing strokes covered by the foreground polygon.</summary>
    /// <param name="poly">Foreground polygon in drawing coordinates.</param>
    public void Occlude(Polygon poly)
    {
        var kept = OccludeList(Strokes, poly);
        Strokes.Clear();
        Strokes.AddRange(kept);
    }

    /// <summary>Clips strokes against a foreground polygon while preserving their semantic roles.</summary>
    /// <param name="strokes">Source stroke list.</param>
    /// <param name="poly">Foreground occluder.</param>
    /// <returns>New list of surviving strokes and clipped fragments.</returns>
    internal static List<Stroke> OccludeList(List<Stroke> strokes, Polygon poly)
    {
        var result = new List<Stroke>(strokes.Count + 16);
        var pb = poly.Bounds;
        var pieces = new List<List<Vec2>>();
        foreach (var s in strokes)
        {
            WorkCancellation.Check();
            if (!BoundaryGeometry.Intersects(s.Bounds, pb))
            {
                result.Add(s);
                continue;
            }
            pieces.Clear();
            Clip.Split(s.Points, poly, null, pieces);
            if (pieces.Count == 1 && pieces[0].SequenceEqual(s.Points))
            {
                result.Add(s);
                continue;
            }
            foreach (var p in pieces) result.Add(new Stroke(p, s.Kind, s.Boundary));
        }
        return result;
    }

    /// <summary>Composes depth items back to front: each item first hides what is behind it, then adds its strokes.</summary>
    /// <param name="fills">
    /// Also collects fills: strokes are hidden geometrically, fills by painting each item's surfaces (paper colour)
    /// over the fills behind it, so the two stay consistent when the fills are drawn under the strokes.
    /// </param>
    /// <param name="items">Projected groups to order back-to-front.</param>
    public void Compose(IEnumerable<DepthItem> items, bool fills = false)
    {
        foreach (var item in items.OrderBy(i => i.Depth))
        {
            WorkCancellation.Check();
            foreach (var occ in item.Occluders)
                if (occ.Count >= 3) Occlude(occ);
            Strokes.AddRange(item.Strokes);
            if (!fills || (Fills.Count == 0 && item.Fills.Count == 0)) continue;
            foreach (var occ in item.Occluders)
                if (occ.Count >= 3) Fills.Add(new Fill(occ, FillKind.Surface));
            foreach (var f in item.Fills)
                if (f.Count >= 3) Fills.Add(new Fill(f, FillKind.Shade));
        }
    }

    /// <summary>Bounding box of all strokes in the drawing.</summary>
    public BBox Bounds
    {
        get
        {
            var b = BBox.Empty;
            foreach (var s in Strokes) b = b.Union(s.Bounds);
            return b;
        }
    }

    /// <summary>Removes degenerate strokes and simplifies the rest (fishdraw's cleanup).</summary>
    /// <param name="epsilon">Polyline simplification tolerance in drawing units.</param>
    /// <param name="minLength">Minimum length for ordinary strokes in drawing units.</param>
    public void Cleanup(double epsilon = 0.03, double minLength = 0.08)
    {
        for (int i = Strokes.Count - 1; i >= 0; i--)
        {
            WorkCancellation.Check();
            var s = Strokes[i];
            // Protected geometry cannot be shortened or bridged by artistic cleanup.
            if (s.Boundary != BoundaryRole.None) continue;
            var simplified = PolyOps.Simplify(s.Points, epsilon);
            if (simplified.Count < 2 || PolyOps.Length(simplified) < minLength)
            {
                Strokes.RemoveAt(i);
                continue;
            }
            if (simplified.Count != s.Points.Count) Strokes[i] = new Stroke(simplified, s.Kind);
        }
    }
}
