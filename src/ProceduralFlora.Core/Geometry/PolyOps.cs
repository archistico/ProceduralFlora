namespace ProceduralFlora.Geometry;

/// <summary>Vector polyline and polygon construction, smoothing, sampling and simplification operations.</summary>
public static class PolyOps
{
    /// <summary>Sums the Euclidean lengths of consecutive segments.</summary>
    /// <param name="line">Ordered vertices; the closing segment is included only if the first point is repeated.</param>
    /// <returns>Arc length in coordinate units; zero for fewer than two vertices.</returns>
    public static double Length(IReadOnlyList<Vec2> line)
    {
        double l = 0;
        for (int i = 1; i < line.Count; i++) l += line[i].DistanceTo(line[i - 1]);
        return l;
    }

    /// <summary>Resamples a polyline at (approximately) constant arc-length steps.</summary>
    /// <param name="line">Ordered source points in drawing coordinates.</param>
    /// <param name="step">Nominal positive arc-length spacing in coordinate units.</param>
    /// <returns>Resampled list, retaining the final point for a nondegenerate path; empty if the input is empty.</returns>
    public static List<Vec2> Resample(IReadOnlyList<Vec2> line, double step)
    {
        var result = new List<Vec2>();
        if (line.Count == 0) return result;
        result.Add(line[0]);
        if (line.Count < 2 || step <= 0) return result;
        double carry = 0;
        for (int i = 1; i < line.Count; i++)
        {
            var a = line[i - 1];
            var b = line[i];
            double d = a.DistanceTo(b);
            if (d < 1e-12) continue;
            double pos = step - carry;
            while (pos <= d)
            {
                result.Add(Vec2.Lerp(a, b, pos / d));
                pos += step;
            }
            carry = d - (pos - step);
        }
        if (result[^1].DistanceTo(line[^1]) > step * 0.25) result.Add(line[^1]);
        else result[^1] = line[^1];
        return result;
    }

    /// <summary>Resamples a closed polygon (returns an open list; closing edge implied).</summary>
    /// <param name="poly">Nonempty implicitly closed polygon, without repeated final vertex.</param>
    /// <param name="step">Positive spacing in coordinate units.</param>
    /// <returns>Resampled ring with implicit closing edge.</returns>
    public static List<Vec2> ResampleClosed(IReadOnlyList<Vec2> poly, double step)
    {
        var closed = new List<Vec2>(poly) { poly[0] };
        var r = Resample(closed, step);
        if (r.Count > 1 && r[^1].DistanceTo(r[0]) < step * 0.5) r.RemoveAt(r.Count - 1);
        return r;
    }

    /// <summary>Chaikin corner cutting on an open polyline, keeping the end points.</summary>
    /// <param name="line">Ordered open path.</param>
    /// <param name="iterations">Number of corner-cutting passes; zero leaves a copied input.</param>
    /// <returns>Smoothed polyline with endpoints retained.</returns>
    public static List<Vec2> Chaikin(IReadOnlyList<Vec2> line, int iterations = 2)
    {
        var cur = line.ToList();
        for (int it = 0; it < iterations && cur.Count > 2; it++)
        {
            var next = new List<Vec2>(cur.Count * 2) { cur[0] };
            for (int i = 0; i < cur.Count - 1; i++)
            {
                next.Add(Vec2.Lerp(cur[i], cur[i + 1], 0.25));
                next.Add(Vec2.Lerp(cur[i], cur[i + 1], 0.75));
            }
            next.Add(cur[^1]);
            cur = next;
        }
        return cur;
    }

    /// <summary>Chaikin on an open polyline that carries a scalar (e.g. a radius) per vertex.</summary>
    /// <param name="line">Ordered open path.</param>
    /// <param name="values">Scalar values aligned one-to-one with the source vertices.</param>
    /// <param name="iterations">Number of corner-cutting passes.</param>
    /// <returns>Smoothed points and interpolated scalars with matching indices.</returns>
    public static (List<Vec2> pts, List<double> vals) Chaikin(IReadOnlyList<Vec2> line, IReadOnlyList<double> values, int iterations)
    {
        var p = line.ToList();
        var v = values.ToList();
        for (int it = 0; it < iterations && p.Count > 2; it++)
        {
            var np = new List<Vec2>(p.Count * 2) { p[0] };
            var nv = new List<double>(p.Count * 2) { v[0] };
            for (int i = 0; i < p.Count - 1; i++)
            {
                np.Add(Vec2.Lerp(p[i], p[i + 1], 0.25)); nv.Add(v[i] * 0.75 + v[i + 1] * 0.25);
                np.Add(Vec2.Lerp(p[i], p[i + 1], 0.75)); nv.Add(v[i] * 0.25 + v[i + 1] * 0.75);
            }
            np.Add(p[^1]); nv.Add(v[^1]);
            p = np; v = nv;
        }
        return (p, v);
    }

    /// <summary>Chaikin on a 3D polyline (same subdivision as the 2D overloads, so indices stay aligned).</summary>
    /// <param name="line">Open world-space polyline.</param>
    /// <param name="iterations">Number of subdivision passes.</param>
    /// <returns>Smoothed world-space vertices retaining both endpoints.</returns>
    public static List<Vec3> Chaikin(IReadOnlyList<Vec3> line, int iterations)
    {
        var cur = line.ToList();
        for (int it = 0; it < iterations && cur.Count > 2; it++)
        {
            var next = new List<Vec3>(cur.Count * 2) { cur[0] };
            for (int i = 0; i < cur.Count - 1; i++)
            {
                next.Add(Vec3.Lerp(cur[i], cur[i + 1], 0.25));
                next.Add(Vec3.Lerp(cur[i], cur[i + 1], 0.75));
            }
            next.Add(cur[^1]);
            cur = next;
        }
        return cur;
    }

    /// <summary>Index of the vertex of <paramref name="pts"/> nearest to <paramref name="p"/>.</summary>
    /// <param name="pts">Candidate vertices; caller must supply at least one to use the result as an index.</param>
    /// <param name="p">Query point in the same coordinate system.</param>
    /// <returns>Index of the first minimum squared distance, or zero for an empty input.</returns>
    public static int NearestIndex(IReadOnlyList<Vec2> pts, Vec2 p)
    {
        int best = 0;
        double bd = double.MaxValue;
        for (int i = 0; i < pts.Count; i++)
        {
            double d = (pts[i] - p).LengthSquared;
            if (d < bd) { bd = d; best = i; }
        }
        return best;
    }

    /// <summary>Chaikin on a closed polygon.</summary>
    /// <param name="poly">Implicitly closed ordered ring.</param>
    /// <param name="iterations">Number of corner-cutting passes.</param>
    /// <returns>Smoothed ring with implicit closing edge.</returns>
    public static List<Vec2> ChaikinClosed(IReadOnlyList<Vec2> poly, int iterations = 2)
    {
        var cur = poly.ToList();
        for (int it = 0; it < iterations && cur.Count > 2; it++)
        {
            var next = new List<Vec2>(cur.Count * 2);
            for (int i = 0; i < cur.Count; i++)
            {
                var a = cur[i];
                var b = cur[(i + 1) % cur.Count];
                next.Add(Vec2.Lerp(a, b, 0.25));
                next.Add(Vec2.Lerp(a, b, 0.75));
            }
            cur = next;
        }
        return cur;
    }

    /// <summary>Computes the shortest distance to a finite segment, clamping the orthogonal projection.</summary>
    /// <param name="p">Query point.</param>
    /// <param name="a">First endpoint.</param>
    /// <param name="b">Second endpoint.</param>
    /// <returns>Distance in coordinate units; distance to the first endpoint for a degenerate segment.</returns>
    private static double PointSegmentDistance(Vec2 p, Vec2 a, Vec2 b)
    {
        var ab = b - a;
        double l2 = ab.LengthSquared;
        if (l2 < 1e-18) return p.DistanceTo(a);
        double t = Math.Clamp((p - a).Dot(ab) / l2, 0, 1);
        return p.DistanceTo(a + ab * t);
    }

    /// <summary>Ramer–Douglas–Peucker simplification.</summary>
    /// <param name="line">Ordered input path.</param>
    /// <param name="epsilon">Maximum allowed deviation in coordinate units; nonnegative.</param>
    /// <returns>Subset of the original vertices, retaining both endpoints.</returns>
    public static List<Vec2> Simplify(IReadOnlyList<Vec2> line, double epsilon)
    {
        if (line.Count <= 2) return line.ToList();
        var keep = new bool[line.Count];
        keep[0] = keep[^1] = true;
        var stack = new Stack<(int, int)>();
        stack.Push((0, line.Count - 1));
        while (stack.Count > 0)
        {
            var (s, e) = stack.Pop();
            double dmax = 0;
            int idx = -1;
            for (int i = s + 1; i < e; i++)
            {
                double d = PointSegmentDistance(line[i], line[s], line[e]);
                if (d > dmax) { dmax = d; idx = i; }
            }
            if (idx >= 0 && dmax > epsilon)
            {
                keep[idx] = true;
                stack.Push((s, idx));
                stack.Push((idx, e));
            }
        }
        var r = new List<Vec2>();
        for (int i = 0; i < line.Count; i++) if (keep[i]) r.Add(line[i]);
        return r;
    }

    /// <summary>Andrew's monotone chain convex hull (counter-clockwise in a y-up frame).</summary>
    /// <param name="points">Input positions, possibly unordered or duplicated.</param>
    /// <returns>Hull vertices with implicit closing edge; fewer than three unique points are returned directly.</returns>
    public static List<Vec2> ConvexHull(IEnumerable<Vec2> points)
    {
        var pts = points.Distinct().OrderBy(p => p.X).ThenBy(p => p.Y).ToList();
        if (pts.Count < 3) return pts;
        var hull = new List<Vec2>(pts.Count * 2);
        foreach (var p in pts)
        {
            while (hull.Count >= 2 && (hull[^1] - hull[^2]).Cross(p - hull[^2]) <= 0) hull.RemoveAt(hull.Count - 1);
            hull.Add(p);
        }
        int lower = hull.Count + 1;
        for (int i = pts.Count - 2; i >= 0; i--)
        {
            var p = pts[i];
            while (hull.Count >= lower && (hull[^1] - hull[^2]).Cross(p - hull[^2]) <= 0) hull.RemoveAt(hull.Count - 1);
            hull.Add(p);
        }
        hull.RemoveAt(hull.Count - 1);
        return hull;
    }

    /// <summary>Samples an oriented ellipse at uniformly spaced parameter angles.</summary>
    /// <param name="c">Ellipse centre.</param>
    /// <param name="rx">First semi-axis in coordinate units.</param>
    /// <param name="ry">Second semi-axis in coordinate units.</param>
    /// <param name="rotation">Rotation in radians in the input coordinate system.</param>
    /// <param name="segments">Number of samples; at least three for a polygon.</param>
    /// <returns>Ring vertices without a repeated closing point.</returns>
    public static List<Vec2> Ellipse(Vec2 c, double rx, double ry, double rotation = 0, int segments = 32)
    {
        var r = new List<Vec2>(segments);
        for (int i = 0; i < segments; i++)
        {
            double a = 2 * Math.PI * i / segments;
            r.Add(c + new Vec2(Math.Cos(a) * rx, Math.Sin(a) * ry).Rotate(rotation));
        }
        return r;
    }

    /// <summary>Samples a circle as an implicitly closed polygon.</summary>
    /// <param name="c">Centre in drawing coordinates.</param>
    /// <param name="r">Radius in coordinate units.</param>
    /// <param name="segments">Number of vertices; at least three for a polygon.</param>
    /// <returns>Circle vertices without repeating the initial point.</returns>
    public static List<Vec2> Circle(Vec2 c, double r, int segments = 24) => Ellipse(c, r, r, 0, segments);

    /// <summary>Quadratic Bézier sampled with <paramref name="n"/> segments (includes both ends).</summary>
    /// <param name="a">Initial point.</param>
    /// <param name="ctrl">Quadratic control point.</param>
    /// <param name="b">Final point.</param>
    /// <param name="n">Positive number of parameter intervals.</param>
    /// <returns>n + 1 sampled points in increasing parameter order.</returns>
    public static List<Vec2> Quadratic(Vec2 a, Vec2 ctrl, Vec2 b, int n)
    {
        var r = new List<Vec2>(n + 1);
        for (int i = 0; i <= n; i++)
        {
            double t = (double)i / n;
            double u = 1 - t;
            r.Add(a * (u * u) + ctrl * (2 * u * t) + b * (t * t));
        }
        return r;
    }

    /// <summary>Offsets an open polyline to both sides with a per-vertex half width.</summary>
    /// <param name="pts">Centreline in drawing coordinates.</param>
    /// <param name="halfWidth">Per-vertex half-widths in coordinate units, aligned with the centreline.</param>
    /// <returns>Left and right paths ordered in the same direction as the centreline.</returns>
    public static (List<Vec2> left, List<Vec2> right) Tube(IReadOnlyList<Vec2> pts, IReadOnlyList<double> halfWidth)
    {
        var left = new List<Vec2>(pts.Count);
        var right = new List<Vec2>(pts.Count);
        Vec2 lastDir = new(0, -1);
        for (int i = 0; i < pts.Count; i++)
        {
            var a = pts[Math.Max(0, i - 1)];
            var b = pts[Math.Min(pts.Count - 1, i + 1)];
            var d = (b - a).Normalized();
            if (d == Vec2.Zero) d = lastDir;
            lastDir = d;
            var n = d.Perp;
            left.Add(pts[i] + n * halfWidth[i]);
            right.Add(pts[i] - n * halfWidth[i]);
        }
        return (left, right);
    }
}
