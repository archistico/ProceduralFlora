using ProceduralFlora.Processing;

namespace ProceduralFlora.Geometry;

/// <summary>Deterministic local direction and graduated vector layers for architectural engraving.</summary>
public static class EngravingHatch
{
    /// <summary>Finds the principal axis of the projected polygon boundary, weighted by edge length.</summary>
    /// <param name="polygon">Projected region, with implicit ring closure.</param>
    /// <param name="fallback">Orientation in radians for isotropic or degenerate regions.</param>
    /// <returns>Undirected axis angle in radians; invariant to ring winding and edge subdivision.</returns>
    /// <remarks>Integrates the first and second moments of each linear segment. This describes the projected region,
    /// not the exact tangent field of a curved three-dimensional surface. Nearly circular regions use the fallback.</remarks>
    public static double PrincipalAngle(Polygon polygon, double fallback)
    {
        if (polygon.Count < 3) return fallback;
        var center = polygon.Bounds.Center;
        double weight = 0, x = 0, y = 0, xx = 0, yy = 0, xy = 0;
        for (int i = 0; i < polygon.Count; i++)
        {
            WorkCancellation.Check();
            var a = polygon.Points[i] - center;
            var b = polygon.Points[(i + 1) % polygon.Count] - center;
            double w = (b - a).Length;
            if (w <= 0) continue;
            weight += w;
            x += w * (a.X + b.X) / 2;
            y += w * (a.Y + b.Y) / 2;
            xx += w * (a.X * a.X + a.X * b.X + b.X * b.X) / 3;
            yy += w * (a.Y * a.Y + a.Y * b.Y + b.Y * b.Y) / 3;
            xy += w * (2 * a.X * a.Y + a.X * b.Y + b.X * a.Y + 2 * b.X * b.Y) / 6;
        }
        if (weight <= 0 || !double.IsFinite(weight)) return fallback;
        x /= weight; y /= weight;
        xx = xx / weight - x * x; yy = yy / weight - y * y; xy = xy / weight - x * y;
        double trace = xx + yy;
        double difference = Math.Sqrt((xx - yy) * (xx - yy) + 4 * xy * xy);
        if (!double.IsFinite(trace) || !double.IsFinite(difference) || trace <= 0 || difference <= 0.12 * trace)
            return fallback;
        return 0.5 * Math.Atan2(2 * xy, xx - yy);
    }

    /// <summary>Emits single, interleaved and crossed hatch layers clipped to the sampled region.</summary>
    /// <param name="field">Already sampled darkness in [0,1].</param>
    /// <param name="spacing">Positive nominal spacing in drawing units.</param>
    /// <param name="angle">Local base orientation in radians.</param>
    /// <returns>Vector hatch runs; the first crossing appears only above the nominal 0.74 threshold.</returns>
    /// <remarks>Uses the shared tonal clipping and threshold wobble; no random per-line angle. The 65-degree
    /// cross angle is a stylistic choice, not a physical surface normal.</remarks>
    public static List<List<Vec2>> Lines(Hatching.ToneField field, double spacing, double angle) =>
        Hatching.Tone(field, spacing, angle,
            [new(0.28, 0, 0), new(0.52, 0, 0.5), new(0.74, 65 * Math.PI / 180, 0),
             new(0.92, 65 * Math.PI / 180, 0.5)]);
}
