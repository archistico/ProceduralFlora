using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Elements;

/// <summary>Dimensionless, seed-stable crown mass fitted to a group of branch tips.
/// Its ellipsoidal frame and overlapping lobes live in local 3D space; only the
/// fine leaf fringe is drawn in screen space. The centre is inside every lobe.
/// </summary>
public sealed class OrganicFoliageForm
{
    private const double MaxRadial = 1.34;
    private readonly Vec3 _a, _b, _v;
    private readonly (Vec3 Offset, double Radius)[] _lobes;

    /// <summary>Stores the fitted three-dimensional ellipsoidal frame and its overlapping lobes.</summary>
    /// <param name="a">First horizontal semiaxis.</param>
    /// <param name="b">Second horizontal semiaxis.</param>
    /// <param name="v">Vertical semiaxis.</param>
    /// <param name="lobes">Local lobe offsets and relative radii.</param>
    private OrganicFoliageForm(Vec3 a, Vec3 b, Vec3 v, (Vec3, double)[] lobes)
    {
        _a = a; _b = b; _v = v; _lobes = lobes;
    }

    /// <summary>Upper bound on the vertical distance from the mass centre.</summary>
    public double VerticalExtent => MaxRadial * _v.Length;
    /// <summary>Upper bound on the horizontal distance from the mass centre.</summary>
    public double HorizontalExtent => MaxRadial * Math.Max(_a.Length, _b.Length);
    /// <summary>Geometric mean of the three semiaxis lengths used to size shadows.</summary>
    public double ShadowScale => Math.Cbrt(_a.Length * _b.Length * _v.Length);

    /// <summary>Fits an oriented, bounded lobed foliage form to the actual distribution of branch tips.</summary>
    /// <param name="tips">Local branch-tip coordinates.</param>
    /// <param name="center">Centre of the foliage group.</param>
    /// <param name="radius">Reference mass radius in world units.</param>
    /// <param name="shape">Overall crown morphology.</param>
    /// <param name="stretch">Vertical stretch multiplier.</param>
    /// <param name="irregularity">Relative irregularity, clamped to 0 through 1.</param>
    /// <param name="rng">Independent deterministic stream for the form.</param>
    /// <returns>Dimensionless form to be scaled by the mass radius.</returns>
    public static OrganicFoliageForm Fit(IReadOnlyList<Vec3> tips, Vec3 center, double radius,
        CrownShape shape, double stretch, double irregularity, Rng rng)
    {
        radius = Math.Max(1e-6, radius);
        var offsets = tips.Select(p => (p - center) / radius).ToArray();
        double xx = 0, zz = 0, xz = 0, yy = 0;
        foreach (var p in offsets) { xx += p.X * p.X; zz += p.Z * p.Z; xz += p.X * p.Z; yy += p.Y * p.Y; }
        double angle = Math.Abs(xx - zz) + Math.Abs(xz) > 1e-8
            ? 0.5 * Math.Atan2(2 * xz, xx - zz) : rng.Range(0, Math.PI);
        var axis = new Vec3(Math.Cos(angle), 0, Math.Sin(angle));
        var cross = new Vec3(-axis.Z, 0, axis.X);
        double anisotropy = Math.Sqrt((xx - zz) * (xx - zz) + 4 * xz * xz) / Math.Max(1e-8, xx + zz);
        double irr = Math.Clamp(irregularity, 0, 1);
        double major = rng.Range(1.02, 1.16) + 0.14 * anisotropy;
        double minor = rng.Range(0.79, 0.96) - 0.11 * anisotropy;
        double vertical = Math.Clamp(0.75 + 0.27 * Math.Sqrt(yy / Math.Max(1e-8, xx + zz + yy)), 0.75, 1.02);
        vertical *= rng.Range(0.88, 1.08);
        if (shape is CrownShape.Spreading or CrownShape.Umbrella) { major *= 1.08; vertical *= 0.78; }
        if (shape is CrownShape.Columnar or CrownShape.Conical) { major *= 0.92; vertical *= 1.12; }
        vertical *= Math.Clamp(stretch, 0.5, 2.2);
        var a = axis * major; var b = cross * minor; var v = Vec3.UnitY * vertical;

        // Select distinct directions among actual branch tips, rather than inventing unrelated circles.
        var candidates = offsets.Select(p => new Vec3(p.Dot(axis) / major, p.Y / vertical, p.Dot(cross) / minor))
            .Where(p => p.Length > 0.12).ToList();
        var chosen = new List<Vec3>();
        int target = 3 + (irr > 0.55 ? 1 : 0);
        while (chosen.Count < target && candidates.Count > 0)
        {
            int best = 0; double score = -1;
            for (int i = 0; i < candidates.Count; i++)
            {
                var u = candidates[i].Normalized();
                double d = chosen.Count == 0 ? candidates[i].Length : chosen.Min(q => 1 - u.Dot(q.Normalized()));
                if (d > score) { best = i; score = d; }
            }
            if (chosen.Count > 0 && score < 0.12) break;
            chosen.Add(candidates[best]); candidates.RemoveAt(best);
        }
        // Sparse tip groups still get an asymmetric but bounded silhouette.
        while (chosen.Count < 2) chosen.Add(rng.OnUnitSphere() * 0.55);
        var lobes = new List<(Vec3, double)>();
        foreach (var q in chosen)
        {
            double rho = rng.Range(0.59, 0.74);
            double dist = Math.Min(rho * 0.88, Math.Clamp(q.Length * 0.65, 0.28, 0.56) * (0.9 + 0.2 * irr));
            var d = q.Normalized() * dist;
            lobes.Add((a * d.X + v * d.Y + b * d.Z, rho));
        }
        return new OrganicFoliageForm(a, b, v, lobes.ToArray());
    }

    /// <summary>Projects the ellipsoidal frame and lobe offsets into the orthographic camera plane.</summary>
    /// <param name="camera">Orthographic camera used for the drawing.</param>
    /// <param name="yaw">Element rotation around Y in radians.</param>
    /// <returns>Invertible two-dimensional frame and projected lobes.</returns>
    public Projection Project(Camera camera, double yaw)
    {
        Vec2 p(Vec3 d) => camera.ProjectDirection(d.RotateY(yaw));
        var a = p(_a); var b = p(_b); var v = p(_v);
        // Symmetric positive square root of the projected ellipsoid covariance (2x2).
        double xx = a.X * a.X + b.X * b.X + v.X * v.X;
        double xy = a.X * a.Y + b.X * b.Y + v.X * v.Y;
        double yy = a.Y * a.Y + b.Y * b.Y + v.Y * v.Y;
        double root = Math.Sqrt(Math.Max(1e-12, xx * yy - xy * xy));
        double denom = Math.Sqrt(xx + yy + 2 * root);
        var x = new Vec2((xx + root) / denom, xy / denom);
        var y = new Vec2(xy / denom, (yy + root) / denom);
        Vec2 inverse(Vec2 q) => new(q.Cross(y) / x.Cross(y), x.Cross(q) / x.Cross(y));
        var lobes = _lobes.Select(l => (inverse(p(l.Offset)), l.Radius)).ToArray();
        return new Projection(x, y, lobes);
    }

    /// <summary>Camera-space frame and lobe shapes of a projected foliage mass.</summary>
    public sealed class Projection
    {
        private readonly Vec2 _x, _y;
        private readonly (Vec2 Offset, double Radius)[] _lobes;
        /// <summary>Stores the projected frame and lobe offsets.</summary>
        /// <param name="x">First column of the projected frame.</param>
        /// <param name="y">Second column of the projected frame.</param>
        /// <param name="lobes">Offsets and radii expressed in unit-frame coordinates.</param>
        internal Projection(Vec2 x, Vec2 y, (Vec2, double)[] lobes) { _x = x; _y = y; _lobes = lobes; }
        /// <summary>Maps a normalized frame coordinate to the projected mass frame.</summary>
        /// <param name="p">Normalized frame coordinate.</param>
        /// <returns>Projected offset before scaling by the mass radius.</returns>
        public Vec2 ToScreen(Vec2 p) => _x * p.X + _y * p.Y;
        /// <summary>Applies the inverse of the projected mass frame.</summary>
        /// <param name="p">Offset in projected frame coordinates.</param>
        /// <returns>Normalized frame offset.</returns>
        public Vec2 ToUnit(Vec2 p) => new(p.Cross(_y) / _x.Cross(_y), _x.Cross(p) / _x.Cross(_y));

        /// <summary>Finds the furthest positive radial intersection with the overlapping lobes.</summary>
        /// <param name="u">Unit direction in the projected frame.</param>
        /// <returns>Radial extent in the unit frame.</returns>
        private double Radius(Vec2 u)
        {
            double r = 0.76;
            foreach (var (o, rho) in _lobes)
            {
                double b = o.Dot(u);
                double disc = rho * rho - o.LengthSquared + b * b;
                if (disc >= 0) r = Math.Max(r, b + Math.Sqrt(disc));
            }
            return r;
        }

        /// <summary>Strictly increasing polar angles and positive radii produce a simple ring.
        /// The fine fringe modulates a shared large-scale lobed envelope instead of adding circular masses.
        /// </summary>
        /// <param name="center">Projected mass centre.</param>
        /// <param name="radius">Mass radius in world units.</param>
        /// <param name="leafSize">Nominal leaf detail size in drawing units.</param>
        /// <param name="edge">Leaf-edge style.</param>
        /// <param name="irregularity">Amount of noise modulation, clamped to 0 through 1.</param>
        /// <param name="rng">Deterministic fringe stream.</param>
        /// <param name="noise">Noise field used for coherent variation.</param>
        /// <returns>Implicitly closed polygon in projected coordinates; first point is not repeated.</returns>
        public List<Vec2> Outline(Vec2 center, double radius, double leafSize, LeafEdge edge,
            double irregularity, Rng rng, Perlin noise)
        {
            double ratio = Math.Max(0.2, leafSize) / Math.Max(1e-6, radius);
            int n = (int)Math.Clamp(Math.Ceiling(2 * Math.PI / (ratio * 0.72)), 12, 72);
            var weights = Enumerable.Range(0, n).Select(_ => rng.Range(0.66, 1.38)).ToArray();
            double sum = weights.Sum();
            double phase = rng.Range(0, 2 * Math.PI), angle = phase;
            double ox = rng.Range(0, 100), oy = rng.Range(0, 100);
            double rough = Math.Clamp(irregularity, 0, 1);
            var points = new List<Vec2>(n * 4);
            for (int i = 0; i < n; i++)
            {
                double width = 2 * Math.PI * weights[i] / sum;
                double relief = Math.Clamp(width * rng.Range(0.12, 0.25), 0.012, 0.075);
                if (edge == LeafEdge.Fine) relief *= 0.55;
                if (rng.Chance(0.13 + 0.12 * rough)) relief *= -0.65; // small notches between leaf groups
                for (int j = 0; j < 4; j++)
                {
                    double t = j / 4.0, a = angle + t * width;
                    var u = Vec2.FromAngle(a);
                    double modulation = 0.10 * rough * noise.Signed(ox + u.X * 1.7, oy + u.Y * 1.7);
                    double r = Math.Clamp(Radius(u) * (1 + modulation) + relief * Math.Sin(Math.PI * t), 0.58, MaxRadial);
                    points.Add(center + ToScreen(u * r) * radius);
                }
                angle += width;
            }
            return points;
        }

        /// <summary>Short, non-concentric interior contours of the supporting lobes, facing the light.</summary>
        /// <param name="center">Projected mass centre.</param>
        /// <param name="radius">Mass radius in world units.</param>
        /// <param name="light">Projected direction toward the light.</param>
        /// <param name="rng">Deterministic stream for arc variations.</param>
        /// <returns>Sequence of open polylines in projected coordinates.</returns>
        public IEnumerable<List<Vec2>> Details(Vec2 center, double radius, Vec2 light, Rng rng)
        {
            var dir = ToUnit(light).Normalized();
            double a0 = Math.Atan2(dir.Y, dir.X);
            foreach (var (o, rho) in _lobes.OrderBy(l => l.Offset.Dot(dir)).Take(2))
            {
                if (o.Length < 0.15) continue;
                double span = rng.Range(0.60, 1.02), shift = rng.Range(-0.4, 0.4);
                var arc = new List<Vec2>();
                for (int i = 0; i <= 16; i++)
                {
                    double t = i / 16.0, angle = a0 + shift + (2 * t - 1) * span;
                    double r = rho * (0.85 + 0.05 * Math.Sin(t * Math.PI * 8));
                    arc.Add(center + ToScreen(o + Vec2.FromAngle(angle, r)) * radius);
                }
                yield return arc;
            }
        }
    }
}
