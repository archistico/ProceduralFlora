using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.CurvedMassLab;

/// <summary>Vector approximation of the projected solid using convex hulls of adjacent sampled rings.
/// The complete mass is never convexified. Vertical interval unions retain resolved concavities;
/// disconnected intervals are rejected rather than silently filled.</summary>
internal static class Projection
{
    internal sealed record Result(Vec2[] Contour, double Area, double Width, double Height);

    /// <summary>Builds a sampled outline in camera coordinates. No raster, lighting or texture is used.</summary>
    internal static Result Build(CurvedMass mass, Camera camera, int latitudes, int angles, int columns) => Build(mass.Axis, mass.Surface, camera, latitudes, angles, columns);

    /// <summary>Projects any sampled closed axial solid using the same diagnostic algorithm.</summary>
    internal static Result Build(Func<double,Vec3> axis, Func<double,double,Vec3> surface, Camera camera, int latitudes, int angles, int columns)
    {
        var rings = new Vec2[latitudes + 1][];
        for (int i = 0; i <= latitudes; i++)
        {
            double phi = Math.PI * i / latitudes;
            rings[i] = i == 0 || i == latitudes
                ? [camera.Project(axis(i == 0 ? 1 : -1))]
                : Enumerable.Range(0, angles).Select(j => camera.Project(surface(phi, 2 * Math.PI * j / angles))).ToArray();
        }
        var slabs = Enumerable.Range(0, latitudes).Select(i => Hull(rings[i].Concat(rings[i + 1]))).Where(p => p.Length >= 3).ToArray();
        if (slabs.Length == 0) throw new InvalidOperationException("Degenerate projection.");
        var spans = slabs.Select(p => (Polygon:p, Min:p.Min(q=>q.X), Max:p.Max(q=>q.X))).ToArray();
        double min = spans.Min(s => s.Min), max = spans.Max(s => s.Max);
        var low = new List<Vec2>(); var high = new List<Vec2>();
        for (int k = 0; k <= columns; k++)
        {
            double x = k == columns ? max : min + (max - min) * k / columns;
            var intervals = new List<(double Lo, double Hi)>();
            foreach (var span in spans)
            {
                if (x < span.Min - 1e-9 || x > span.Max + 1e-9) continue;
                var ys = new List<double>();
                var p = span.Polygon;
                for (int j = 0; j < p.Length; j++)
                {
                    var a = p[j]; var b = p[(j + 1) % p.Length];
                    if (Math.Abs(b.X - a.X) < 1e-10)
                    {
                        if (Math.Abs(x - a.X) < 1e-9) { ys.Add(a.Y); ys.Add(b.Y); }
                    }
                    else
                    {
                        double t = (x - a.X) / (b.X - a.X);
                        if (t >= -1e-9 && t <= 1 + 1e-9) ys.Add(a.Y + Math.Clamp(t, 0, 1) * (b.Y - a.Y));
                    }
                }
                if (ys.Count > 0) intervals.Add((ys.Min(),ys.Max()));
            }
            if (intervals.Count == 0) throw new InvalidOperationException("Missing projection interval.");
            intervals.Sort((a,b) => a.Lo.CompareTo(b.Lo));
            double lo = intervals[0].Lo, hi = intervals[0].Hi;
            foreach (var interval in intervals)
            {
                if (interval.Lo > hi + 1e-7) throw new InvalidOperationException("Multiple disjoint projection intervals; outline model is insufficient.");
                hi = Math.Max(hi,interval.Hi);
            }
            low.Add(new(x,lo)); high.Add(new(x,hi));
        }
        var contour = low.Concat(high.AsEnumerable().Reverse()).ToArray();
        double area = Math.Abs(contour.Select((p,i)=>p.Cross(contour[(i+1)%contour.Length])).Sum()) / 2;
        if (!double.IsFinite(area) || area <= 0) throw new InvalidOperationException("Invalid projected area.");
        return new(contour,area,max-min,contour.Max(p=>p.Y)-contour.Min(p=>p.Y));
    }

    /// <summary>Monotone-chain hull of one short slab, not of the entire non-convex mass.</summary>
    private static Vec2[] Hull(IEnumerable<Vec2> input)
    {
        var sorted = input.Distinct().OrderBy(p=>p.X).ThenBy(p=>p.Y).ToArray();
        if (sorted.Length <= 2) return sorted;
        var h = new List<Vec2>();
        void Append(Vec2 p, int floor)
        {
            while (h.Count >= floor + 2 && (h[^1]-h[^2]).Cross(p-h[^1]) <= 0) h.RemoveAt(h.Count-1);
            h.Add(p);
        }
        foreach(var p in sorted) Append(p,0);
        int lower = h.Count;
        for(int i=sorted.Length-2;i>=0;i--)
        {
            var p=sorted[i];
            while(h.Count>=lower+1 && (h[^1]-h[^2]).Cross(p-h[^1])<=0) h.RemoveAt(h.Count-1);
            h.Add(p);
        }
        h.RemoveAt(h.Count-1);
        return h.ToArray();
    }

    /// <summary>Exact area of an undeformed orthographically projected ellipsoid.</summary>
    internal static double EllipsoidArea(CurvedMass m, Camera camera)
    {
        double Dot(Vec3 a, Vec3 b) => m.A*m.A*a.X*b.X + m.B*m.B*a.Y*b.Y + m.C*m.C*a.Z*b.Z;
        return Math.PI*Math.Sqrt(Dot(camera.Right,camera.Right)*Dot(camera.Up,camera.Up)-Math.Pow(Dot(camera.Right,camera.Up),2));
    }
}
