namespace ProceduralFlora.Geometry;

/// <summary>Closed polygon (implicitly closed: last point connects to the first) with cached bounds.</summary>
public sealed class Polygon
{
    /// <summary>Ordered ring vertices, implicitly closed; do not mutate after construction.</summary>
    public Vec2[] Points { get; }
    /// <summary>Cached axis-aligned bounds in polygon coordinate units.</summary>
    public BBox Bounds { get; }

    /// <summary>Creates an implicitly closed polygon and computes its bounds.</summary>
    /// <param name="points">Ordered ring vertices, without a repeated closing vertex; do not mutate a supplied array after construction.</param>
    public Polygon(IEnumerable<Vec2> points)
    {
        Points = points as Vec2[] ?? points.ToArray();
        Bounds = BBox.From(Points);
    }

    /// <summary>Number of stored ring vertices, excluding any implicit closing edge.</summary>
    public int Count => Points.Length;

    /// <summary>Even-odd point in polygon test.</summary>
    /// <param name="p">Point in the polygon coordinate system.</param>
    /// <returns>True for points classified inside; use the clipping boundary test for explicit edge ownership.</returns>
    public bool Contains(Vec2 p)
    {
        if (!Bounds.Contains(p)) return false;
        bool inside = false;
        var pts = Points;
        for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
        {
            var a = pts[i];
            var b = pts[j];
            if ((a.Y > p.Y) != (b.Y > p.Y))
            {
                double x = (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X;
                if (p.X < x) inside = !inside;
            }
        }
        return inside;
    }

    /// <summary>Computes the oriented polygon area using the shoelace formula.</summary>
    /// <returns>Signed area in squared coordinate units; sign depends on vertex winding.</returns>
    public double SignedArea()
    {
        double a = 0;
        for (int i = 0, j = Points.Length - 1; i < Points.Length; j = i++)
            a += Points[j].X * Points[i].Y - Points[i].X * Points[j].Y;
        return a / 2;
    }

    /// <summary>Creates a translated polygon without changing the source.</summary>
    /// <param name="d">Translation vector.</param>
    /// <returns>New polygon with translated vertices and bounds.</returns>
    public Polygon Translate(Vec2 d) => new(Points.Select(p => p + d));

    /// <summary>Closed polyline (first point repeated at the end), handy for strokes.</summary>
    /// <returns>New list with the first point repeated at the end if nonempty.</returns>
    public List<Vec2> ToClosedPolyline()
    {
        var l = new List<Vec2>(Points.Length + 1);
        l.AddRange(Points);
        if (Points.Length > 0) l.Add(Points[0]);
        return l;
    }
}
