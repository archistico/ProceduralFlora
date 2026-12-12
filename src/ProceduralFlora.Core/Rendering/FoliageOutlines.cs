using ProceduralFlora.Processing;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;

namespace ProceduralFlora.Rendering;

/// <summary>Only the two generators with artistic lost edges register foliage boundaries here.</summary>
public static class FoliageOutlines
{
    /// <summary>One projected foliage mass participating in boundary classification.</summary>
    /// <param name="Item">Original depth item receiving the classified strokes.</param>
    /// <param name="Polygon">Projected closed mass polygon.</param>
    /// <param name="Order">Original enumeration index, used to break depth ties.</param>
    /// <param name="Winding">Sign of the polygon signed area, used to infer outward direction.</param>
    private sealed record Source(DepthItem Item, Polygon Polygon, int Order, double Winding);
    /// <summary>Contiguous visible boundary intervals with the same classification.</summary>
    /// <param name="Role">Exterior silhouette or interior boundary.</param>
    /// <param name="Points">Mutable ordered points, extended while adjacent intervals share the role.</param>
    private sealed record Run(BoundaryRole Role, List<Vec2> Points);

    /// <summary>Registers a boundary in continuous mode; the other two modes retain the legacy path.</summary>
    /// <param name="item">Depth item that owns the mass.</param>
    /// <param name="polygon">Closed projected mass polygon.</param>
    /// <param name="options">Outline mode and rendering options.</param>
    /// <param name="center">Projected mass centre.</param>
    /// <param name="towardLight">Projected direction toward the light.</param>
    /// <param name="amount">Lost-edge intensity.</param>
    /// <param name="tone">Optional tone function sampled on the contour.</param>
    /// <param name="noise">Coherent noise field.</param>
    /// <param name="frequency">Noise sampling frequency.</param>
    /// <param name="minLength">Minimum artistic fragment length in drawing units.</param>
    /// <param name="volume">Optional world-space proximity proxy for architectural grouping.</param>
    public static void Add(DepthItem item, Polygon polygon, RenderOptions options, Vec2 center,
        Vec2 towardLight, double amount, Func<Vec2, double>? tone, Perlin noise, double frequency, double minLength, FoliageVolume? volume = null)
    {
        if (options.OutlineStyle != OutlineStyle.ContinuousSilhouette)
        {
            item.AddRange(Shapes.OpenOutline(polygon.ToClosedPolyline(), center, towardLight,
                options.OutlineStyle == OutlineStyle.ClosedOutlines ? 0 : amount,
                tone, noise, frequency, minLength), StrokeKind.Outline);
            return;
        }
        item.FoliageBoundary = polygon;
        item.FoliageVolume = DrawingStyles.GroupsFoliage(options.DrawingStyle) ? volume : null;
        item.FoliageKeep = Shapes.OutlinePredicate(center, towardLight, amount, tone, noise, frequency);
        item.FoliageMinLength = amount <= 0 ? 0 : minLength;
    }

    /// <summary>Resolve the union boundary of one element, before composition or uniform growth scaling.
    /// Original depth items retain ownership, including foreground occlusion by other scene elements.</summary>
    /// <param name="items">Projected depth items belonging to that element; modified in place.</param>
    /// <param name="localDepth">Defer depth decisions involving a local profile to the global vector compositor.</param>
    public static void Resolve(IEnumerable<DepthItem> items, bool localDepth = false)
    {
        var original = items.ToArray();
        var sources = original.Select((item, index) => (item, index))
            .Where(x => x.item.FoliageBoundary is { Count: >= 3 })
            .Select(x => new Source(x.item, x.item.FoliageBoundary!, x.index,
                Math.Sign(x.item.FoliageBoundary!.SignedArea())))
            .OrderBy(x => x.Item.Depth).ThenBy(x => x.Order).ToArray();

        // Group in original generator order, not the camera-sorted source order. Skip the work for legacy styles.
        var groups = !localDepth && sources.Any(source => source.Item.FoliageVolume.HasValue)
            ? FoliageVolume.Group(original.Select(item => item.FoliageBoundary is { Count: >= 3 }
                ? item.FoliageVolume : null).ToArray()) : null;

        for (int i = 0; i < sources.Length; i++)
        {
            WorkCancellation.Check();
            var source = sources[i];
            var polygon = source.Polygon;
            // Pre-filter at polygon level, then at segment level in AddCuts.
            var neighbors = sources.Select((s, j) => (s, j)).Where(x => x.j != i &&
                BoundaryGeometry.Intersects(polygon.Bounds, x.s.Polygon.Bounds)).ToArray();
            var runs = new List<Run>();
            var cuts = new List<double>();
            Run? current = null;
            for (int k = 0; k < polygon.Count; k++)
            {
                WorkCancellation.Check();
                var a = polygon.Points[k]; var b = polygon.Points[(k + 1) % polygon.Count];
                if (BoundaryGeometry.Near(a, b)) continue;
                var outward = (b - a).Normalized().Perp * -source.Winding;
                cuts.Clear();
                foreach (var (other, _) in neighbors) BoundaryGeometry.AddCuts(a, b, other.Polygon, cuts);
                foreach (var (p, q) in BoundaryGeometry.Intervals(a, b, cuts))
                {
                    var mid = Vec2.Lerp(p, q, 0.5);
                    bool external = true, hidden = false;
                    int rear = -1; // nearest covering rear source, not a group-average depth
                    foreach (var (other, j) in neighbors)
                    {
                        bool defer = localDepth && (source.Item.SurfaceDepth.HasValue || other.Item.SurfaceDepth.HasValue);
                        if (BoundaryGeometry.TryBoundaryDirection(other.Polygon, mid, out var direction))
                        {
                            // Shared edge: the frontmost item owns it. Opposite-side interiors make it internal.
                            if (!defer && j > i) { hidden = true; break; }
                            if ((direction.Perp * other.Winding).Dot(outward) > 0) { external = false; rear = j; }
                        }
                        else if (other.Polygon.Contains(mid))
                        {
                            if (!defer && j > i) { hidden = true; break; }
                            external = false;
                            rear = j;
                        }
                    }
                    if (hidden) { current = null; continue; }
                    // Only the seam against the immediately visible rear mass can disappear.
                    // Keep the actual polygons, occluders, silhouettes and depth ordering intact.
                    if (groups is not null && !external && rear >= 0 && groups[source.Order] >= 0 &&
                        groups[source.Order] == groups[sources[rear].Order])
                    { current = null; continue; }
                    var role = external ? BoundaryRole.Silhouette : BoundaryRole.Internal;
                    if (current is null || current.Role != role || !BoundaryGeometry.Near(current.Points[^1], p))
                    {
                        current = new Run(role, [p]);
                        runs.Add(current);
                    }
                    current.Points.Add(q);
                }
            }
            // The ring has no privileged starting vertex: join matching runs across the seam.
            if (runs.Count > 1 && runs[0].Role == runs[^1].Role &&
                BoundaryGeometry.Near(runs[^1].Points[^1], runs[0].Points[0]))
            {
                runs[^1].Points.AddRange(runs[0].Points.Skip(1));
                runs.RemoveAt(0);
            }
            var strokes = new List<Stroke>();
            foreach (var run in runs)
            {
                if (run.Role == BoundaryRole.Silhouette || source.Item.FoliageMinLength <= 0)
                    strokes.Add(new Stroke(run.Points, StrokeKind.Outline, run.Role));
                else
                {
                    // Subdivide each edge without dropping its vertices: no chord can cut across a serration.
                    var sampled = new List<Vec2> { run.Points[0] };
                    double step = Math.Max(0.1, source.Item.FoliageMinLength * 0.25);
                    for (int k = 1; k < run.Points.Count; k++)
                    {
                        var a = run.Points[k - 1]; var b = run.Points[k];
                        int n = Math.Max(1, (int)Math.Ceiling(a.DistanceTo(b) / step));
                        for (int t = 1; t < n; t++) sampled.Add(Vec2.Lerp(a, b, (double)t / n));
                        sampled.Add(b);
                    }
                    foreach (var line in Clip.ByPredicate(sampled, source.Item.FoliageKeep!))
                        if (PolyOps.Length(line) >= source.Item.FoliageMinLength)
                            strokes.Add(new Stroke(line, StrokeKind.Outline, BoundaryRole.Internal));
                }
            }
            foreach (var occ in source.Item.FoliageLocalOccluders)
                strokes = Drawing.OccludeList(strokes, occ);
            source.Item.Strokes.InsertRange(0, strokes);
            source.Item.FoliageBoundary = null;
            source.Item.FoliageVolume = null;
            source.Item.FoliageKeep = null;
            source.Item.FoliageLocalOccluders.Clear();
        }
    }
}
