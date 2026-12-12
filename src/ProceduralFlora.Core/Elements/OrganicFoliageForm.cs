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
    private readonly AnalyticLobe[]? _analytic;

    /// <summary>Experimental O/I/T/L/Delta family, or null for the original Legacy form.</summary>
    public string? AnalyticFamily { get; }

    /// <summary>Affine image of a unit sphere, represented by a centre and three generator vectors.</summary>
    /// <param name="Center">Centre relative to the mass origin.</param>
    /// <param name="A">First generator vector.</param>
    /// <param name="B">Second generator vector.</param>
    /// <param name="C">Third generator vector.</param>
    private readonly record struct AnalyticLobe(Vec3 Center, Vec3 A, Vec3 B, Vec3 C);

    /// <summary>Stores the fitted three-dimensional ellipsoidal frame and its overlapping lobes.</summary>
    /// <param name="a">First horizontal semiaxis.</param>
    /// <param name="b">Second horizontal semiaxis.</param>
    /// <param name="v">Vertical semiaxis.</param>
    /// <param name="lobes">Local lobe offsets and relative radii.</param>
    /// <param name="analytic">Optional fitted analytic lobes for the experimental engine.</param>
    /// <param name="family">Analytic family identifier, or null for classic forms.</param>
    private OrganicFoliageForm(Vec3 a, Vec3 b, Vec3 v, (Vec3, double)[] lobes,
        AnalyticLobe[]? analytic = null, string? family = null)
    {
        _a = a; _b = b; _v = v; _lobes = lobes; _analytic = analytic; AnalyticFamily = family;
    }

    /// <summary>Builds a varied analytic specimen from the fitted branch-tip supports.
    /// O retains the original support positions; I, T, L and Delta use rare, independently oriented
    /// structural specimens. All lobes contain the common origin and fit the original extent budget.</summary>
    /// <param name="family">O, I, T, L or Delta. T retains the Broad joint; L and Delta include their own junction lobes.</param>
    /// <param name="horizontal">Use the principal horizontal frame for rare shapes; O follows the original fit.</param>
    /// <param name="rng">Independent per-mass specimen stream.</param>
    /// <returns>New analytic form; the original form is not modified.</returns>
    public OrganicFoliageForm WithAnalyticShape(string family, bool horizontal, Rng rng)
    {
        Vec3 Unit(Vec3 q) => new(q.Dot(_a)/_a.LengthSquared, q.Dot(_v)/_v.LengthSquared, q.Dot(_b)/_b.LengthSquared);
        var lobes = new List<AnalyticLobe>();
        if (family == "O")
        {
            // Unlike LE04, this is not a fixed three-lobe specimen. The actual fitted
            // support distribution supplies the asymmetry. A mass-wide preferred direction
            // and independently rotated ellipsoids supply variation before any graphic fringe.
            var direction = rng.OnUnitSphere();
            double elongation = rng.Range(1.0, 1.48);
            double narrow = rng.Range(.72, 1.0);
            lobes.Add(OrientedLobe(Vec3.Zero, direction, .78*elongation, .77*narrow,
                .78*rng.Range(.76, 1.0), rng.Range(-Math.PI, Math.PI)));
            for (int i = 0; i < _lobes.Length; i++)
            {
                var support = _lobes[i];
                var local = rng.Fork(i);
                var offset = Unit(support.Offset);
                var bias = local.OnUnitSphere();
                if (bias.Dot(direction) < 0) bias = -bias;
                var axis = (direction*.62 + bias*.38).Normalized();
                double rho = support.Radius;
                lobes.Add(OrientedLobe(offset, axis,
                    rho*elongation*local.Range(.93, 1.16), rho*narrow*local.Range(.84, 1.12),
                    rho*local.Range(.76, 1.10), local.Range(-Math.PI, Math.PI)));
            }
        }
        else
        {
            (double x, double y, double a, double b, double c, double angle)[] specs = family switch
            {
                "I" => [(-.04,.27,.49,.85,.55,-.08),(.06,-.27,.53,.86,.59,.08)],
                "T" => [(.00,.30,.91,.46,.57,.00),(.01,-.29,.45,.86,.54,.03)],
                "L" => AngularSpecs(rng.Fork("angular-specs")),
                // A narrower apex, asymmetric broad base and generous central transition.
                "Delta" => [(0,.36,.35,.64,.53,-.06),(-.28,-.23,.57,.45,.57,-.33),
                    (.29,-.20,.60,.44,.55,.31),(.01,-.05,.48,.48,.57,.08)],
                _ => throw new ArgumentOutOfRangeException(nameof(family))
            };
            double breadth = rng.Range(.88, 1.14), length = rng.Range(.88, 1.14);
            foreach (var spec in specs)
            {
                double angle = spec.angle + rng.Range(-.28, .28);
                double rngX = rng.Range(-.27, .27), rngY = rng.Range(-.32, .32);
                Vec3 Spin(Vec3 v) => RotateLocal(v, rngX, rngY, angle);
                var center = new Vec3((spec.x+rng.Range(-.055,.055))*breadth,
                    (spec.y+rng.Range(-.055,.055))*length, rng.Range(-.075,.075));
                lobes.Add(new(center, Spin(new Vec3(spec.a*breadth*rng.Range(.86,1.14),0,0)),
                    Spin(new Vec3(0,spec.b*length*rng.Range(.86,1.14),0)),
                    Spin(new Vec3(0,0,spec.c*rng.Range(.84,1.16)))));
            }
            if (family == "T")
                lobes.Add(new((lobes[0].Center+lobes[1].Center)*.5,
                    new(.66*breadth,0,0), new(0,.62*length,0), new(0,0,.54*rng.Range(.9,1.1))));
            // Rotate the complete specimen (including junction lobes) in 3D, not its 2D image.
            double pitch = rng.Range(-.55,.55), twist = rng.Range(-Math.PI,Math.PI),
                tilt = rng.Range(-.65,.65) + (rng.Chance(.5) ? Math.PI : 0);
            Vec3 Rotate(Vec3 q) => RotateLocal(q,pitch,twist,tilt);
            for (int i=0;i<lobes.Count;i++)
            {
                var l=lobes[i];
                lobes[i]=new(Rotate(l.Center),Rotate(l.A),Rotate(l.B),Rotate(l.C));
            }
        }
        for (int i=0;i<lobes.Count;i++)
        {
            var l=lobes[i];
            // With orthogonal local generators the origin quadratic is exact. Enlarge only
            // the affected lobe when needed; never silently bridge disconnected radial intervals.
            double x = l.Center.Dot(l.A)/l.A.LengthSquared, y = l.Center.Dot(l.B)/l.B.LengthSquared,
                z = l.Center.Dot(l.C)/l.C.LengthSquared;
            double q = x*x+y*y+z*z;
            if (!double.IsFinite(q)) throw new InvalidOperationException("Invalid analytic lobe.");
            if (q > .85)
            {
                double k=Math.Sqrt(q/.85);
                lobes[i]=l with { A=l.A*k, B=l.B*k, C=l.C*k };
            }
        }
        double bound = lobes.Max(l => l.Center.Length+Math.Max(l.A.Length,Math.Max(l.B.Length,l.C.Length)));
        double oldBound = Math.Min(MaxRadial,Math.Max(.76,_lobes.Max(l => Unit(l.Offset).Length+l.Radius)));
        // Cap the common scaling, keeping the previous conservative extent rather than forcing
        // equal projected area or volume. The normalized generators remain orthogonal up to this point.
        double scale = Math.Min(1.08,oldBound/bound);
        Vec3 Fit(Vec3 p) => (horizontal && family != "O" ? _b*p.X+_a*p.Y-_v*p.Z : _a*p.X+_v*p.Y+_b*p.Z)*scale;
        var physical = lobes.Select(l => new AnalyticLobe(Fit(l.Center),Fit(l.A),Fit(l.B),Fit(l.C))).ToArray();
        return new OrganicFoliageForm(_a,_b,_v,_lobes,physical,family);
    }

    /// <summary>Creates two angular arms and a broad junction in the normalized specimen plane.
    /// The nominal opening is 75–135 degrees before local variation and the affine branch fit.
    /// The common-origin constraint prevents disconnected radial intervals, not all tangent changes.</summary>
    /// <param name="rng">Independent angular specimen stream.</param>
    /// <returns>Local lobe centres, semiaxes and in-plane angles, before fitting.</returns>
    private static (double x, double y, double a, double b, double c, double angle)[] AngularSpecs(Rng rng)
    {
        double opening = rng.Range(75, 135) * Math.PI / 180;
        double side = rng.Sign();
        double angle = Math.PI / 2 - side * opening;
        double reach = rng.Range(.30, .40);
        double rise = rng.Range(.30, .40);
        return [(0,rise,.72,.44,.56,Math.PI/2),
            (reach*Math.Cos(angle),reach*Math.Sin(angle),.70,.43,.55,angle),
            (0,0,.49,.48,.57,angle*.5)];
    }

    /// <summary>Constructs orthogonal generators around an arbitrary principal direction.</summary>
    /// <param name="center">Local lobe centre.</param>
    /// <param name="axis">Unit principal direction.</param>
    /// <param name="a">First semiaxis length.</param>
    /// <param name="b">Second semiaxis length.</param>
    /// <param name="c">Third semiaxis length.</param>
    /// <param name="roll">Rotation around the principal direction in radians.</param>
    /// <returns>Oriented local ellipsoid before fitting.</returns>
    private static AnalyticLobe OrientedLobe(Vec3 center, Vec3 axis, double a, double b, double c, double roll)
    {
        var reference = Math.Abs(axis.Y) < .9 ? Vec3.UnitY : new Vec3(1,0,0);
        var u = axis.Cross(reference).Normalized();
        var v = axis.Cross(u).Normalized();
        return new(center,axis*a,(u*Math.Cos(roll)+v*Math.Sin(roll))*b,
            (-u*Math.Sin(roll)+v*Math.Cos(roll))*c);
    }

    /// <summary>Applies three orthogonal rotations in local specimen coordinates.</summary>
    /// <param name="p">Local vector.</param>
    /// <param name="pitch">Rotation around X, in radians.</param>
    /// <param name="twist">Rotation around Y, in radians.</param>
    /// <param name="tilt">Rotation around Z, in radians.</param>
    /// <returns>Rotated vector with unchanged length.</returns>
    private static Vec3 RotateLocal(Vec3 p, double pitch, double twist, double tilt)
    {
        p = new Vec3(p.X, p.Y*Math.Cos(pitch)-p.Z*Math.Sin(pitch), p.Y*Math.Sin(pitch)+p.Z*Math.Cos(pitch));
        p = p.RotateY(twist);
        return new(p.X*Math.Cos(tilt)-p.Y*Math.Sin(tilt),p.X*Math.Sin(tilt)+p.Y*Math.Cos(tilt),p.Z);
    }

    /// <summary>Whether the fitted cluster has a longer horizontal than vertical principal axis.</summary>
    internal bool PrefersHorizontal => Math.Max(_a.Length,_b.Length) > _v.Length;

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
        if (_analytic is null) return new Projection(x, y, lobes);
        Vec2 ProjectUnit(Vec3 q) => inverse(p(q));
        var ellipses = _analytic.Select(l => ProjectedEllipse.Create(ProjectUnit(l.Center),
            ProjectUnit(l.A),ProjectUnit(l.B),ProjectUnit(l.C))).ToArray();
        // Reuse the classic short detail arcs with an inscribed circular proxy for each real lobe.
        var detailLobes = ellipses.Select(e => (e.Center,e.MinRadius)).ToArray();
        var front = _analytic.Select(l => FrontEllipsoid.Create(l.Center.RotateY(yaw),
            l.A.RotateY(yaw), l.B.RotateY(yaw), l.C.RotateY(yaw), camera)).ToArray();
        return new Projection(x,y,detailLobes,ellipses,front,camera);
    }

    /// <summary>Inverse quadratic form of an ellipse in the normalized projected frame.</summary>
    /// <param name="Center">Projected lobe centre.</param>
    /// <param name="XX">Inverse covariance xx.</param>
    /// <param name="XY">Inverse covariance xy.</param>
    /// <param name="YY">Inverse covariance yy.</param>
    /// <param name="Linear">Inverse covariance times centre.</param>
    /// <param name="Constant">Centre quadratic value minus one.</param>
    /// <param name="MinRadius">Minor semiaxis length for the detail arc proxy.</param>
    internal readonly record struct ProjectedEllipse(Vec2 Center, double XX, double XY, double YY,
        Vec2 Linear, double Constant, double MinRadius)
    {
        /// <summary>Projects the affine unit sphere by summing generator outer products.</summary>
        /// <param name="p">Projected centre in unit-frame coordinates.</param>
        /// <param name="a">First projected generator.</param>
        /// <param name="b">Second projected generator.</param>
        /// <param name="c">Third projected generator.</param>
        /// <returns>Positive definite quadratic form containing the origin.</returns>
        internal static ProjectedEllipse Create(Vec2 p, Vec2 a, Vec2 b, Vec2 c)
        {
            double xx=a.X*a.X+b.X*b.X+c.X*c.X, xy=a.X*a.Y+b.X*b.Y+c.X*c.Y,
                yy=a.Y*a.Y+b.Y*b.Y+c.Y*c.Y;
            double det=xx*yy-xy*xy;
            if (!(det>1e-12)) throw new InvalidOperationException("Degenerate analytic projection.");
            double ix=yy/det, iy=xx/det, ixy=-xy/det;
            var linear=new Vec2(ix*p.X+ixy*p.Y,ixy*p.X+iy*p.Y);
            double constant=p.Dot(linear)-1;
            if (!(constant<0)) throw new InvalidOperationException("Projected origin must be interior.");
            double maxEigen=(xx+yy+Math.Sqrt((xx-yy)*(xx-yy)+4*xy*xy))*.5;
            return new(p,ix,ixy,iy,linear,constant,Math.Sqrt(det/maxEigen));
        }
        /// <summary>Computes the positive exit root from an interior origin.</summary>
        /// <param name="u">Unit radial direction.</param>
        /// <returns>Distance to this ellipse boundary.</returns>
        internal double Radius(Vec2 u)
        {
            double a=XX*u.X*u.X+2*XY*u.X*u.Y+YY*u.Y*u.Y, b=u.Dot(Linear);
            return (b+Math.Sqrt(b*b-a*Constant))/a;
        }
    }

    /// <summary>Precomputed inverse affine frame and orthographic ray coefficients of a single lobe.</summary>
    /// <param name="X">First reciprocal generator in world coordinates.</param>
    /// <param name="Y">Second reciprocal generator in world coordinates.</param>
    /// <param name="Z">Third reciprocal generator in world coordinates.</param>
    /// <param name="Right">Camera right in unit-sphere coordinates.</param>
    /// <param name="Down">Camera down in unit-sphere coordinates.</param>
    /// <param name="Ray">Camera toward in unit-sphere coordinates.</param>
    /// <param name="Center">Lobe centre in unit-sphere coordinates.</param>
    /// <param name="RaySquared">Squared ray length in unit-sphere coordinates.</param>
    internal readonly record struct FrontEllipsoid(Vec3 X, Vec3 Y, Vec3 Z, Vec3 Right, Vec3 Down,
        Vec3 Ray, Vec3 Center, double RaySquared)
    {
        /// <summary>Precomputes the inverse of a nonsingular affine unit sphere, including nonorthogonal generators.</summary>
        /// <param name="center">Lobe offset in world axes at unit mass radius.</param>
        /// <param name="a">First affine generator.</param>
        /// <param name="b">Second affine generator.</param>
        /// <param name="c">Third affine generator.</param>
        /// <param name="camera">Orthographic camera basis.</param>
        /// <returns>Prepared ray evaluator.</returns>
        internal static FrontEllipsoid Create(Vec3 center, Vec3 a, Vec3 b, Vec3 c, Camera camera)
        {
            double det=a.Dot(b.Cross(c));
            if (!double.IsFinite(det) || Math.Abs(det)<1e-12) throw new InvalidOperationException("Degenerate analytic surface.");
            var x=b.Cross(c)/det; var y=c.Cross(a)/det; var z=a.Cross(b)/det;
            Vec3 Unit(Vec3 q)=>new(x.Dot(q),y.Dot(q),z.Dot(q));
            var ray=Unit(camera.Toward);
            return new(x,y,z,Unit(camera.Right),Unit(-camera.Up),ray,Unit(center),ray.LengthSquared);
        }

        /// <summary>Solves the front intersection of one orthographic ray with the affine sphere.</summary>
        /// <param name="p">Projected offset at unit mass radius.</param>
        /// <param name="depth">Front depth relative to the mass origin.</param>
        /// <param name="normal">Outward unit normal in world axes.</param>
        /// <returns>True when the ray intersects the physical lobe.</returns>
        internal bool TryFront(Vec2 p, out double depth, out Vec3 normal)
        {
            var q=Right*p.X+Down*p.Y-Center;
            double middle=-q.Dot(Ray)/RaySquared;
            var nearest=q+Ray*middle;
            double remaining=1-nearest.LengthSquared;
            depth=0; normal=Vec3.Zero;
            if (!double.IsFinite(remaining) || remaining < -1e-12) return false;
            double half=Math.Sqrt(Math.Max(0,remaining)/RaySquared);
            depth=middle+half;
            var hit=nearest+Ray*half;
            normal=(X*hit.X+Y*hit.Y+Z*hit.Z).Normalized();
            return double.IsFinite(depth) && normal.LengthSquared>.99;
        }
    }

    /// <summary>Camera-space frame and lobe shapes of a projected foliage mass.</summary>
    public sealed class Projection
    {
        private readonly Vec2 _x, _y;
        private readonly (Vec2 Offset, double Radius)[] _lobes;
        private readonly ProjectedEllipse[]? _ellipses;
        private readonly FrontEllipsoid[]? _front;
        private readonly Camera? _camera;
        /// <summary>Stores the projected frame and lobe offsets.</summary>
        /// <param name="x">First column of the projected frame.</param>
        /// <param name="y">Second column of the projected frame.</param>
        /// <param name="lobes">Offsets and radii expressed in unit-frame coordinates.</param>
        /// <param name="ellipses">Optional independent analytic ellipses for Enhanced.</param>
        /// <param name="front">Optional prepared physical lobe ray evaluators.</param>
        /// <param name="camera">Camera used by the physical front evaluators.</param>
        internal Projection(Vec2 x, Vec2 y, (Vec2, double)[] lobes, ProjectedEllipse[]? ellipses = null,
            FrontEllipsoid[]? front = null, Camera? camera = null)
        { _x = x; _y = y; _lobes = lobes; _ellipses = ellipses; _front=front; _camera=camera; }

        /// <summary>Finds the foremost physical lobe surface, without marching or iterative field searches.</summary>
        /// <param name="p">Projected offset at unit mass radius, in screen axes.</param>
        /// <param name="point">Surface offset in world axes, at unit mass radius.</param>
        /// <param name="normal">Outward unit normal of the foremost ellipsoid.</param>
        /// <returns>True for an analytic form and a ray hitting its actual material; false otherwise.</returns>
        public bool TryFrontSurface(Vec2 p, out Vec3 point, out Vec3 normal)
        {
            point=Vec3.Zero; normal=Vec3.Zero;
            if (_front is null || _camera is null || !double.IsFinite(p.X) || !double.IsFinite(p.Y)) return false;
            double best=double.NegativeInfinity;
            foreach(var lobe in _front)
                if(lobe.TryFront(p,out double depth,out var n) && depth>best)
                { best=depth; normal=n; }
            if (!double.IsFinite(best)) return false;
            point=_camera.Right*p.X-_camera.Up*p.Y+_camera.Toward*best;
            return true;
        }

        /// <summary>Samples physical material for a graphic fringe point, moving inward only when the exact ray misses.</summary>
        /// <param name="p">Projected offset at unit mass radius.</param>
        /// <param name="point">Surface offset of the physical sample, not the original fringe point.</param>
        /// <param name="normal">Outward unit normal of the selected physical lobe.</param>
        /// <returns>True for a valid sample; false for classic forms or invalid inputs.</returns>
        public bool TryFringeSurface(Vec2 p, out Vec3 point, out Vec3 normal)
        {
            if (TryFrontSurface(p,out point,out normal)) return true;
            if (_ellipses is null || !double.IsFinite(p.X) || !double.IsFinite(p.Y)) return false;
            var u=ToUnit(p); double len=u.Length;
            if (!(len>1e-12) || !double.IsFinite(len)) return false;
            u/=len;
            return TryFrontSurface(ToScreen(u*(Radius(u)*.985)),out point,out normal);
        }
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
            if (_ellipses is not null)
            {
                double max = 0;
                foreach (var e in _ellipses) max = Math.Max(max,e.Radius(u));
                return max;
            }
            double r = 0.76;
            foreach (var (o, rho) in _lobes)
            {
                double b = o.Dot(u);
                double disc = rho * rho - o.LengthSquared + b * b;
                if (disc >= 0) r = Math.Max(r, b + Math.Sqrt(disc));
            }
            return r;
        }

        /// <summary>Samples the underlying radial envelope without graphic leaf fringe or noise.</summary>
        /// <param name="samples">Number of uniformly spaced directions, from 12 to 4096.</param>
        /// <returns>Implicitly closed outline in projected coordinates at unit mass radius.</returns>
        public List<Vec2> PhysicalOutline(int samples = 192)
        {
            if (samples is < 12 or > 4096) throw new ArgumentOutOfRangeException(nameof(samples));
            var points = new List<Vec2>(samples);
            for (int i=0;i<samples;i++)
            {
                var u = Vec2.FromAngle(2*Math.PI*i/samples);
                points.Add(ToScreen(u*Radius(u)));
            }
            return points;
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
                    double r = Math.Clamp(Radius(u) * (1 + modulation) + relief * Math.Sin(Math.PI * t), _ellipses is null ? 0.58 : 0.12, MaxRadial);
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
        /// <param name="leafSize">Nominal leaf size in drawing units; infinity omits the leaf-size limit for legacy callers.</param>
        /// <returns>Sequence of open polylines in projected coordinates.</returns>
        public IEnumerable<List<Vec2>> Details(Vec2 center, double radius, Vec2 light, Rng rng, double leafSize = double.PositiveInfinity)
        {
            var dir = ToUnit(light).Normalized();
            double a0 = Math.Atan2(dir.Y, dir.X);
            foreach (var (o, rho) in _lobes.OrderBy(l => l.Offset.Dot(dir)).Take(2))
            {
                if (o.Length < 0.15) continue;
                double span = rng.Range(0.60, 1.02), shift = rng.Range(-0.4, 0.4);
                // Four periods, at least sixteen intervals per period. Refine the same curve
                // (no extra RNG draws) until the projected segment and turn bounds hold.
                double maxStep = Math.Min(0.15 * leafSize, 0.2 * rho * radius);
                if (!(maxStep > 0) || !double.IsFinite(maxStep)) throw new ArgumentOutOfRangeException(nameof(leafSize));
                int intervals = 64;
                List<Vec2> arc;
                while (true)
                {
                    arc = new List<Vec2>(intervals + 1);
                    for (int i = 0; i <= intervals; i++)
                    {
                        double t = (double)i / intervals, angle = a0 + shift + (2 * t - 1) * span;
                        double r = rho * (0.85 + 0.05 * Math.Sin(t * Math.PI * 8));
                        arc.Add(center + ToScreen(o + Vec2.FromAngle(angle, r)) * radius);
                    }
                    bool valid = true;
                    for (int i = 1; i < arc.Count; i++)
                    {
                        var segment = arc[i] - arc[i-1];
                        if (segment.Length > maxStep) { valid = false; break; }
                        if (i > 1)
                        {
                            var previous = arc[i-1] - arc[i-2];
                            if (Math.Abs(Math.Atan2(previous.Cross(segment), previous.Dot(segment))) > 35 * Math.PI / 180)
                            { valid = false; break; }
                        }
                    }
                    if (valid) break;
                    intervals = checked(intervals * 2);
                }
                yield return arc;
            }
        }
    }
}
