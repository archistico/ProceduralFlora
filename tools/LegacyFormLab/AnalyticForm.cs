using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.LegacyFormLab;

/// <summary>Isolated LE02 specimen: a union of ellipsoids with an explicitly shared interior origin.</summary>
internal sealed class AnalyticForm
{
    /// <summary>Orthogonal semiaxis vectors, including their lengths, and the world-space centre.</summary>
    /// <param name="Center">Centre in dimensionless specimen coordinates.</param>
    /// <param name="A">First semiaxis.</param>
    /// <param name="B">Second semiaxis.</param>
    /// <param name="C">Third semiaxis.</param>
    internal readonly record struct Lobe(Vec3 Center, Vec3 A, Vec3 B, Vec3 C)
    {
        /// <summary>Converts a displacement to unit-sphere coordinates using the orthogonal frame.</summary>
        /// <param name="p">World-space displacement, not a position.</param>
        /// <returns>Dimensionless sphere-space vector.</returns>
        internal Vec3 Unit(Vec3 p) => new(p.Dot(A) / A.LengthSquared, p.Dot(B) / B.LengthSquared, p.Dot(C) / C.LengthSquared);
        /// <summary>Squared distance of the orthographic screen ray from the unit-sphere origin.</summary>
        /// <param name="p">Projected screen coordinate relative to the specimen origin.</param>
        /// <param name="camera">Orthographic camera.</param>
        /// <returns>Minimum squared sphere-space distance along the entire ray.</returns>
        internal double RayMinimum(Vec2 p, Camera camera)
        {
            var v = Unit(camera.Right * p.X - camera.Up * p.Y - Center);
            var d = Unit(camera.Toward);
            return (v - d * (v.Dot(d) / d.LengthSquared)).LengthSquared;
        }
        /// <summary>Conservative Euclidean radius bounding the entire ellipsoid about the specimen origin.</summary>
        internal double Bound => Center.Length + Math.Max(A.Length, Math.Max(B.Length, C.Length));
    }

    private readonly Lobe[] _lobes;
    /// <summary>Stores an immutable private array of generated lobes.</summary>
    /// <param name="lobes">Finite orthogonal nondegenerate ellipsoids containing the origin.</param>
    private AnalyticForm(Lobe[] lobes) => _lobes = lobes;
    /// <summary>Number of independent ellipsoids, not individual botanical masses.</summary>
    internal int Count => _lobes.Length;
    /// <summary>Conservative bound on the specimen in every projection.</summary>
    internal double Bound => _lobes.Max(l => l.Bound);

    /// <summary>Builds a dimensionless experimental O, I or T using seed-stable independent ellipsoids.</summary>
    /// <param name="family">One of O, I and T.</param>
    /// <param name="horizontal">Rotate the structural plane into the horizontal world plane.</param>
    /// <param name="seed">Stable seed for small independent changes of semiaxes, offsets and rotations.</param>
    /// <returns>A star-shaped union. Rejects any generated lobe that violates the shared-origin or extent contract.</returns>
    internal static AnalyticForm Create(string family, bool horizontal, string seed)
    {
        var rng = Rng.FromString(seed).Fork("le02-" + family);
        // Same seed and lobe identities in both structural frames; only a rigid rotation differs.
        (double x, double y, double a, double b, double c, double angle)[] specs = family switch
        {
            "O" => [( -.16, .08, .83, .67, .68, -.16), (.18, -.07, .79, .71, .61, .19), (.02, .10, .72, .79, .72, -.05)],
            "I" => [(-.04, .27, .49, .85, .55, -.08), (.06, -.27, .53, .86, .59, .08)],
            "T" => [(.00, .30, .91, .46, .57, .00), (.01, -.29, .45, .86, .54, .03)],
            _ => throw new ArgumentOutOfRangeException(nameof(family))
        };
        Vec3 Frame(Vec3 p) => horizontal ? new Vec3(p.X, -p.Z, p.Y) : p;
        var lobes = new List<Lobe>(specs.Length);
        foreach (var s in specs)
        {
            double angle = s.angle + rng.Range(-.07, .07), c = Math.Cos(angle), t = Math.Sin(angle);
            double a = s.a * rng.Range(.94, 1.06), b = s.b * rng.Range(.94, 1.06), depth = s.c * rng.Range(.94, 1.06);
            var center = Frame(new Vec3(s.x + rng.Range(-.025,.025), s.y + rng.Range(-.025,.025), rng.Range(-.035,.035)));
            var lobe = new Lobe(center, Frame(new Vec3(c,t,0)*a), Frame(new Vec3(-t,c,0)*b), Frame(new Vec3(0,0,depth)));
            if (!(lobe.Unit(-center).LengthSquared < .95 && lobe.Bound <= 1.34))
                throw new InvalidOperationException("Specimen violates the shared-origin or extent contract.");
            lobes.Add(lobe);
        }
        return new AnalyticForm(lobes.ToArray());
    }

    /// <summary>Adds a physical transition ellipsoid at the junction of an I or T specimen.</summary>
    /// <param name="family">The family used to create this specimen.</param>
    /// <param name="horizontal">The original structural frame.</param>
    /// <param name="level">Zero for unchanged geometry, one for moderate and two for broad transitions.</param>
    /// <returns>A new specimen with the original lobes unchanged. O is the unmodified control.</returns>
    /// <remarks>The transition is an exact additional ellipsoid, not a smooth implicit union. Tangent discontinuities may remain.</remarks>
    internal AnalyticForm WithJunction(string family, bool horizontal, int level)
    {
        if (family is not ("O" or "I" or "T") || level is < 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(level));
        if (level == 0 || family == "O") return this;
        if (_lobes.Length != 2) throw new InvalidOperationException("Expected the two original LE02 lobes.");
        // Both levels use the same physical centre and orthogonal frame; level two encloses level one.
        var center = (_lobes[0].Center + _lobes[1].Center) * .5;
        Vec3 Frame(Vec3 p) => horizontal ? new Vec3(p.X, -p.Z, p.Y) : p;
        double width = family == "T" ? (level == 1 ? .58 : .66) : (level == 1 ? .53 : .56);
        double height = family == "T" ? (level == 1 ? .52 : .62) : (level == 1 ? .55 : .64);
        double depth = family == "T" ? .54 : .55;
        var bridge = new Lobe(center, Frame(new Vec3(width,0,0)), Frame(new Vec3(0,height,0)), Frame(new Vec3(0,0,depth)));
        if (!(bridge.Unit(-center).LengthSquared < .95 && bridge.Bound <= 1.34))
            throw new InvalidOperationException("Junction violates the shared-origin or extent contract.");
        return new AnalyticForm([.._lobes, bridge]);
    }

    /// <summary>Projects the union with closed-form ellipse intersections, without a spatial grid or ray marching.</summary>
    /// <param name="camera">Orthographic camera used for all lobes.</param>
    /// <param name="directions">Ordered unit radial directions, shared across repeated projections.</param>
    /// <returns>One point per direction; implicitly closed radial contour with no duplicate endpoint.</returns>
    internal Vec2[] Project(Camera camera, IReadOnlyList<Vec2> directions)
    {
        var ellipses = new Ellipse[_lobes.Length];
        for (int j = 0; j < _lobes.Length; j++) ellipses[j] = Ellipse.From(_lobes[j],camera);
        var points = new Vec2[directions.Count];
        for (int i = 0; i < points.Length; i++)
        {
            var u = directions[i]; double r = 0;
            foreach (var e in ellipses) r = Math.Max(r,e.Radius(u));
            points[i] = u * r;
        }
        return points;
    }

    /// <summary>Checks an output point by independently minimizing each original 3D ellipsoid along the camera ray.</summary>
    /// <param name="p">Projected point.</param>
    /// <param name="camera">Camera used for projection.</param>
    /// <returns>Minimum squared sphere-space ray distance over all physical lobes; one denotes the union boundary.</returns>
    internal double RayMinimum(Vec2 p, Camera camera) => _lobes.Min(l => l.RayMinimum(p,camera));

    /// <summary>Projected quadratic form Q inverse and its translated constant term.</summary>
    /// <param name="XX">Inverse covariance xx.</param>
    /// <param name="XY">Inverse covariance xy.</param>
    /// <param name="YY">Inverse covariance yy.</param>
    /// <param name="Linear">Inverse covariance times projected centre.</param>
    /// <param name="Constant">Centre quadratic value minus one; strictly negative for these specimens.</param>
    private readonly record struct Ellipse(double XX, double XY, double YY, Vec2 Linear, double Constant)
    {
        /// <summary>Builds the projected inverse covariance directly from three projected semiaxes.</summary>
        /// <param name="l">World ellipsoid.</param>
        /// <param name="camera">Orthographic camera.</param>
        /// <returns>Positive definite projected quadratic form.</returns>
        internal static Ellipse From(Lobe l, Camera camera)
        {
            var a = camera.ProjectDirection(l.A); var b = camera.ProjectDirection(l.B); var c = camera.ProjectDirection(l.C);
            double xx = a.X*a.X + b.X*b.X + c.X*c.X;
            double xy = a.X*a.Y + b.X*b.Y + c.X*c.Y;
            double yy = a.Y*a.Y + b.Y*b.Y + c.Y*c.Y;
            double det = xx*yy - xy*xy;
            if (!(det > 1e-12)) throw new InvalidOperationException("Degenerate projected ellipsoid.");
            var p = camera.Project(l.Center);
            double ix = yy/det, iy = xx/det, ixy = -xy/det;
            var linear = new Vec2(ix*p.X+ixy*p.Y,ixy*p.X+iy*p.Y);
            double constant = p.Dot(linear)-1;
            if (!(constant < 0)) throw new InvalidOperationException("Projected origin is not interior.");
            return new Ellipse(ix,ixy,iy,linear,constant);
        }
        /// <summary>Solves the quadratic for the unique positive exit radius from a shared interior origin.</summary>
        /// <param name="u">Unit screen direction.</param>
        /// <returns>Analytic positive root.</returns>
        internal double Radius(Vec2 u)
        {
            double a = XX*u.X*u.X + 2*XY*u.X*u.Y + YY*u.Y*u.Y;
            double b = u.Dot(Linear);
            return (b + Math.Sqrt(b*b-a*Constant))/a;
        }
    }
}
