using ProceduralFlora.Processing;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Scene;

/// <summary>
/// Hatches the union of many shadow polygons lying on the ground. Instead of computing a polygon union,
/// hatch lines are resampled and split with a point predicate (fishdraw's binclip technique).
/// </summary>
public static class ShadowHatcher
{
    /// <summary>Samples hatch lines against the union of ground footprints and projects their retained fragments.</summary>
    /// <param name="groundPolys">Shadow footprints in ground-plane X/Z coordinates.</param>
    /// <param name="camera">Camera used to project the hatch strokes onto the drawing.</param>
    /// <param name="spacing">Desired separation between hatch lines in drawing units.</param>
    /// <param name="screenAngle">Direction of the hatch lines on screen (radians, y down); null keeps the default −45°.</param>
    /// <returns>Projected shadow strokes, or an empty list for no footprints or an invalid hatch angle or spacing.</returns>
    public static List<Stroke> Hatch(List<Polygon> groundPolys, Camera camera, double spacing, double? screenAngle = null)
    {
        var result = new List<Stroke>();
        if (groundPolys.Count == 0 || !double.IsFinite(spacing) || spacing <= 0 ||
            (screenAngle is double angle && !double.IsFinite(angle))) return result;

        var bounds = BBox.Empty;
        foreach (var p in groundPolys) bounds = bounds.Union(p.Bounds);
        double cell = Math.Max(4, Math.Sqrt(bounds.Width * bounds.Height / Math.Max(1, groundPolys.Count)));
        var grid = new Dictionary<(int, int), List<Polygon>>();
        foreach (var poly in groundPolys)
        {
            WorkCancellation.Check();
            var b = poly.Bounds;
            for (int gx = (int)Math.Floor(b.MinX / cell); gx <= (int)Math.Floor(b.MaxX / cell); gx++)
            for (int gy = (int)Math.Floor(b.MinY / cell); gy <= (int)Math.Floor(b.MaxY / cell); gy++)
            {
                WorkCancellation.Check();
                if (!grid.TryGetValue((gx, gy), out var l)) grid[(gx, gy)] = l = [];
                l.Add(poly);
            }
        }

        bool Inside(Vec2 p)
        {
            if (!grid.TryGetValue(((int)Math.Floor(p.X / cell), (int)Math.Floor(p.Y / cell)), out var l)) return false;
            foreach (var poly in l) if (poly.Contains(p)) return true;
            return false;
        }

        // hatch direction chosen in screen space so it reads well in every view
        double a = screenAngle ?? -Math.PI / 4;
        var w = camera.Right * Math.Cos(a) - camera.Up * Math.Sin(a);
        var d = new Vec2(w.X, w.Z).Length > 1e-6 ? new Vec2(w.X, w.Z).Normalized() : Vec2.FromAngle(-Math.PI / 4);
        var n = d.Perp;
        // the ground plane is projected by the camera: hatch in ground coordinates whose image is regular on screen
        var bb = bounds.Inflate(1);
        double sample = Math.Max(0.25, spacing * 0.35);
        Span<Vec2> corners = [new(bb.MinX, bb.MinY), new(bb.MaxX, bb.MinY), new(bb.MaxX, bb.MaxY), new(bb.MinX, bb.MaxY)];
        double nMin = double.MaxValue, nMax = double.MinValue, dMin = double.MaxValue, dMax = double.MinValue;
        foreach (var c in corners)
        {
            WorkCancellation.Check();
            nMin = Math.Min(nMin, c.Dot(n)); nMax = Math.Max(nMax, c.Dot(n));
            dMin = Math.Min(dMin, c.Dot(d)); dMax = Math.Max(dMax, c.Dot(d));
        }
        // ground spacing compensates for the foreshortening of oblique views
        double groundSpacing = spacing / Math.Max(0.35, Math.Sqrt(Math.Abs(camera.Toward.Y)));
        double first = Math.Ceiling(nMin / groundSpacing) * groundSpacing;
        if (!double.IsFinite(groundSpacing) || !double.IsFinite(first) || !double.IsFinite(nMax) ||
            first + groundSpacing <= first || nMax + groundSpacing <= nMax) return result;
        for (double o = first; o <= nMax; o += groundSpacing)
        {
            WorkCancellation.Check();
            var line = PolyOps.Resample([n * o + d * dMin, n * o + d * dMax], sample);
            foreach (var piece in Clip.ByPredicate(line, Inside))
            {
                WorkCancellation.Check();
                var simplified = PolyOps.Simplify(piece, 0.01);
                var screen = simplified.Select(g => camera.Project(new Vec3(g.X, 0, g.Y))).ToList();
                result.Add(new Stroke(screen, StrokeKind.Shadow));
            }
        }
        return result;
    }
}

/// <summary>Builds ground-line strokes for elevation drawings.</summary>
public static class Ground
{
    /// <summary>Ground line for elevations, with small grass glyphs and short dashes underneath.</summary>
    /// <param name="content">Nonempty finite projected content bounds.</param>
    /// <param name="rng">Deterministic ground-decoration stream.</param>
    /// <param name="scale">Finite positive paper-scale factor.</param>
    /// <returns>Ground baseline and decorative strokes in drawing units.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Invalid scale or bounds, or a non-progressing/excessive baseline grid.</exception>
    public static List<Stroke> Elevation(BBox content, Rng rng, double scale = 1)
    {
        var strokes = new List<Stroke>();
        if (!double.IsFinite(scale) || scale <= 0) throw new ArgumentOutOfRangeException(nameof(scale));
        if (content.IsEmpty || !double.IsFinite(content.MinX) || !double.IsFinite(content.MaxX) ||
            !double.IsFinite(content.MinY) || !double.IsFinite(content.MaxY)) throw new ArgumentOutOfRangeException(nameof(content));
        double margin = Math.Max(10 * scale, content.Width * 0.12);
        double x0 = content.MinX - margin, x1 = content.MaxX + margin;
        var line = new List<Vec2>();
        double step = 2 * scale;
        if (!double.IsFinite(x0) || !double.IsFinite(x1) || !double.IsFinite(step) ||
            x0 + step <= x0 || x1 + step <= x1 || (x1 - x0) / step > 1_000_000)
            throw new ArgumentOutOfRangeException(nameof(scale), "Ground baseline grid is not representable or is too dense.");
        for (double x = x0; x <= x1; x += step)
        {
            WorkCancellation.Check();
            line.Add(new Vec2(x, rng.Range(-0.08, 0.08) * scale));
        }
        strokes.Add(new Stroke(line, StrokeKind.Ground));

        // short dashes below the line (soil texture), denser near the middle
        double w = x1 - x0;
        int dashes = (int)(w / (3 * scale));
        for (int i = 0; i < dashes; i++)
        {
            WorkCancellation.Check();
            double x = rng.Range(x0, x1);
            double t = Math.Abs((x - (x0 + x1) / 2) / (w / 2));
            if (rng.Next() < t * 0.8) continue;
            double y = rng.Range(0.8, 3.0) * (1 + rng.Next()) * scale;
            double l = rng.Range(0.8, 2.6) * scale;
            strokes.Add(new Stroke([new Vec2(x, y), new Vec2(x + l, y)], StrokeKind.Hatch));
        }
        // grass tufts on the line
        int tufts = (int)(w / (9 * scale));
        for (int i = 0; i < tufts; i++)
        {
            WorkCancellation.Check();
            double x = rng.Range(x0, x1);
            int blades = rng.Int(2, 4);
            for (int b = 0; b < blades; b++)
            {
                WorkCancellation.Check();
                double h = rng.Range(0.8, 2.2) * scale;
                double lean = rng.Range(-0.8, 0.8) * scale;
                double bx = x + b * 0.3 * scale;
                strokes.Add(new Stroke(PolyOps.Quadratic(new Vec2(bx, 0), new Vec2(bx + lean * 0.3, -h * 0.6), new Vec2(bx + lean, -h), 3), StrokeKind.Detail));
            }
        }
        return strokes;
    }
}
