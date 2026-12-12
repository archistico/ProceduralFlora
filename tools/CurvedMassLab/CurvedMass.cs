using ProceduralFlora.Geometry;

namespace ProceduralFlora.CurvedMassLab;

/// <summary>Experimental non-affine deformation in world units (10 units per metre).
/// The longitudinal X coordinate is preserved; transverse sections stay elliptical.
/// This is not a spline sweep with perpendicular moving frames.</summary>
internal sealed record CurvedMass(double A, double B, double C, double BendY, double BendZ,
    double Taper, double LobeY, double LobeZ)
{
    /// <summary>Positive transverse scale factors for normalized longitudinal coordinate t in [-1,1].</summary>
    internal (double Y, double Z) Scale(double t) => (
        (1 - Taper * t) * (1 + LobeY * Math.Sin(3 * Math.PI * t + .6)),
        (1 - Taper * t) * (1 + LobeZ * Math.Sin(3 * Math.PI * t - .8)));

    /// <summary>Centre of a section. BendY and BendZ are displacements of the tips relative to the midpoint.</summary>
    internal Vec3 Axis(double t) => new(A * t, BendY * t * t, BendZ * t * t);

    /// <summary>Maps a point of the undeformed ellipsoid to its deformed world position.</summary>
    internal Vec3 Map(Vec3 p)
    {
        double t = p.X / A;
        var (sy, sz) = Scale(t);
        var centre = Axis(t);
        return new(p.X, centre.Y + p.Y * sy, centre.Z + p.Z * sz);
    }

    /// <summary>Exact inverse where both transverse scale factors are strictly positive.</summary>
    internal Vec3 Inverse(Vec3 p)
    {
        double t = p.X / A;
        var (sy, sz) = Scale(t);
        var centre = Axis(t);
        return new(p.X, (p.Y - centre.Y) / sy, (p.Z - centre.Z) / sz);
    }

    /// <summary>Samples the surface at an axial latitude and transverse angle, in radians.</summary>
    internal Vec3 Surface(double latitude, double angle)
    {
        double t = Math.Cos(latitude), r = Math.Sin(latitude);
        return Map(new(A * t, B * r * Math.Cos(angle), C * r * Math.Sin(angle)));
    }

    /// <summary>Approximate volume by midpoint integration of the exact elliptical section areas.</summary>
    internal double Volume(int steps = 8192)
    {
        double integral = 0;
        for (int i = 0; i < steps; i++)
        {
            double t = -1 + 2.0 * (i + .5) / steps;
            var (sy, sz) = Scale(t);
            integral += Math.PI * B * C * (1 - t * t) * sy * sz;
        }
        return integral * 2 * A / steps;
    }
}
