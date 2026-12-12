using ProceduralFlora.Geometry;

namespace ProceduralFlora.Elements;

/// <summary>Bounded geometric experiments inspired by ABOP chapters 3–6, not a physiological growth model.</summary>
public static class OrganDevelopment
{
    /// <summary>Golden divergence angle in radians (360 degrees divided by the square of the golden ratio).</summary>
    public const double GoldenAngle = 2.399963229728653;

    /// <summary>Normalized Vogel disk position, with equal area per sample and a central sample.</summary>
    /// <param name="index">Zero-based index, measured outward from the centre (not biological age).</param>
    /// <param name="count">Positive number of samples.</param>
    /// <param name="phase">Angular offset in radians.</param>
    /// <returns>Point in the unit disk, with the last point on its boundary when count is greater than one.</returns>
    public static Vec2 Vogel(int index, int count, double phase = 0)
    {
        if (count < 1 || index < 0 || index >= count || !double.IsFinite(phase))
            throw new ArgumentOutOfRangeException(nameof(index));
        double r = count == 1 ? 0 : Math.Sqrt((double)index / (count - 1));
        double a = phase + index * GoldenAngle;
        return new Vec2(r * Math.Cos(a), r * Math.Sin(a));
    }

    /// <summary>Continuous local maturation, zero before birth and one at maturity.</summary>
    /// <param name="growth">Normalized global plant development (0 to 1).</param>
    /// <param name="birth">Normalized emergence time, in [0,1).</param>
    /// <returns>Smoothstep local maturity, independent of observation frame rate.</returns>
    public static double Maturity(double growth, double birth)
    {
        if (!double.IsFinite(growth) || !double.IsFinite(birth) || birth < 0 || birth >= 1)
            throw new ArgumentOutOfRangeException(nameof(birth));
        double t = Math.Clamp((growth - birth) / (1 - birth), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Scale a local point about the plant base using the legacy global growth envelope.</summary>
    /// <param name="point">Local adult point.</param>
    /// <param name="growth">Normalized global plant development.</param>
    /// <returns>Scaled local position; the mature specimen is preserved exactly.</returns>
    public static Vec3 ScalePlant(Vec3 point, double growth) => growth >= .999 ? point : point * Math.Pow(Math.Clamp(growth, .02, 1), .85);

    /// <summary>Scale a blade relative to its own attachment, with width maturing more slowly than length.</summary>
    /// <param name="point">Adult local blade vertex or vein point.</param>
    /// <param name="basePoint">Adult attachment point, shared with the supporting axis.</param>
    /// <param name="tip">Adult blade tip.</param>
    /// <param name="growth">Normalized plant age.</param>
    /// <param name="maturity">Normalized local blade maturity.</param>
    /// <returns>Local point at the requested stage. At full growth the adult coordinates are unchanged.</returns>
    public static Vec3 BladePoint(Vec3 point, Vec3 basePoint, Vec3 tip, double growth, double maturity)
    {
        if (growth >= .999 && maturity >= 1) return point;
        double m = Math.Clamp(maturity, 0, 1);
        var axis = (tip - basePoint).Normalized();
        var offset = point - basePoint;
        var longitudinal = axis * offset.Dot(axis);
        var lateral = offset - longitudinal;
        return ScalePlant(basePoint + longitudinal * m + lateral * Math.Pow(m, 1.35), growth);
    }
}
