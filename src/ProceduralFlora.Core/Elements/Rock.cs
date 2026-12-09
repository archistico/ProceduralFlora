using ProceduralFlora.Processing;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Elements;

/// <summary>Rock morphology used to generate the hull and surface markings.</summary>
public enum RockStyle
{
    /// <summary>Angular faceted boulder with crease lines and facet hatching.</summary>
    Boulder,
    /// <summary>Smooth rounded stone, shaded by stippling.</summary>
    Pebble,
    /// <summary>Layered sedimentary block with strata lines.</summary>
    Stratified,
}

/// <summary>Shape and surface parameters for a deterministic convex rock.</summary>
public sealed class RockSpec
{
    /// <summary>Rock family controlling shape and shading.</summary>
    public RockStyle Style { get; set; } = RockStyle.Boulder;
    /// <summary>Half width (X) in world units.</summary>
    public double Size { get; set; } = 10;
    /// <summary>Vertical semiaxis relative to the nominal horizontal size.</summary>
    public double Flatten { get; set; } = 0.65;
    /// <summary>Depth semiaxis relative to the nominal horizontal size.</summary>
    public double DepthRatio { get; set; } = 0.9;
    /// <summary>Number of sampled points used to construct the convex hull.</summary>
    public int Points { get; set; } = 22;
    /// <summary>0..1 irregularity of the hull points.</summary>
    public double Roughness { get; set; } = 0.5;
    /// <summary>Fraction of the half height buried below ground.</summary>
    public double Sink { get; set; } = 0.25;
    /// <summary>Minimum angle (degrees) between faces for a crease to be drawn.</summary>
    public double CreaseAngle { get; set; } = 14;
    /// <summary>Nominal layer spacing in world units.</summary>
    public double StrataSpacing { get; set; } = 1.4;
    /// <summary>Inclination of sedimentary layers in radians.</summary>
    public double StrataTilt { get; set; } = 0.15;
    /// <summary>Requested number of main fracture attempts; actual paths depend on the face geometry.</summary>
    public int Cracks { get; set; } = 1;

    /// <summary>Creates randomized parameters for the selected rock family, applying the generation sliders.</summary>
    /// <param name="r">Deterministic random stream.</param>
    /// <param name="s">User generation settings.</param>
    /// <param name="style">Rock morphology to generate.</param>
    /// <returns>Rock specification in world units.</returns>
    public static RockSpec Random(Rng r, GenerationSettings s, RockStyle style)
    {
        double rough = Math.Clamp(s.Roughness, 0, 1);
        var spec = new RockSpec
        {
            Style = style,
            Size = r.Range(6, 14) * s.HeightScale,
            Flatten = r.Range(0.5, 0.85),
            DepthRatio = r.Range(0.7, 1.05) * s.WidthK,
            Roughness = rough,
            Sink = r.Range(0.12, 0.35),
            Cracks = r.Int(0, 2),
        };
        // irregular rocks: more extreme proportions
        double irr = Math.Clamp(s.Irregularity, 0, 1);
        spec.Flatten *= 1 + irr * r.Range(-0.3, 0.25);
        spec.DepthRatio *= 1 + irr * r.Range(-0.3, 0.3);
        spec.Size *= 1 + irr * r.Range(-0.25, 0.3);
        switch (style)
        {
            case RockStyle.Pebble:
                spec.Points = 320;
                spec.Flatten = r.Range(0.45, 0.7);
                spec.CreaseAngle = 80;
                spec.Size *= 0.7;
                spec.Cracks = 0;
                break;
            case RockStyle.Stratified:
                spec.Points = 260;
                spec.Flatten = r.Range(0.45, 0.7);
                spec.Sink = r.Range(0.3, 0.45);
                spec.CreaseAngle = 28;
                spec.StrataSpacing = spec.Size * r.Range(0.07, 0.12);
                spec.StrataTilt = r.Range(-0.3, 0.3);
                break;
            default:
                spec.Points = 220;
                spec.CreaseAngle = 26 + 8 * (1 - rough);
                break;
        }
        return spec;
    }
}

/// <summary>
/// Rock built as the 3D convex hull of a cloud of points on a deformed ellipsoid.
/// Being convex, back-face culling gives exact hidden lines; shading follows Lambert's law per facet.
/// </summary>
public sealed class Rock : SceneElement
{
    private readonly RockSpec _spec;
    private readonly Rng _renderRng;
    private readonly Perlin _noise;
    private readonly List<Vec3> _v = [];
    private List<ConvexHull3D.Face> _faces = [];
    private readonly List<Vec3> _normals = [];
    private readonly Dictionary<(int, int), List<int>> _edges = [];
    private readonly List<(int face, List<Vec3> pts)> _cracks = [];
    private double _height, _footprint;
    private int[] _planeOf = [];

    /// <summary>Builds the rock hull, face normals, adjacency and fracture paths.</summary>
    /// <param name="spec">Rock shape and surface parameters.</param>
    /// <param name="rng">Seed stream used to derive independent shape and rendering streams.</param>
    public Rock(RockSpec spec, Rng rng)
    {
        _spec = spec;
        _renderRng = rng.Fork("render");
        _noise = new Perlin(rng.Fork("noise"));
        Build(rng.Fork("shape"));
    }

    /// <inheritdoc/>
    public override string Category => _spec.Style switch
    {
        RockStyle.Pebble => "Pebble",
        RockStyle.Stratified => "Stratified rock",
        _ => "Boulder",
    };

    /// <inheritdoc/>
    public override double FootprintRadius => _footprint;
    /// <inheritdoc/>
    public override double Height => _height;

    /// <summary>Constructs the deformed point cloud, projects fracture planes, builds the convex hull and creates facet-local cracks.</summary>
    /// <param name="r">Shape random stream.</param>
    private void Build(Rng r)
    {
        var s = _spec;
        double a = s.Size, b = s.Size * s.Flatten, c = s.Size * s.DepthRatio;
        double ox = r.Range(0, 100);
        var erosion = r.Fork("erosion");
        var bias = erosion.OnUnitSphere();
        double skew = s.Style == RockStyle.Pebble ? 0.09 : 0.12 + 0.10 * s.Roughness;
        double azimuth = erosion.Range(0, Math.PI * 2);

        // 1. rounded body in normalised space (unit-ish sphere, boxier for stratified rocks)
        var unit = new List<Vec3>(s.Points);
        for (int i = 0; i < s.Points; i++)
        {
            WorkCancellation.Check();
            var d = r.OnUnitSphere();
            if (s.Style == RockStyle.Stratified)
                d = new Vec3(Math.Sign(d.X) * Math.Pow(Math.Abs(d.X), 0.55), Math.Sign(d.Y) * Math.Pow(Math.Abs(d.Y), 0.55), Math.Sign(d.Z) * Math.Pow(Math.Abs(d.Z), 0.55));
            double k = s.Style == RockStyle.Pebble
                ? 1 + 0.07 * _noise.Signed(d.X * 1.4 + ox, d.Y * 1.4, d.Z * 1.4)
                : 1 + (0.06 + 0.12 * s.Roughness) * _noise.Signed(d.X * 1.6 + ox, d.Y * 1.6, d.Z * 1.6);
            // Low-frequency asymmetric erosion plus a small-scale surface variation.
            double lobe = _noise.Signed(d.X * 2.8 + ox, d.Y * 2.8 + 13, d.Z * 2.8);
            k *= 1 + skew * d.Dot(bias) + (s.Style == RockStyle.Pebble ? 0.025 : 0.045 * s.Roughness) * lobe;
            var u = d * k;
            // Horizontal shear makes one shoulder higher without adding disconnected geometry.
            u = u with { X = u.X + skew * 0.45 * u.Y * Math.Cos(azimuth), Z = u.Z + skew * 0.45 * u.Y * Math.Sin(azimuth) };
            unit.Add(u);
        }

        // 2. fracture planes: points beyond a plane are projected onto it, producing flat facets
        var planes = new List<(Vec3 n, double d)>();
        if (s.Style == RockStyle.Stratified)
        {
            planes.Add((new Vec3(r.Range(-0.15, 0.15), 1, r.Range(-0.15, 0.15)).Normalized(), r.Range(0.55, 0.75)));
            int sides = r.Int(3, 5);
            double phase = r.Range(0, Math.PI * 2);
            for (int i = 0; i < sides; i++)
            {
                double az = phase + 2 * Math.PI * i / sides + r.Range(-0.3, 0.3);
                planes.Add((new Vec3(Math.Cos(az), r.Range(-0.1, 0.25), Math.Sin(az)).Normalized(), r.Range(0.72, 0.9)));
            }
        }
        else if (s.Style == RockStyle.Boulder)
        {
            int cuts = 2 + (int)Math.Round(s.Roughness * 5 + r.Range(0, 1.5));
            for (int i = 0; i < cuts; i++)
            {
                var n = r.OnUnitSphere();
                if (n.Y < -0.25) n = n with { Y = -n.Y };
                planes.Add((n.Normalized(), r.Range(0.55, 0.86)));
            }
        }
        var planeOf = Enumerable.Repeat(-1, unit.Count).ToArray();
        for (int pass = 0; pass < 3; pass++)
        {
            for (int pi = 0; pi < planes.Count; pi++)
            {
                var (n, d) = planes[pi];
                for (int i = 0; i < unit.Count; i++)
                {
                    double excess = unit[i].Dot(n) - d;
                    if (excess > 1e-9) { unit[i] -= n * excess; planeOf[i] = pi; }
                }
            }
        }

        // 3. scale, sit on the ground (points below are flattened into the base)
        for (int i = 0; i < unit.Count; i++)
        {
            var u = unit[i];
            var p = new Vec3(u.X * a, u.Y * b + b * (1 - s.Sink), u.Z * c);
            if (p.Y <= 0) { p = p with { Y = 0 }; planeOf[i] = -2; }
            _v.Add(p + new Vec3(r.Range(-1e-4, 1e-4), r.Range(-1e-4, 1e-4), r.Range(-1e-4, 1e-4)));
        }
        _planeOf = planeOf;
        _faces = ConvexHull3D.Build(_v);
        foreach (var f in _faces)
            _normals.Add((_v[f.B] - _v[f.A]).Cross(_v[f.C] - _v[f.A]).Normalized());
        for (int i = 0; i < _faces.Count; i++)
        {
            WorkCancellation.Check();
            var f = _faces[i];
            foreach (var (u, w) in new[] { (f.A, f.B), (f.B, f.C), (f.C, f.A) })
            {
                var key = u < w ? (u, w) : (w, u);
                if (!_edges.TryGetValue(key, out var l)) _edges[key] = l = [];
                l.Add(i);
            }
        }
        _height = _v.Max(p => p.Y);
        _footprint = _v.Max(p => Math.Sqrt(p.X * p.X + p.Z * p.Z));

        // cracks on the largest facets
        if (s.Cracks > 0 && _faces.Count > 0)
        {
            var big = Enumerable.Range(0, _faces.Count)
                .Where(i => _normals[i].Y > -0.2)
                .OrderByDescending(i => Area(i)).Take(6).ToList();
            for (int k = 0; k < s.Cracks && big.Count > 0; k++)
            {
                int fi = big[r.Int(big.Count)];
                var f = _faces[fi];
                var n = _normals[fi];
                var u = (_v[f.B] - _v[f.A]).Normalized();
                var w = n.Cross(u);
                double w0 = r.Next(), w1 = r.Next() * (1 - w0);
                var p = _v[f.A] * (1 - w0 - w1) + _v[f.B] * w0 + _v[f.C] * w1;
                double ang = r.Range(0, Math.PI * 2);
                var pts = new List<Vec3> { p };
                for (int st = 0; st < 30; st++)
                {
                    ang += r.Range(-0.5, 0.5);
                    var np = p + (u * Math.Cos(ang) + w * Math.Sin(ang)) * (s.Size * 0.05);
                    if (!InTriangle(np, fi)) break;
                    pts.Add(np);
                    p = np;
                }
                if (pts.Count > 3)
                {
                    _cracks.Add((fi, pts));
                    // A subsidiary fracture starts on the main crack and stays on the same facet.
                    int junction = pts.Count / 2;
                    var start = pts[junction];
                    var tangent = (pts[junction] - pts[junction - 1]).Normalized();
                    var branch = (tangent * 0.45 + n.Cross(tangent) * (r.Sign() * 0.89)).Normalized();
                    var secondary = new List<Vec3> { start };
                    for (int step = 0; step < 8; step++)
                    {
                        var next = secondary[^1] + branch * (s.Size * 0.026);
                        if (!InTriangle(next, fi)) break;
                        secondary.Add(next);
                        branch = (branch + n.Cross(branch) * r.Range(-0.2, 0.2)).Normalized();
                    }
                    if (secondary.Count >= 3) _cracks.Add((fi, secondary));
                }
            }
        }
    }

    /// <summary>Fracture plane shared by the three vertices of a face, or -1 for rounded surface.</summary>
    /// <param name="fi">Index into the face list.</param>
    /// <returns>Plane index, -1 for rounded surface, or -2 for the ground base.</returns>
    private int FacePlane(int fi)
    {
        var f = _faces[fi];
        int p = _planeOf[f.A];
        return p != -1 && p == _planeOf[f.B] && p == _planeOf[f.C] ? p : -1;
    }

    /// <summary>Computes a triangular face area using the cross product.</summary>
    /// <param name="fi">Face index.</param>
    /// <returns>Area in squared world units.</returns>
    private double Area(int fi)
    {
        var f = _faces[fi];
        return (_v[f.B] - _v[f.A]).Cross(_v[f.C] - _v[f.A]).Length / 2;
    }

    /// <summary>Tests whether a coplanar point is inside the oriented triangular face.</summary>
    /// <param name="p">Point in local rock coordinates, on the face plane.</param>
    /// <param name="fi">Face index.</param>
    /// <returns>True if all three oriented edge tests pass.</returns>
    private bool InTriangle(Vec3 p, int fi)
    {
        var f = _faces[fi];
        var n = _normals[fi];
        var a = _v[f.A];
        var b = _v[f.B];
        var c = _v[f.C];
        return n.Dot((b - a).Cross(p - a)) >= 0 && n.Dot((c - b).Cross(p - b)) >= 0 && n.Dot((a - c).Cross(p - c)) >= 0;
    }

    /// <summary>Rotates a local face normal into world space.</summary>
    /// <param name="fi">Face index.</param>
    /// <returns>World-space unit normal.</returns>
    private Vec3 WorldNormal(int fi) => _normals[fi].RotateY(Yaw);

    /// <summary>Registers an approximate spherical shadow caster for the rock.</summary>
    /// <param name="casters">Scene shadow-caster registry.</param>
    /// <param name="options">Current rendering settings.</param>
    public override void EmitCasters(ShadowCasters casters, RenderOptions options)
    {
        if (_v.Count == 0) return;
        var c = new Vec3(_v.Average(p => p.X), _height * 0.45, _v.Average(p => p.Z));
        casters.AddSphere(ToWorld(c), _footprint * 0.7, 1, this, 0);
    }

    /// <summary>Projects the hull, emits its protected outline, visible creases, surface shading and fractures.</summary>
    /// <param name="ctx">Camera, lighting and rendering options.</param>
    /// <param name="items">Destination depth items; appends the rock if the hull is valid.</param>
    public override void Emit(RenderContext ctx, List<DepthItem> items)
    {
        if (_faces.Count == 0) return;
        var s = _spec;
        var opt = ctx.Options;
        var world = _v.Select(ToWorld).ToList();
        var sp = world.Select(ctx.Project).ToList();
        var centroid = new Vec3(world.Average(p => p.X), world.Average(p => p.Y), world.Average(p => p.Z));
        var item = new DepthItem(ctx.Depth(centroid));
        var silhouette = PolyOps.ConvexHull(sp);
        if (silhouette.Count >= 3)
        {
            var hull = new Polygon(silhouette);
            item.Occluders.Add(hull);
            // The projected convex hull is the exact exposed boundary, not a series of
            // independently wobbled face edges. Preserve its closure through cleanup.
            item.Strokes.Add(new Stroke(hull.ToClosedPolyline(), StrokeKind.Outline, BoundaryRole.Silhouette));
        }

        var front = new bool[_faces.Count];
        for (int i = 0; i < _faces.Count; i++) front[i] = WorldNormal(i).Dot(ctx.Camera.Toward) > 1e-4;
        double creaseCos = Math.Cos(s.CreaseAngle * Math.PI / 180);
        double wobble = s.Style == RockStyle.Pebble ? 0 : s.Size * 0.004 * (0.5 + s.Roughness);

        foreach (var (key, faces) in _edges)
        {
            if (faces.Count != 2) continue;
            bool f0 = front[faces[0]], f1 = front[faces[1]];
            if (!f0 && !f1) continue;
            // The outline was emitted once from the projected hull.
            if (f0 != f1) continue;
            int p0 = FacePlane(faces[0]), p1 = FacePlane(faces[1]);
            double dot = _normals[faces[0]].Dot(_normals[faces[1]]);
            bool planeBorder = p0 != p1 && (p0 >= 0 || p1 >= 0) && dot < Math.Cos(8 * Math.PI / 180);
            bool rounded = p0 < 0 && p1 < 0;
            if (!planeBorder && dot > (rounded ? Math.Cos(55 * Math.PI / 180) : creaseCos)) continue;
            var line = new List<Vec2> { sp[key.Item1], sp[key.Item2] };
            if (wobble > 0)
            {
                var res = PolyOps.Resample(line, 0.6);
                var nrm = (line[1] - line[0]).Normalized().Perp;
                for (int i = 1; i < res.Count - 1; i++)
                    res[i] += nrm * (wobble * _noise.Signed(res[i].X * 0.3, res[i].Y * 0.3));
                line = res;
            }
            if (item.Occluders.Count > 0)
                item.AddRange(Clip.Inside(line, item.Occluders[0]), StrokeKind.Detail);
            else item.Add(line, StrokeKind.Detail);
        }

        var light = -opt.Light;
        var rng = _renderRng.Fork(ctx.Camera.Kind.ToString());
        for (int i = 0; i < _faces.Count; i++)
        {
            WorkCancellation.Check();
            if (!front[i]) continue;
            var f = _faces[i];
            var tri = new Polygon([sp[f.A], sp[f.B], sp[f.C]]);
            double lambert = Math.Max(0, WorldNormal(i).Dot(light));
            var faceCenter = (world[f.A] + world[f.B] + world[f.C]) / 3;
            // shadows cast by trees and other rocks darken the facet as if it were turned away from the sun
            double shade = Math.Max(1 - lambert, 0.92 * ctx.ShadowAt(faceCenter + WorldNormal(i) * 0.05, this, 0));
            if (!opt.Shading) continue;
            int plane = FacePlane(i);
            if (plane < 0)
            {
                // rounded surface: stippling, denser in the shade
                double area = Math.Abs(tri.SignedArea());
                double expected = area * 1.1 * Math.Pow(shade, 2.2) / (opt.HatchSpacing * opt.HatchSpacing) * opt.TextureDensity;
                int count = (int)expected + (rng.Chance(expected - Math.Floor(expected)) ? 1 : 0);
                double dot = opt.HatchSpacing * 0.22;
                for (int k = 0; k < count; k++)
                {
                    double u = rng.Next(), v = rng.Next();
                    if (u + v > 1) { u = 1 - u; v = 1 - v; }
                    var p = sp[f.A] + (sp[f.B] - sp[f.A]) * u + (sp[f.C] - sp[f.A]) * v;
                    var end = p + Vec2.FromAngle(rng.Range(0, 6.28), dot);
                    // Keep the entire mark on the convex projected surface.
                    if (item.Occluders.Count == 0 || item.Occluders[0].Contains(end))
                        item.Add([p, end], StrokeKind.Hatch);
                    else
                        item.AddRange(Clip.Inside([p, end], item.Occluders[0]), StrokeKind.Hatch);
                }
                continue;
            }
            if (shade < 0.3) continue;
            if (opt.Hatch == HatchStyle.Dashed)
            {
                // same plate-wide dashed hatching as the plants; one seed per plane so the dashes run on across its triangles
                double tone = Math.Clamp(shade * 1.1 - 0.12, 0, 1);
                Shading.Hatch(ctx, item, tri, _ => tone, 1, seed: (uint)(plane * 7 + 3));
                continue;
            }
            // fracture facets: parallel lines, identical for every triangle of the same plane so they join up
            double angle;
            if (s.Style == RockStyle.Stratified) angle = 0;
            else
            {
                var n2 = ctx.Camera.ProjectDirection(WorldNormal(i));
                angle = n2.Length < 0.15 ? Math.PI / 4 : Math.Atan2(n2.Y, n2.X);
                angle = Math.Round(angle / (Math.PI / 12)) * (Math.PI / 12);
            }
            double spacing = shade switch { < 0.5 => opt.HatchSpacing * 2.2, < 0.72 => opt.HatchSpacing * 1.4, _ => opt.HatchSpacing * 0.9 };
            item.AddRange(Hatching.Lines(tri, angle, spacing), StrokeKind.Hatch);
            if (shade > 0.93 && s.Style != RockStyle.Stratified)
                item.AddRange(Hatching.Lines(tri, angle + Math.PI / 2, opt.HatchSpacing * 1.6), StrokeKind.Hatch);
        }

        // strata: intersections of horizontal-ish planes with the visible facets
        if (s.Style == RockStyle.Stratified)
        {
            var pn = new Vec3(Math.Sin(s.StrataTilt), Math.Cos(s.StrataTilt), 0).Normalized();
            double lo = _v.Min(p => p.Dot(pn)), hi = _v.Max(p => p.Dot(pn));
            // One layer stream for all views and shading settings.
            var strataRng = _renderRng.Fork("strata");
            double spacing = Math.Max(0.01, s.StrataSpacing);
            for (double o = lo + spacing * 0.6; o < hi; o += spacing * strataRng.Range(0.7, 1.3))
            {
                WorkCancellation.Check();
                for (int i = 0; i < _faces.Count; i++)
                {
                    WorkCancellation.Check();
                    if (!front[i]) continue;
                    var f = _faces[i];
                    var seg = PlaneTriangle(_v[f.A], _v[f.B], _v[f.C], pn, o);
                    if (seg is null) continue;
                    var (p0, p1) = seg.Value;
                    // Do not randomly delete individual facet segments: adjacent facets
                    // represent the same sedimentary layer and must meet at their shared edge.
                    item.Add([ctx.Project(ToWorld(p0)), ctx.Project(ToWorld(p1))], StrokeKind.Detail);
                }
            }
        }

        foreach (var (fi, pts) in _cracks)
        {
            if (!front[fi]) continue;
            item.Add(pts.Select(p => ctx.Project(ToWorld(p))).ToList(), StrokeKind.Detail);
        }
        items.Add(item);
    }

    /// <summary>Intersects a triangular face with a plane given by n dot p = o.</summary>
    /// <param name="a">First triangle vertex.</param>
    /// <param name="b">Second triangle vertex.</param>
    /// <param name="c">Third triangle vertex.</param>
    /// <param name="n">Plane normal.</param>
    /// <param name="o">Plane offset along the normal.</param>
    /// <returns>Two endpoints of the crossing segment, or null when no two crossings are found.</returns>
    private static (Vec3, Vec3)? PlaneTriangle(Vec3 a, Vec3 b, Vec3 c, Vec3 n, double o)
    {
        double da = a.Dot(n) - o, db = b.Dot(n) - o, dc = c.Dot(n) - o;
        var pts = new List<Vec3>(2);
        void Edge(Vec3 p, Vec3 q, double dp, double dq)
        {
            if ((dp > 0) != (dq > 0)) pts.Add(Vec3.Lerp(p, q, dp / (dp - dq)));
        }
        Edge(a, b, da, db);
        Edge(b, c, db, dc);
        Edge(c, a, dc, da);
        return pts.Count == 2 ? (pts[0], pts[1]) : null;
    }

    /// <summary>Projects the rock vertices onto the ground and appends their convex hull.</summary>
    /// <param name="light">Direction in which light travels.</param>
    /// <param name="ground">Destination polygons in ground X/Z coordinates.</param>
    public override void EmitShadows(Vec3 light, List<Polygon> ground)
    {
        var pts = _v.Select(p => ToGround(ToWorld(p), light)).ToList();
        var hull = PolyOps.ConvexHull(pts);
        if (hull.Count >= 3) ground.Add(new Polygon(hull));
    }
}
