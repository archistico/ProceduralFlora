using ProceduralFlora.Processing;
namespace ProceduralFlora.Geometry;

/// <summary>Shared edge partitioning for simple polygons, including collinear overlaps
/// and tangential contacts. Used by both foliage classification and general clipping.</summary>
internal static class BoundaryGeometry
{
    // Drawing units, not pixels. Only numerical degeneracies are collapsed.
    internal const double Epsilon = 1e-8;

    /// <summary>Compares two positions using the shared drawing-unit tolerance.</summary>
    /// <param name="a">First point.</param>
    /// <param name="b">Second point.</param>
    /// <returns>True if the Euclidean distance is at most Epsilon.</returns>
    internal static bool Near(Vec2 a, Vec2 b) => a.DistanceTo(b) <= Epsilon;

    /// <summary>Tests whether axis-aligned bounds overlap within the numerical tolerance.</summary>
    /// <param name="a">First bounds.</param>
    /// <param name="b">Second bounds.</param>
    /// <returns>True if the boxes overlap or touch within tolerance.</returns>
    internal static bool Intersects(BBox a, BBox b) =>
        a.MinX <= b.MaxX + Epsilon && a.MaxX >= b.MinX - Epsilon &&
        a.MinY <= b.MaxY + Epsilon && a.MaxY >= b.MinY - Epsilon;

    /// <summary>Creates the axis-aligned bounds of a segment.</summary>
    /// <param name="a">Start point.</param>
    /// <param name="b">End point.</param>
    /// <returns>Bounding box containing both endpoints.</returns>
    internal static BBox Bounds(Vec2 a, Vec2 b) => new(
        Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));

    /// <summary>Appends segment parameters for intersections and collinear polygon-edge overlaps.</summary>
    /// <param name="a">Segment start.</param>
    /// <param name="b">Segment end.</param>
    /// <param name="polygon">Simple polygon to intersect.</param>
    /// <param name="cuts">Destination list of normalized parameters in [0,1].</param>
    internal static void AddCuts(Vec2 a, Vec2 b, Polygon polygon, List<double> cuts)
    {
        var d = b - a;
        double length = d.Length;
        if (length <= Epsilon) return;
        double tol = Epsilon / length;
        var box = Bounds(a, b);
        if (!Intersects(box, polygon.Bounds)) return;
        var pts = polygon.Points;
        for (int i = 0; i < pts.Length; i++)
        {
            if ((i & 31) == 0) WorkCancellation.Check();
            var p = pts[i]; var q = pts[(i + 1) % pts.Length];
            if (!Intersects(box, Bounds(p, q))) continue;
            var e = q - p;
            double el = e.Length;
            if (el <= Epsilon) continue;
            var delta = p - a;
            double cross = d.Cross(e);
            // Parallelism alone is not collinearity. Near-parallel segments can still
            // cross, especially when they are long. Check both endpoints against the line.
            if (Math.Abs(delta.Cross(d)) <= Epsilon * length &&
                Math.Abs((q - a).Cross(d)) <= Epsilon * length)
            {
                double t0 = delta.Dot(d) / d.LengthSquared;
                double t1 = (q - a).Dot(d) / d.LengthSquared;
                if (Math.Max(t0, t1) < -tol || Math.Min(t0, t1) > 1 + tol) continue;
                cuts.Add(Math.Clamp(t0, 0, 1));
                cuts.Add(Math.Clamp(t1, 0, 1));
                continue;
            }
            if (cross == 0) continue;
            double t = delta.Cross(e) / cross;
            double u = delta.Cross(d) / cross;
            if (t >= -tol && t <= 1 + tol && u >= -Epsilon / el && u <= 1 + Epsilon / el)
                cuts.Add(Math.Clamp(t, 0, 1));
        }
    }

    /// <summary>Partitions a segment into nondegenerate intervals at supplied cut parameters.</summary>
    /// <param name="a">Segment start.</param>
    /// <param name="b">Segment end.</param>
    /// <param name="cuts">Cut parameters in [0,1]; sorted in place.</param>
    /// <returns>Sequence of segment endpoint pairs in traversal order.</returns>
    internal static IEnumerable<(Vec2 A, Vec2 B)> Intervals(Vec2 a, Vec2 b, List<double> cuts)
    {
        double length = a.DistanceTo(b);
        if (length <= Epsilon) yield break;
        cuts.Sort();
        double last = 0;
        foreach (double t in cuts)
        {
            if ((t - last) * length <= Epsilon || (1 - t) * length <= Epsilon) continue;
            yield return (last == 0 ? a : Vec2.Lerp(a, b, last), Vec2.Lerp(a, b, t));
            last = t;
        }
        if ((1 - last) * length > Epsilon)
            yield return (last == 0 ? a : Vec2.Lerp(a, b, last), b);
    }

    /// <summary>Finds the direction of a polygon edge containing the supplied point within tolerance.</summary>
    /// <param name="polygon">Polygon to examine.</param>
    /// <param name="point">Candidate boundary point.</param>
    /// <param name="direction">Unit edge direction on success, otherwise zero.</param>
    /// <returns>True when a nondegenerate matching edge is found.</returns>
    internal static bool TryBoundaryDirection(Polygon polygon, Vec2 point, out Vec2 direction)
    {
        direction = Vec2.Zero;
        if (!Intersects(polygon.Bounds, Bounds(point, point))) return false;
        var pts = polygon.Points;
        for (int i = 0; i < pts.Length; i++)
        {
            if ((i & 31) == 0) WorkCancellation.Check();
            var a = pts[i]; var b = pts[(i + 1) % pts.Length];
            if (!Intersects(Bounds(a, b), Bounds(point, point))) continue;
            var d = b - a;
            double l = d.Length;
            if (l <= Epsilon) continue;
            var r = point - a;
            if (Math.Abs(r.Cross(d)) <= Epsilon * l && r.Dot(d) >= -Epsilon * l &&
                r.Dot(d) <= d.LengthSquared + Epsilon * l)
            {
                direction = d / l;
                return true;
            }
        }
        return false;
    }

    /// <summary>Same boundary ownership and partition as the general clipper.</summary>
    /// <param name="line">Input polyline.</param>
    /// <param name="polygon">Occluder.</param>
    /// <returns>Runs outside the polygon.</returns>
    internal static List<List<Vec2>> Outside(IReadOnlyList<Vec2> line, Polygon polygon) => Clip.Outside(line, polygon);
}
