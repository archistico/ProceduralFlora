using ProceduralFlora.Processing;
namespace ProceduralFlora.Geometry;

/// <summary>Incremental 3D convex hull, adequate for the few hundred points used to build rocks.</summary>
public static class ConvexHull3D
{
    /// <summary>Oriented triangular face of an indexed point cloud.</summary>
    /// <param name="A">First vertex index.</param>
    /// <param name="B">Second vertex index.</param>
    /// <param name="C">Third vertex index; the order determines the normal.</param>
    public readonly record struct Face(int A, int B, int C);

    /// <summary>Constructs a triangular convex hull by incremental point insertion.</summary>
    /// <param name="pts">Input point cloud.</param>
    /// <param name="eps">Numerical tolerance used for hull visibility and degeneracy.</param>
    /// <returns>Outward-oriented triangular faces indexing the source points; empty for a degenerate initial hull.</returns>
    public static List<Face> Build(IReadOnlyList<Vec3> pts, double eps = 1e-7)
    {
        var faces = new List<Face>();
        int n = pts.Count;
        if (n < 4) return faces;

        // initial tetrahedron from extreme / non-degenerate points
        int i0 = 0, i1 = -1, i2 = -1, i3 = -1;
        for (int i = 1; i < n; i++) if (pts[i].X < pts[i0].X) i0 = i;
        double best = -1;
        for (int i = 0; i < n; i++) { double d = pts[i].DistanceSquaredTo(pts[i0]); if (d > best) { best = d; i1 = i; } }
        best = -1;
        for (int i = 0; i < n; i++)
        {
            WorkCancellation.Check();
            double a = (pts[i1] - pts[i0]).Cross(pts[i] - pts[i0]).LengthSquared;
            if (a > best) { best = a; i2 = i; }
        }
        var nrm = (pts[i1] - pts[i0]).Cross(pts[i2] - pts[i0]);
        best = -1;
        for (int i = 0; i < n; i++)
        {
            WorkCancellation.Check();
            double v = Math.Abs(nrm.Dot(pts[i] - pts[i0]));
            if (v > best) { best = v; i3 = i; }
        }
        if (best < eps || i1 < 0 || i2 < 0 || i3 < 0) return faces;

        void AddOriented(int a, int b, int c, int opposite)
        {
            var fn = (pts[b] - pts[a]).Cross(pts[c] - pts[a]);
            if (fn.Dot(pts[opposite] - pts[a]) > 0) faces.Add(new Face(a, c, b));
            else faces.Add(new Face(a, b, c));
        }
        AddOriented(i0, i1, i2, i3);
        AddOriented(i0, i1, i3, i2);
        AddOriented(i0, i2, i3, i1);
        AddOriented(i1, i2, i3, i0);

        var used = new HashSet<int> { i0, i1, i2, i3 };
        var visible = new List<int>();
        var edges = new HashSet<(int, int)>();
        for (int p = 0; p < n; p++)
        {
            WorkCancellation.Check();
            if (used.Contains(p)) continue;
            visible.Clear();
            for (int f = 0; f < faces.Count; f++)
            {
                WorkCancellation.Check();
                var fc = faces[f];
                var fn = (pts[fc.B] - pts[fc.A]).Cross(pts[fc.C] - pts[fc.A]);
                double len = fn.Length;
                if (len < 1e-14) continue;
                if (fn.Dot(pts[p] - pts[fc.A]) / len > eps) visible.Add(f);
            }
            if (visible.Count == 0) continue;
            edges.Clear();
            foreach (int f in visible)
            {
                WorkCancellation.Check();
                var fc = faces[f];
                edges.Add((fc.A, fc.B)); edges.Add((fc.B, fc.C)); edges.Add((fc.C, fc.A));
            }
            var horizon = edges.Where(e => !edges.Contains((e.Item2, e.Item1))).ToList();
            for (int k = visible.Count - 1; k >= 0; k--) faces.RemoveAt(visible[k]);
            foreach (var (u, v) in horizon) faces.Add(new Face(u, v, p));
        }
        return faces;
    }
}
