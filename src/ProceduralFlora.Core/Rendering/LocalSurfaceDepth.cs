using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;

namespace ProceduralFlora.Rendering;

/// <summary>Camera-space parabolic cap used as a bounded depth proxy inside an existing projected occluder.
/// The polygon remains the exact coverage mask; the cap is not a reconstructed botanical solid.</summary>
/// <remarks>Construct with finite coordinates, finite base depth and nonnegative finite thickness.</remarks>
/// <param name="Center">Projected mass centre in drawing units.</param>
/// <param name="UnitX">Change in normalized ellipse coordinates per drawing unit along screen X.</param>
/// <param name="UnitY">Change in normalized ellipse coordinates per drawing unit along screen Y.</param>
/// <param name="BaseDepth">World centre depth; larger values are nearer the camera.</param>
/// <param name="Thickness">Positive depth from the cap rim to its centre, in drawing units.</param>
public readonly record struct SurfaceDepthProfile(Vec2 Center, Vec2 UnitX, Vec2 UnitY, double BaseDepth, double Thickness)
{
    /// <summary>Squared normalized elliptical distance from the centre.</summary>
    /// <param name="point">Projected position.</param>
    /// <returns>Squared elliptical radius, one at the reference rim.</returns>
    public double RadiusSquared(Vec2 point)
    {
        var d = point - Center;
        return (UnitX * d.X + UnitY * d.Y).LengthSquared;
    }

    /// <summary>Front depth of the cap, clamped to its base outside the reference ellipse.</summary>
    /// <param name="point">Position inside the item's actual projected polygon.</param>
    /// <returns>Approximate local front depth.</returns>
    public double At(Vec2 point) => BaseDepth + Thickness * Math.Max(0, 1 - RadiusSquared(point));

    /// <summary>Uniformly transforms both projected position and camera depth around an element's base.</summary>
    /// <param name="pivot">Projected element base.</param>
    /// <param name="depthPivot">Camera depth of the base.</param>
    /// <param name="scale">Positive uniform growth scale.</param>
    /// <returns>Profile aligned with the scaled occluder.</returns>
    public SurfaceDepthProfile Scale(Vec2 pivot, double depthPivot, double scale) => new(
        pivot + (Center - pivot) * scale, UnitX / scale, UnitY / scale,
        depthPivot + (BaseDepth - depthPivot) * scale, Thickness * scale);
}

/// <summary>Vector visibility partitioning with local depth caps and scalar fallback for unsupported geometry.
/// Within each elliptical branch, the depth difference along a segment is quadratic.</summary>
public static class LocalSurfaceDepth
{
    private const double DepthTolerance = 1e-8;

    /// <summary>Clips a stroke against one projected occluder, comparing local camera depth inside it.</summary>
    /// <param name="stroke">Source stroke; semantic classification is preserved.</param>
    /// <param name="source">Owner of the source stroke.</param>
    /// <param name="occluder">Potential covering item.</param>
    /// <param name="polygon">One actual coverage polygon of the occluder.</param>
    /// <param name="laterWinsTie">True if the occluder follows the source in stable scalar order.</param>
    /// <returns>Surviving contiguous vector fragments, or the original untouched stroke.</returns>
    public static List<Stroke> Visible(Stroke stroke, DepthItem source, DepthItem occluder, Polygon polygon, bool laterWinsTie)
    {
        if (polygon.Count < 3 || !BoundaryGeometry.Intersects(stroke.Bounds, polygon.Bounds)) return [stroke];
        double sourceMin = source.SurfaceDepth?.BaseDepth ?? source.Depth;
        double sourceMax = sourceMin + (source.SurfaceDepth?.Thickness ?? 0);
        double frontMin = occluder.SurfaceDepth?.BaseDepth ?? occluder.Depth;
        double frontMax = frontMin + (occluder.SurfaceDepth?.Thickness ?? 0);
        double threshold = laterWinsTie ? -DepthTolerance : DepthTolerance;
        if (frontMax - sourceMin <= threshold) return [stroke];
        if (frontMin - sourceMax > threshold)
            return Drawing.OccludeList([stroke], polygon);

        var result = new List<List<Vec2>>();
        List<Vec2>? current = null;
        var polygonCuts = new List<double>();
        var capCuts = new List<double>();
        var depthCuts = new List<double>();
        bool removed = false;
        for (int i = 1; i < stroke.Points.Count; i++)
        {
            WorkCancellation.Check();
            var a = stroke.Points[i - 1]; var b = stroke.Points[i];
            if (BoundaryGeometry.Near(a, b)) continue;
            var intervals = new List<(Vec2 A, Vec2 B, bool Hidden)>();
            void Add(Vec2 p, Vec2 q, bool hidden)
            {
                // Collapse subdivisions that do not alter visibility on this original segment.
                if (intervals.Count > 0 && intervals[^1].Hidden == hidden)
                    intervals[^1] = (intervals[^1].A, q, hidden);
                else intervals.Add((p, q, hidden));
            }
            polygonCuts.Clear();
            BoundaryGeometry.AddCuts(a, b, polygon, polygonCuts);
            foreach (var (p, q) in BoundaryGeometry.Intervals(a, b, polygonCuts))
            {
                var mid = Vec2.Lerp(p, q, .5);
                if (!polygon.Contains(mid) && !BoundaryGeometry.TryBoundaryDirection(polygon, mid, out _))
                { Add(p, q, false); continue; }
                capCuts.Clear();
                if (source.SurfaceDepth is { } s) AddRoots(t => s.RadiusSquared(Vec2.Lerp(p,q,t)) - 1, capCuts);
                if (occluder.SurfaceDepth is { } f) AddRoots(t => f.RadiusSquared(Vec2.Lerp(p,q,t)) - 1, capCuts);
                foreach (var (u, v) in BoundaryGeometry.Intervals(p, q, capCuts))
                {
                    double Difference(double t)
                    {
                        var x = Vec2.Lerp(u,v,t);
                        return (occluder.SurfaceDepth?.At(x) ?? occluder.Depth) -
                            (source.SurfaceDepth?.At(x) ?? source.Depth) - threshold;
                    }
                    depthCuts.Clear();
                    AddRoots(Difference, depthCuts);
                    foreach (var (x,y) in BoundaryGeometry.Intervals(u,v,depthCuts))
                    {
                        var centre = Vec2.Lerp(x,y,.5);
                        bool hidden = (occluder.SurfaceDepth?.At(centre) ?? occluder.Depth) -
                            (source.SurfaceDepth?.At(centre) ?? source.Depth) > threshold;
                        Add(x,y,hidden);
                    }
                }
            }
            foreach (var (p,q,hidden) in intervals)
            {
                if (hidden) { removed = true; current = null; continue; }
                if (current is null || !BoundaryGeometry.Near(current[^1],p))
                { current = [p]; result.Add(current); }
                current.Add(q);
            }
        }
        if (!removed) return [stroke];
        if (stroke.IsClosed && result.Count > 1 && BoundaryGeometry.Near(result[^1][^1],result[0][0]))
        { result[^1].AddRange(result[0].Skip(1)); result.RemoveAt(0); }
        return result.Select(p => new Stroke(p,stroke.Kind,stroke.Boundary)).ToList();
    }

    /// <summary>Finds roots in the open unit interval of a quadratic reconstructed from three samples.
    /// Used only on intervals where the clamped cap is a single polynomial, including constant and linear cases.</summary>
    /// <param name="value">Quadratic evaluated at normalized segment positions.</param>
    /// <param name="cuts">Destination for finite interior root parameters.</param>
    private static void AddRoots(Func<double,double> value, List<double> cuts)
    {
        double c = value(0), end = value(1), mid = value(.5);
        double a = 2 * (c + end - 2 * mid), b = end - c - a;
        double scale = Math.Max(Math.Abs(a), Math.Max(Math.Abs(b), Math.Abs(c)));
        if (!(scale > 0) || !double.IsFinite(scale)) return;
        a /= scale; b /= scale; c /= scale;
        void Add(double t) { if (t > 0 && t < 1 && double.IsFinite(t)) cuts.Add(t); }
        if (Math.Abs(a) <= 1e-13)
        {
            if (Math.Abs(b) > 1e-13) Add(-c/b);
            return;
        }
        double d = b*b - 4*a*c;
        if (d < 0) return;
        double q = -.5 * (b + Math.CopySign(Math.Sqrt(d), b));
        if (q == 0) { Add(-b/(2*a)); return; }
        Add(q/a); Add(c/q);
    }
}
