using ProceduralFlora.Processing;

namespace ProceduralFlora.Geometry;

/// <summary>Partitions the projected interior of a foliage mass into a few tonal facets, without changing its outline or occluder.</summary>
public static class FacetedHatch
{
    /// <summary>A convex support cell, a sample inside the original foliage polygon, and its local graphical tone and direction.</summary>
    /// <param name="Site">Sample point in drawing coordinates.</param>
    /// <param name="Cell">Convex Voronoi support, which must still be clipped to the original silhouette.</param>
    /// <param name="Tone">Sampled surface darkness.</param>
    /// <param name="Angle">Undirected hatch angle in radians.</param>
    public sealed record Facet(Vec2 Site, Polygon Cell, double Tone, double Angle);

    /// <summary>Produces a small, deterministic set of support cells aligned to the projected mass.</summary>
    /// <param name="poly">Original foliage boundary; never changed.</param>
    /// <param name="tone">Existing world-space lighting/contact evaluator in projected coordinates.</param>
    /// <param name="spacing">Effective positive hatch spacing in drawing units.</param>
    /// <param name="axis">Projected structural axis or principal direction in radians.</param>
    /// <returns>Three to five facets, or an empty list when the region is too small or unsuitable.</returns>
    public static List<Facet> Build(Polygon poly, Func<Vec2, double> tone, double spacing, double axis)
    {
        if (poly.Count < 3 || !double.IsFinite(spacing) || spacing <= 0 || !double.IsFinite(axis)) return [];
        var b = poly.Bounds;
        if (Math.Min(b.Width, b.Height) < 5 * spacing) return [];
        var center = b.Center;
        var u = Vec2.FromAngle(axis); var v = u.Perp;
        double loU = double.PositiveInfinity, hiU = double.NegativeInfinity;
        double loV = double.PositiveInfinity, hiV = double.NegativeInfinity;
        foreach (var point in poly.Points)
        {
            WorkCancellation.Check();
            var d = point - center;
            double x = d.Dot(u), y = d.Dot(v);
            loU = Math.Min(loU, x); hiU = Math.Max(hiU, x);
            loV = Math.Min(loV, y); hiV = Math.Max(hiV, y);
        }
        // Asymmetric layout avoids a regular fan or a conspicuous triangular mesh.
        var sites = new List<Vec2>();
        (double U, double V)[] pattern = [(0.23,0.28), (0.73,0.22), (0.46,0.48), (0.24,0.76), (0.77,0.73)];
        foreach (var (x, y) in pattern)
        {
            var site = center + u * (loU + (hiU - loU) * x) + v * (loV + (hiV - loV) * y);
            if (poly.Contains(site) && sites.All(other => other.DistanceTo(site) >= spacing)) sites.Add(site);
        }
        if (sites.Count < 3) return [];
        var result = new List<Facet>();
        for (int i = 0; i < sites.Count; i++)
        {
            WorkCancellation.Check();
            var site = sites[i];
            List<Vec2> cell = [new(b.MinX,b.MinY), new(b.MaxX,b.MinY), new(b.MaxX,b.MaxY), new(b.MinX,b.MaxY)];
            for (int j = 0; j < sites.Count; j++)
                if (i != j) cell = HalfPlane(cell, site, sites[j]);
            if (cell.Count < 3) return [];
            // Graphic orientation varies between facets, constrained around the structural axis.
            double local = axis + Math.Clamp((site - center).Dot(v) / Math.Max(hiV - loV, spacing), -0.5, 0.5) * 1.4;
            double darkness = Math.Clamp(tone(site), 0, 1);
            result.Add(new Facet(site, new Polygon(cell), darkness, local));
        }
        return result;
    }

    /// <summary>Clips a convex support cell to the half-plane nearer the retained site.</summary>
    /// <param name="ring">Convex cell in drawing coordinates.</param>
    /// <param name="site">Retained site.</param>
    /// <param name="other">Competing site.</param>
    /// <returns>Convex clipped ring with implicit closure.</returns>
    private static List<Vec2> HalfPlane(List<Vec2> ring, Vec2 site, Vec2 other)
    {
        var result = new List<Vec2>();
        var normal = (other - site).Normalized();
        var mid = (site + other) / 2;
        for (int i = 0; i < ring.Count; i++)
        {
            var a = ring[i]; var b = ring[(i + 1) % ring.Count];
            double da = (a - mid).Dot(normal), db = (b - mid).Dot(normal);
            if (da <= 0) result.Add(a);
            if ((da < 0 && db > 0) || (da > 0 && db < 0))
                result.Add(Vec2.Lerp(a, b, da / (da - db)));
        }
        return result;
    }

    /// <summary>Hatches one support cell at constant tone and clips every resulting stroke to the actual organic contour.</summary>
    /// <param name="poly">Original possibly concave foliage boundary.</param>
    /// <param name="facet">Support cell and tonal parameters.</param>
    /// <param name="spacing">Positive nominal hatch spacing.</param>
    /// <returns>Clipped hatch strokes; no artificial bridges across concavities.</returns>
    public static List<List<Vec2>> Lines(Polygon poly, Facet facet, double spacing)
    {
        var result = new List<List<Vec2>>();
        foreach (var layer in new Hatching.ToneLayer[] { new(.32,0,0), new(.57,0,.5), new(.79,65*Math.PI/180,0) })
        {
            if (facet.Tone < layer.Threshold) break;
            foreach (var line in Hatching.Lines(facet.Cell, facet.Angle + layer.AngleOffset, 2 * spacing, layer.Phase * 2 * spacing))
            {
                WorkCancellation.Check();
                result.AddRange(Clip.Inside(line, poly).Where(piece => PolyOps.Length(piece) >= .5 * spacing));
            }
        }
        return result;
    }

    /// <summary>Draws shared straight facet edges only where neighbouring samples differ sufficiently in tone.</summary>
    /// <param name="poly">Original organic boundary used for exact clipping.</param>
    /// <param name="facets">Cells returned by Build, in their original order.</param>
    /// <param name="spacing">Positive nominal hatch spacing used for minimum seam length.</param>
    /// <returns>Unique internal graphical seams; never a replacement exterior boundary.</returns>
    public static List<List<Vec2>> Seams(Polygon poly, IReadOnlyList<Facet> facets, double spacing)
    {
        var result = new List<List<Vec2>>();
        double tolerance = 1e-8 * Math.Max(1, Math.Max(poly.Bounds.Width, poly.Bounds.Height));
        for (int i = 0; i < facets.Count; i++)
        for (int j = i + 1; j < facets.Count; j++)
        {
            WorkCancellation.Check();
            var a = facets[i]; var b = facets[j];
            if (Math.Abs(a.Tone - b.Tone) < .14) continue;
            var mid = (a.Site + b.Site) / 2;
            var normal = (b.Site - a.Site).Normalized();
            for (int k = 0; k < a.Cell.Count; k++)
            {
                var p = a.Cell.Points[k]; var q = a.Cell.Points[(k + 1) % a.Cell.Count];
                if (Math.Abs((p - mid).Dot(normal)) > tolerance || Math.Abs((q - mid).Dot(normal)) > tolerance) continue;
                result.AddRange(Clip.Inside([p,q], poly).Where(piece => PolyOps.Length(piece) >= 1.4 * spacing));
            }
        }
        return result;
    }
}
