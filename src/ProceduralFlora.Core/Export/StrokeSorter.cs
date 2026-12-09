using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Export;

/// <summary>
/// Greedy nearest-neighbour ordering of strokes (with reversal) to reduce pen travel,
/// in the spirit of linedraw's strokesort. Uses a uniform grid to stay fast on large drawings.
/// </summary>
public static class StrokeSorter
{
    /// <summary>Reorders and optionally reverses strokes to reduce pen-up travel.</summary>
    /// <param name="strokes">Source strokes to order.</param>
    /// <returns>Ordered list of strokes for plotter traversal.</returns>
    public static List<Stroke> Sort(IReadOnlyList<Stroke> strokes)
    {
        int n = strokes.Count;
        var result = new List<Stroke>(n);
        if (n == 0) return result;
        var bounds = BBox.Empty;
        foreach (var s in strokes) bounds = bounds.Union(s.Bounds);
        double cell = Math.Max(1e-3, Math.Sqrt(Math.Max(1e-6, bounds.Width * bounds.Height) / n) * 2);
        var grid = new Dictionary<(int, int), List<int>>();
        (int, int) Key(Vec2 p) => ((int)Math.Floor((p.X - bounds.MinX) / cell), (int)Math.Floor((p.Y - bounds.MinY) / cell));
        void Put(Vec2 p, int i)
        {
            var k = Key(p);
            if (!grid.TryGetValue(k, out var l)) grid[k] = l = [];
            l.Add(i);
        }
        for (int i = 0; i < n; i++)
        {
            Put(strokes[i].Points[0], i);
            Put(strokes[i].Points[^1], i);
        }
        var used = new bool[n];
        var pen = new Vec2(bounds.MinX, bounds.MinY);
        int remaining = n;
        int maxRing = (int)(Math.Max(bounds.Width, bounds.Height) / cell) + 2;
        while (remaining > 0)
        {
            WorkCancellation.Check();
            int best = -1;
            bool reverse = false;
            double bestD = double.MaxValue;
            var (kx, ky) = Key(pen);
            for (int ring = 0; ring <= maxRing; ring++)
            {
                WorkCancellation.Check();
                for (int dx = -ring; dx <= ring; dx++)
                // Visit only the perimeter, retaining the original dx/dy traversal order.
                for (int dy = -ring; dy <= ring; dy += Math.Abs(dx) == ring ? 1 : 2 * ring)
                {
                    if (!grid.TryGetValue((kx + dx, ky + dy), out var l)) continue;
                    foreach (int i in l)
                    {
                        if (used[i]) continue;
                        double d0 = (strokes[i].Points[0] - pen).LengthSquared;
                        double d1 = (strokes[i].Points[^1] - pen).LengthSquared;
                        if (d0 < bestD) { bestD = d0; best = i; reverse = false; }
                        if (d1 < bestD) { bestD = d1; best = i; reverse = true; }
                    }
                }
                // Any unvisited endpoint is at least ring * cell away.
                if (best >= 0 && Math.Sqrt(bestD) < ring * cell) break;
            }
            if (best < 0)
            {
                for (int i = 0; i < n; i++) if (!used[i]) { best = i; break; }
            }
            used[best] = true;
            remaining--;
            var s = strokes[best];
            if (reverse)
            {
                var pts = new List<Vec2>(s.Points);
                pts.Reverse();
                s = new Stroke(pts, s.Kind, s.Boundary);
            }
            result.Add(s);
            pen = s.Points[^1];
        }
        return result;
    }
}
