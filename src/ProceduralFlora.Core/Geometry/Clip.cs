using ProceduralFlora.Processing;
namespace ProceduralFlora.Geometry;

/// <summary>
/// Polyline-by-polygon clipping. This is the heart of the hidden line removal:
/// every shape added in front removes the parts of the existing strokes that fall inside its outline.
/// Port of clip()/binclip() from fishdraw by Lingdong Huang (MIT).
/// </summary>
public static class Clip
{
    [ThreadStatic] private static List<double>? _cuts;

    /// <summary>
    /// Partitions each non-degenerate segment at all polygon intersections and classifies
    /// the open intervals independently. Boundary intervals belong to inside (foreground
    /// owns its boundary). A point contact alone never toggles the classification.
    /// Polygons must be finite simple rings; repeated consecutive vertices are tolerated.
    /// Pieces preserve traversal order, except for joining a closed input across its seam.
    /// </summary>
    /// <param name="line">Polyline in traversal order; repeat the first point for a closed input.</param>
    /// <param name="poly">Finite simple clipping polygon.</param>
    /// <param name="inside">Optional destination for runs inside or on the boundary.</param>
    /// <param name="outside">Optional destination for runs outside the polygon.</param>
    public static void Split(IReadOnlyList<Vec2> line, Polygon poly, List<List<Vec2>>? inside, List<List<Vec2>>? outside)
    {
        if (line.Count < 2 || (inside is null && outside is null)) return;
        var cuts = _cuts ??= new List<double>(16);
        var runs = new List<(bool Inside, List<Vec2> Points)>();
        List<Vec2>? current = null;
        bool currentInside = false;
        for (int i = 1; i < line.Count; i++)
        {
            if ((i & 31) == 0) WorkCancellation.Check();
            var a = line[i - 1]; var b = line[i];
            if (BoundaryGeometry.Near(a, b)) continue;
            cuts.Clear();
            bool overlaps = poly.Count >= 3 && BoundaryGeometry.Intersects(BoundaryGeometry.Bounds(a, b), poly.Bounds);
            if (overlaps) BoundaryGeometry.AddCuts(a, b, poly, cuts);
            foreach (var (p, q) in BoundaryGeometry.Intervals(a, b, cuts))
            {
                var mid = Vec2.Lerp(p, q, 0.5);
                bool io = overlaps && (poly.Contains(mid) || BoundaryGeometry.TryBoundaryDirection(poly, mid, out _));
                // Track even unrequested runs, so a hidden interval is never bridged.
                if (current is null || io != currentInside || !BoundaryGeometry.Near(current[^1], p))
                {
                    current = [p];
                    currentInside = io;
                    runs.Add((io, current));
                }
                current.Add(q);
            }
        }
        // A genuine closed input has no preferred start. Rejoin visible pieces at
        // that seam, but never close a genuinely open or occluded stroke.
        if (line[0] == line[^1] && runs.Count > 1 && runs[0].Inside == runs[^1].Inside &&
            BoundaryGeometry.Near(runs[^1].Points[^1], runs[0].Points[0]))
        {
            runs[^1].Points.AddRange(runs[0].Points.Skip(1));
            runs.RemoveAt(0);
        }
        foreach (var run in runs)
            (run.Inside ? inside : outside)?.Add(run.Points);
    }

    /// <summary>Extracts the portions of a polyline inside or on the polygon boundary.</summary>
    /// <param name="line">Polyline to clip.</param>
    /// <param name="poly">Clipping polygon.</param>
    /// <returns>Inside runs in traversal order, with closed-seam joining when applicable.</returns>
    public static List<List<Vec2>> Inside(IReadOnlyList<Vec2> line, Polygon poly)
    {
        var r = new List<List<Vec2>>();
        Split(line, poly, r, null);
        return r;
    }

    /// <summary>Extracts the portions of a polyline outside a polygon.</summary>
    /// <param name="line">Polyline to clip.</param>
    /// <param name="poly">Foreground occluder polygon.</param>
    /// <returns>Visible outside runs; real gaps are never bridged.</returns>
    public static List<List<Vec2>> Outside(IReadOnlyList<Vec2> line, Polygon poly)
    {
        var r = new List<List<Vec2>>();
        Split(line, poly, null, r);
        return r;
    }

    /// <summary>
    /// Splits a polyline according to a predicate evaluated on its vertices (fishdraw's binclip).
    /// Useful for unions of many shapes: resample the line first, then test each point.
    /// </summary>
    /// <param name="line">Sampled input polyline.</param>
    /// <param name="keep">Predicate evaluated at each input vertex.</param>
    /// <returns>Retained runs containing at least two points; transitions use midpoint approximation.</returns>
    public static List<List<Vec2>> ByPredicate(IReadOnlyList<Vec2> line, Func<Vec2, bool> keep)
    {
        var result = new List<List<Vec2>>();
        if (line.Count == 0) return result;
        bool prev = keep(line[0]);
        var cur = new List<Vec2>();
        if (prev) cur.Add(line[0]);
        for (int i = 1; i < line.Count; i++)
        {
            if ((i & 31) == 0) WorkCancellation.Check();
            bool now = keep(line[i]);
            if (now != prev)
            {
                var mid = Vec2.Lerp(line[i - 1], line[i], 0.5);
                if (prev)
                {
                    cur.Add(mid);
                    if (cur.Count >= 2) result.Add(cur);
                    cur = new List<Vec2>();
                }
                else
                {
                    cur = new List<Vec2> { mid };
                }
            }
            if (now) cur.Add(line[i]);
            prev = now;
        }
        if (prev && cur.Count >= 2) result.Add(cur);
        return result;
    }
}
