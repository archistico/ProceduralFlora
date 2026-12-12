using ProceduralFlora.Processing;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Elements;

/// <summary>The three conifers of the STANDARD page.</summary>
public enum ConiferForm
{
    /// <summary>Fir/spruce: a cone of many stacked, overlapping tiers.</summary>
    Conical,
    /// <summary>Narrow column of short tiers (Serbian spruce, columnar juniper).</summary>
    Spire,
    /// <summary>A few flat, widely spaced layers of branches on a tall clear trunk (cedar, Araucaria).</summary>
    Tiered,
}

/// <summary>Parameters controlling the trunk, branch tiers and foliage of a layered conifer.</summary>
public sealed class LayeredConiferSpec
{
    /// <summary>Branch arrangement and crown profile of the conifer.</summary>
    public ConiferForm Form { get; set; } = ConiferForm.Conical;
    /// <summary>Nominal tree height in world units.</summary>
    public double Height { get; set; } = 130;
    /// <summary>Height of the lowest tier / height.</summary>
    public double CrownBase { get; set; } = 0.05;
    /// <summary>Radius of the widest tier / height.</summary>
    public double Width { get; set; } = 0.24;
    /// <summary>Number of branch tiers along the trunk.</summary>
    public int Tiers { get; set; } = 14;
    /// <summary>Nominal spray thickness relative to whorl spacing; actual thickness is bounded by branch length.</summary>
    public double Thickness { get; set; } = 0.8;
    /// <summary>Nominal number of radial branches per whorl (Tiered form).</summary>
    public int Pads { get; set; } = 4;
    /// <summary>How far the branches bow down (fraction of branch length).</summary>
    public double Droop { get; set; } = 0.12;
    /// <summary>Base radius of the trunk divided by tree height.</summary>
    public double TrunkRadiusRatio { get; set; } = 0.014;
    /// <summary>Size of the needle teeth of the fringe (world units).</summary>
    public double Needle { get; set; } = 1.2;
    /// <summary>Amount of foliage around 1 (spray width and exposed branch bases).</summary>
    public double Fullness { get; set; } = 1;
    /// <summary>Amount of variation in the generated branch tiers.</summary>
    public double Irregularity { get; set; } = 0.5;

    /// <summary>Creates seeded conifer parameters for the selected form and sliders.</summary>
    /// <param name="r">Deterministic specification stream.</param>
    /// <param name="s">Generation settings.</param>
    /// <returns>Conifer specification.</returns>
    public static LayeredConiferSpec Random(Rng r, GenerationSettings s)
    {
        var form = s.Variant switch
        {
            Variant.Conical => ConiferForm.Conical,
            Variant.Spire => ConiferForm.Spire,
            Variant.Tiered => ConiferForm.Tiered,
            _ => r.PickWeighted([ConiferForm.Conical, ConiferForm.Spire, ConiferForm.Tiered], [1.4, 1, 0.9]),
        };
        var spec = form switch
        {
            ConiferForm.Spire => new LayeredConiferSpec
            {
                Height = r.Range(120, 180), CrownBase = r.Range(0.02, 0.06), Width = r.Range(0.075, 0.1),
                Tiers = r.Int(15, 21), Thickness = r.Range(0.95, 1.2), Droop = r.Range(0.08, 0.15),
                TrunkRadiusRatio = r.Range(0.012, 0.016), Needle = r.Range(0.8, 1.1),
            },
            ConiferForm.Tiered => new LayeredConiferSpec
            {
                Height = r.Range(90, 150), CrownBase = r.Range(0.32, 0.5), Width = r.Range(0.30, 0.43),
                Tiers = r.Int(4, 7), Thickness = r.Range(0.19, 0.29), Pads = r.Int(3, 4), Droop = r.Range(0.06, 0.13),
                TrunkRadiusRatio = r.Range(0.012, 0.017), Needle = r.Range(0.9, 1.3),
            },
            _ => new LayeredConiferSpec
            {
                Height = r.Range(100, 160), CrownBase = r.Range(0.0, 0.06), Width = r.Range(0.2, 0.28),
                Tiers = r.Int(9, 13), Thickness = r.Range(0.9, 1.15), Droop = r.Range(0.12, 0.23),
                TrunkRadiusRatio = r.Range(0.014, 0.02), Needle = r.Range(1.0, 1.4),
            },
        };
        spec.Form = form;
        spec.Irregularity = Math.Clamp(s.Irregularity, 0, 1);
        spec.Height *= s.HeightScale * (1 + spec.Irregularity * r.Range(-0.12, 0.12));
        spec.CrownBase = Math.Clamp(spec.CrownBase * s.ClearK + (s.ClearTrunk - 0.5) * 0.12, 0, 0.75);
        spec.Width *= s.WidthK * (1 + spec.Irregularity * r.Range(-0.15, 0.15));
        spec.TrunkRadiusRatio *= s.WoodK;
        spec.Tiers = Math.Max(form == ConiferForm.Tiered ? 2 : 4, (int)Math.Round(spec.Tiers * s.BranchK));
        spec.Fullness = s.FoliageK;
        spec.Thickness *= s.MassK;
        spec.Pads = Math.Max(2, (int)Math.Round(spec.Pads * Math.Sqrt(s.FoliageK)));
        spec.Needle *= s.LeafSizeScale;
        return spec;
    }
}

/// <summary>
/// A trunk supporting irregular whorls of individual, curved 3D branches. Each branch carries a
/// tapered, lobed foliage spray; all views project the same geometry and share the R02 outline pipeline.
/// </summary>
public sealed class LayeredConifer : SceneElement
{
    /// <summary>Local branch geometry and its tapered three-dimensional foliage spray.</summary>
    /// <param name="Center">Branch root in local coordinates.</param>
    /// <param name="Azimuth">Horizontal direction in radians.</param>
    /// <param name="Length">Nominal branch length in local units.</param>
    /// <param name="HalfWidth">Nominal lateral foliage half-width in local units.</param>
    /// <param name="Thickness">Nominal vertical foliage extent in local units.</param>
    /// <param name="Start">Normalized branch position where foliage begins.</param>
    /// <param name="Rise">Relative vertical rise coefficient.</param>
    /// <param name="Droop">Relative downward curvature coefficient.</param>
    /// <param name="Sweep">Relative lateral curvature coefficient.</param>
    /// <param name="Phase">Angular phase of the lobe modulation in radians.</param>
    private sealed record Pad(Vec3 Center, double Azimuth, double Length, double HalfWidth,
        double Thickness, double Start, double Rise, double Droop, double Sweep, double Phase)
    {
        /// <summary>Horizontal unit vector along the branch azimuth.</summary>
        public Vec3 Forward => new(Math.Cos(Azimuth), 0, Math.Sin(Azimuth));
        /// <summary>Horizontal unit vector perpendicular to the branch azimuth.</summary>
        public Vec3 Side => new(-Math.Sin(Azimuth), 0, Math.Cos(Azimuth));
    }

    private readonly LayeredConiferSpec _spec;
    private readonly Rng _renderRng;
    private readonly Perlin _noise;
    private readonly List<Pad> _pads = [];
    private readonly List<Vec3> _trunk = [];
    private readonly List<double> _trunkR = [];
    private double _footprint, _top;
    private Vec3 _leaderTop;

    /// <summary>Builds a conifer with three-dimensional branches and foliage sprays.</summary>
    /// <param name="spec">Conifer morphology and dimensions.</param>
    /// <param name="rng">Deterministic element stream.</param>
    public LayeredConifer(LayeredConiferSpec spec, Rng rng)
    {
        _spec = spec;
        _renderRng = rng.Fork("render");
        _noise = new Perlin(rng.Fork("noise"));
        Build(rng.Fork("grow"));
    }

    /// <summary>Crown profile used to generate this tree.</summary>
    public ConiferForm Form => _spec.Form;
    /// <inheritdoc/>
    public override string Category => _spec.Form switch { ConiferForm.Spire => "Spire conifer", ConiferForm.Tiered => "Tiered conifer", _ => "Conical conifer" };
    /// <inheritdoc/>
    public override double FootprintRadius => _footprint;
    /// <inheritdoc/>
    public override double Height => _top;

    /// <summary>Evaluates the conifer&#x27;s relative radial extent at a given height.</summary>
    /// <param name="t">Normalized height along the trunk.</param>
    /// <returns>Relative branch extent.</returns>
    private double Profile(double t) => _spec.Form switch
    {
        // fir: straight cone, slightly bellied low down
        ConiferForm.Conical => Math.Pow(1 - t, 0.95) * (1 + 0.12 * Math.Sin(Math.PI * t)) + 0.04,
        // column: nearly parallel sides, rounded top
        ConiferForm.Spire => (0.82 + 0.18 * Math.Sin(Math.PI * Math.Min(1, t * 1.6))) * Math.Sqrt(Math.Max(0, 1 - Math.Pow(t, 3.2))) + 0.08,
        // layers shorten towards the top but stay broad
        _ => 1 - 0.55 * t,
    };

    /// <summary>Builds the trunk, branch groups and curved foliage sprays.</summary>
    /// <param name="r">Deterministic geometry stream.</param>
    private void Build(Rng r)
    {
        var s = _spec;
        double H = s.Height, irr = s.Irregularity;
        double baseY = H * s.CrownBase;
        double crownH = H - baseY;
        double Rmax = H * s.Width;
        // wind: the whole crown leans a little, the top more
        double windAz = r.Range(0, Math.PI * 2);
        var wind = new Vec3(Math.Cos(windAz), 0, Math.Sin(windAz)) * (H * 0.04 * irr * r.Range(0.2, 1));

        // trunk
        double r0 = H * s.TrunkRadiusRatio;
        for (int i = 0; i <= 24; i++)
        {
            double t = i / 24.0;
            _trunk.Add(new Vec3(0, H * t * 0.97, 0) + wind * (t * t));
            _trunkR.Add(r0 * (1 + 0.35 * Math.Exp(-t * 16)) * (1 - 0.85 * t) + 0.05);
        }

        bool tiered = s.Form == ConiferForm.Tiered;
        bool spire = s.Form == ConiferForm.Spire;
        int n = s.Tiers;
        double spacing = crownH / (n + 0.5);
        double az0 = r.Range(0, Math.PI * 2), sweepAz = r.Range(0, Math.PI * 2);
        double phase = r.Range(0, Math.PI * 2);
        for (int i = 0; i < n; i++)
        {
            WorkCancellation.Check();
            // Vary heights, rotation and reach independently. No alternating stacks of discs.
            var whorl = r.Fork(FormattableString.Invariant($"whorl:{i}"));
            double t = (i + 0.5) / n;
            double y = baseY + (i + 0.5 + whorl.Range(-0.28, 0.28) * irr) * spacing;
            double R = Rmax * Profile(t) * (1 + irr * (0.13 * Math.Sin(phase + t * 9) + whorl.Range(-0.12, 0.12)));
            if (tiered && i == n - 1) R *= 0.60;
            int count = tiered ? Math.Clamp(s.Pads + whorl.Int(-1, 1), 2, 5) : spire ? 3 : 4;
            if (!tiered && count > 3 && s.Fullness < 0.7) count--;
            double rotation = az0 + i * 2.399963229728653 + whorl.Range(-0.45, 0.45) * irr;
            for (int k = 0; k < count; k++)
            {
                var branch = r.Fork(FormattableString.Invariant($"whorl:{i}:branch:{k}"));
                double az = rotation + Math.Tau * k / count + branch.Range(-0.48, 0.48) * irr;
                double reach = 1 + (tiered ? 0.33 : 0.16) * irr * Math.Cos(az - sweepAz + t * 1.8);
                double len = Math.Max(0.2, R * reach * (1 + branch.Range(-0.28, 0.15) * (0.35 + irr)));
                double width = len * Math.Clamp((tiered ? 0.39 : spire ? 0.56 : 0.59) *
                    Math.Sqrt(s.Fullness) * branch.Range(0.82, 1.12), 0.20, 0.75);
                double th = Math.Max(0.18, Math.Min(len * (spire ? 0.70 : 0.48),
                    spacing * s.Thickness * (tiered ? 0.86 : 0.78) * branch.Range(0.75, 1.24)));
                double start = tiered ? Math.Clamp(0.32 - 0.16 * (s.Fullness - 0.9) + branch.Range(-0.07, 0.07), 0.16, 0.55)
                    : Math.Clamp(0.06 + (0.9 - s.Fullness) * 0.20, 0.0, 0.22);
                double rise = spire ? branch.Range(0.24, 0.50) : tiered ? branch.Range(-0.09, 0.13) : branch.Range(-0.15, 0.03) + 0.16 * t;
                double droop = s.Droop * branch.Range(0.7, 1.25);
                double anchorY = y + spacing * branch.Range(-0.34, 0.34) * (0.35 + irr);
                // Keep low branches above the ground, including their drooping needles.
                anchorY = Math.Max(anchorY, th + len * (Math.Max(0, droop) + Math.Max(0, -rise)) + s.Needle);
                var axis = new Vec3(0, anchorY, 0) + wind * Math.Pow(anchorY / H, 2);
                var pad = new Pad(axis, az, len, width, th, start, rise, droop,
                    branch.Range(-0.20, 0.20) * (0.35 + irr), branch.Range(0, Math.Tau));
                _pads.Add(pad);
            }
        }
        // Bound the actual sampled crown, rather than a nominal circular tier radius.
        _top = H;
        foreach (var p in _pads)
            foreach (var q in Cloud(p))
            {
                _footprint = Math.Max(_footprint, Math.Sqrt(q.X * q.X + q.Z * q.Z) + s.Needle);
                _top = Math.Max(_top, q.Y + s.Needle);
            }
        // Extend the continuous trunk to the highest branch attachment.
        double topTier = _pads.Count > 0 ? _pads.Max(p => p.Center.Y) : H;
        for (int i = 0; i < _trunk.Count; i++)
        {
            double t = i / (double)(_trunk.Count - 1);
            _trunk[i] = new Vec3(0, topTier * t, 0) + wind * Math.Pow(topTier * t / H, 2);
        }
        _leaderTop = new Vec3(0, Math.Max(H, topTier + H * 0.015), 0) + wind * Math.Pow(Math.Max(H, topTier + H * 0.015) / H, 2);
        _top = Math.Max(_top, _leaderTop.Y);
    }

    /// <summary>Curved branch axis, anchored to the trunk at t=0.</summary>
    /// <param name="p">Foliage pad.</param>
    /// <param name="t">Normalized position along the pad.</param>
    /// <returns>Local point on the curved spine.</returns>
    private static Vec3 Spine(Pad p, double t) => p.Center + p.Forward * (p.Length * t)
        + p.Side * (p.Length * p.Sweep * Math.Sin(Math.PI * t / 2) * t)
        + Vec3.UnitY * (p.Length * (p.Rise * t - p.Droop * Math.Sin(Math.PI * t) + 0.035 * t * t * t));

    /// <summary>Asymmetric lobed spray around a branch, narrowing at both ends. All dimensions live in 3D.</summary>
    /// <param name="p">Foliage pad.</param>
    /// <param name="u">Longitudinal coordinate.</param>
    /// <param name="angle">Angle around the longitudinal axis in radians.</param>
    /// <returns>Local surface point.</returns>
    private static Vec3 Surface(Pad p, double u, double angle)
    {
        double t = p.Start + (1 - p.Start) * u;
        double taper = Math.Pow(Math.Max(0, Math.Sin(Math.PI * u)), 0.75);
        double lateral = Math.Cos(angle), vertical = Math.Sin(angle);
        double lobes = 1 + 0.16 * Math.Sin(5 * Math.PI * u + p.Phase + lateral * 1.3)
                         + 0.10 * Math.Sin(9 * Math.PI * u - p.Phase + lateral);
        return Spine(p, t) + p.Side * (lateral * p.HalfWidth * taper * lobes * (1.10 - 0.24 * u))
            + Vec3.UnitY * (vertical * p.Thickness * taper * (vertical >= 0 ? 1 : 0.74) * (1.12 - 0.28 * u));
    }

    /// <summary>Samples the surface of a foliage spray for projection.</summary>
    /// <param name="p">Foliage pad.</param>
    /// <returns>Local-space point cloud.</returns>
    private static List<Vec3> Cloud(Pad p)
    {
        var pts = new List<Vec3>(25 * 12);
        for (int i = 0; i <= 24; i++)
        for (int j = 0; j < 12; j++)
            pts.Add(Surface(p, i / 24.0, Math.Tau * j / 12));
        return pts;
    }

    /// <summary>Registers approximate shadow casters for the conifer.</summary>
    /// <param name="casters">Destination caster registry.</param>
    /// <param name="options">Current rendering options.</param>
    public override void EmitCasters(ShadowCasters casters, RenderOptions options)
    {
        for (int i = 2; i < _trunk.Count; i += 2)
            casters.AddCapsule(ToWorld(_trunk[i - 2]), ToWorld(_trunk[i]), _trunkR[i - 2], 1, this, -1);
        for (int pi = 0; pi < _pads.Count; pi++)
        {
            WorkCancellation.Check();
            var p = _pads[pi];
            var a = Spine(p, p.Start + (1 - p.Start) * 0.24);
            var b = Spine(p, p.Start + (1 - p.Start) * 0.74);
            // Approximate the spray with a soft capsule (same approximation used by the rest of the renderer).
            casters.AddCapsule(ToWorld(a), ToWorld(b), Math.Max(p.Thickness, p.HalfWidth * 0.55), 0.50, this, pi);
        }
    }

    /// <inheritdoc/>
    internal override List<Stroke> PlanBranches(RenderContext ctx)
    {
        var result = new List<Stroke>();
        var pivot = ctx.Project(Position);
        double growth = Math.Clamp(ctx.Options.Growth, 0.02, 1);
        double k = growth < 0.999 ? Math.Pow(growth, 0.85) : 1;
        foreach (var pad in _pads)
        {
            WorkCancellation.Check();
            var pts = Enumerable.Range(0, 9).Select(i => pivot + (ctx.Project(ToWorld(Spine(pad, i / 8d))) - pivot) * k).ToList();
            if (PolyOps.Length(pts) > 0.05) result.Add(new Stroke(pts, StrokeKind.Detail));
        }
        return result;
    }

    /// <summary>Emits the projected trunk, branches and foliage with silhouette classification.</summary>
    /// <param name="ctx">Rendering context.</param>
    /// <param name="items">Destination depth items.</param>
    public override void Emit(RenderContext ctx, List<DepthItem> items)
    {
        var opt = ctx.Options;
        var cam = ctx.Camera;
        bool plan = cam.Kind == ViewKind.Plan;

        // trunk (behind the foliage)
        var tp = _trunk.Select(p => ctx.Project(ToWorld(p))).ToList();
        if (ctx.Diagnostics is { } diagnostic)
        {
            double g = Math.Clamp(opt.Growth, 0.02, 1);
            double k = g < 0.999 ? Math.Pow(g, 0.85) : 1;
            diagnostic.Axis("trunk", null, _trunk.Select(ToWorld).ToList(), _trunkR, Position, k);
            diagnostic.Axis("leader", "trunk", [ToWorld(_trunk[^1]), ToWorld(_leaderTop)], [], Position, k);
            for (int pi = 0; pi < _pads.Count; pi++)
                diagnostic.Axis("spray/" + pi, "trunk", Enumerable.Range(0, 9)
                    .Select(i => ToWorld(Spine(_pads[pi], i / 8d))).ToList(), [], Position, k);
        }
        var (tl, tr) = PolyOps.Tube(tp, _trunkR);
        var trunkPoly = Shading.TubePolygon(tl, tr);
        var trunk = new DepthItem(ctx.Depth(ToWorld(_trunk[0])) - _footprint * 1.2);
        if (!plan)
        {
            trunk.Occluders.Add(trunkPoly);
            trunk.Add(tl, StrokeKind.Outline);
            trunk.Add(tr, StrokeKind.Outline);
            var tw = _trunk.Select(ToWorld).ToList();
            var up = tp[^1] - tp[0];
            Shading.Hatch(ctx, trunk, trunkPoly, Shading.Cylinder(ctx, tp, tl, _trunkR, tw, this, -1, 0.5, -0.15), 0.8,
                Math.Atan2(up.Y, up.X), 11, keepAngle: opt.Hatch == HatchStyle.Dashed,
                engravingAngle: up.Length > 1e-8 ? Math.Atan2(up.Y, up.X) : null);
            // bark: a few long vertical lines on the shaded half
            var rng = _renderRng.Fork("bark");
            for (int k = 0; k < 3; k++)
            {
                double side = rng.Range(0.15, 0.7);
                var line = new List<Vec2>();
                for (int i = 0; i < tp.Count; i++) line.Add(Vec2.Lerp(tp[i], tr[i], side));
                double from = rng.Range(0, 0.3), to = rng.Range(0.25, 0.6);
                int i0 = (int)(from * (line.Count - 1)), i1 = Math.Max(i0 + 1, (int)(to * (line.Count - 1)));
                trunk.Add(line.GetRange(i0, i1 - i0 + 1), StrokeKind.Detail);
            }
        }
        items.Add(trunk);
        if (!plan)
        {
            // leader: a short terminal shoot above the top attachment
            var leader = new DepthItem(ctx.Depth(ToWorld(_leaderTop)) + _footprint * 1.2);
            var lt = ctx.Project(ToWorld(_leaderTop));
            var lb = tp[^1];
            leader.Add([lb, lt], StrokeKind.Outline);
            items.Add(leader);
        }

        for (int pi = 0; pi < _pads.Count; pi++)
        {
            WorkCancellation.Check();
            EmitPad(ctx, items, pi);
        }

        if (plan && opt.PlanStyle == PlanStyle.Inherit)
        {
            // centre cross of the STANDARD plans
            var c = ctx.Project(ToWorld(_trunk[^1]));
            double k = Math.Max(1, _spec.Height * 0.012);
            var cross = new DepthItem(ctx.Depth(ToWorld(_trunk[^1])) + 10);
            cross.Add([c + new Vec2(-k, 0), c + new Vec2(k, 0)], StrokeKind.Detail);
            cross.Add([c + new Vec2(0, -k), c + new Vec2(0, k)], StrokeKind.Detail);
            items.Add(cross);
        }
    }

    /// <summary>Projects one foliage spray and adds its contours and details.</summary>
    /// <param name="ctx">Rendering context.</param>
    /// <param name="items">Destination depth items.</param>
    /// <param name="pi">Index of the foliage pad.</param>
    private void EmitPad(RenderContext ctx, List<DepthItem> items, int pi)
    {
        var p = _pads[pi];
        var opt = ctx.Options;
        var cam = ctx.Camera;
        bool plan = cam.Kind == ViewKind.Plan;
        var rng = _renderRng.Fork(pi);
        var world = Cloud(p).Select(ToWorld).ToList();
        var pts = world.Select(ctx.Project).ToList();
        var cw = ToWorld(Spine(p, p.Start + (1 - p.Start) * 0.48));
        var c = ctx.Project(cw);

        // silhouette: star-shaped envelope of the projected surface around the projected centre
        var env = Envelope(pts, c, 48);
        if (env.Count < 6) return;
        // needle fringe: teeth hang under the tiers in elevation, spread all around in plan
        var hang = plan ? Vec2.Zero : -cam.ProjectDirection(Vec3.UnitY).Normalized();
        double tooth = Math.Max(0.04, Math.Min(_spec.Needle * (plan ? 0.52 : 0.64), p.Length * 0.08));
        var outline = Fringe(env, tooth, hang, rng);
        var poly = new Polygon(outline);
        // Branch sprays own their real projected depth, not the order of the whorls.
        double depth = ctx.Depth(cw);
        EmitBranch(ctx, items, p, depth);
        var item = new DepthItem(depth);
        item.Occluders.Add(poly);

        var bb = BBox.From(env);
        double hw = Math.Max(bb.Width / 2, 1e-3), hh = Math.Max(bb.Height / 2, 1e-3);
        var mid = new Vec2((bb.MinX + bb.MaxX) / 2, (bb.MinY + bb.MaxY) / 2);
        if (opt.LocalSurfaceDepth)
            item.SurfaceDepth = new SurfaceDepthProfile(mid, new Vec2(1/hw,0), new Vec2(0,1/hh),
                ctx.Depth(cw), Math.Max(0, p.Thickness));
        var toLight = ctx.ToLight;
        double Tone(Vec2 q)
        {
            // Approximate spray normals from its projected bounding ellipse: lit top-left, dark underside
            var d = new Vec2((q.X - mid.X) / hw, (q.Y - mid.Y) / hh);
            double l = d.Length;
            if (l > 0.999) d *= 0.999 / l;
            double z = Math.Sqrt(Math.Max(0, 1 - d.LengthSquared));
            var normal = (ctx.Unproject(d) + cam.Toward * z).Normalized();
            double diffuse = Math.Max(0, normal.Dot(toLight));
            var surface = cw + ctx.Unproject(new Vec2(q.X - c.X, q.Y - c.Y)) + cam.Toward * (z * p.Thickness);
            double shadow = ctx.ShadowAt(surface, this, pi);
            if (opt.DrawingStyle == DrawingStyle.OrganicSketch)
                return DrawingStyles.OrganicTone(diffuse, shadow, ctx.ContactAt(surface, this, pi));
            if (opt.DrawingStyle is DrawingStyle.ArchitecturalEngraving or DrawingStyle.FacetedSketch)
                return DrawingStyles.EngravingTone(diffuse, shadow, ctx.ContactAt(surface, this, pi));
            // in elevation, the part of the tier tucked under the next one is dark
            double under = plan ? 0 : Math.Clamp((q.Y - mid.Y) / hh * 0.36 + 0.05, 0, 0.42);
            return Math.Clamp(1.02 * (1 - diffuse) + 0.43 * shadow + 0.32 * under - 0.30, 0, 1);
        }

        if (ctx.Diagnostics is { } diagnostic)
        {
            double g = Math.Clamp(opt.Growth, 0.02, 1);
            double k = g < 0.999 ? Math.Pow(g, 0.85) : 1;
            diagnostic.Mass(item, poly, cw, null, Position, k);
        }
        FoliageOutlines.Add(item, poly, opt, c, ctx.TowardLight, opt.LostEdges * 0.6,
            opt.Shading ? Tone : null, _noise, 0.4 / _spec.Needle, _spec.Needle * 0.8);
        var sprayAxis = ctx.Project(ToWorld(Spine(p, 1))) - ctx.Project(ToWorld(Spine(p, p.Start)));
        Shading.Hatch(ctx, item, poly, Tone, 1, seed: (uint)pi * 13 + 7,
            engravingAngle: sprayAxis.Length > 1e-8 ? Math.Atan2(sprayAxis.Y, sprayAxis.X) : null, facetSurface: true);

        // texture: branching needle strokes on the lit and half-lit parts, aligned with the spray
        if (opt.TextureDensity > 0)
        {
            double step = Math.Max(0.25, _spec.Needle * 2.8);
            var b = poly.Bounds;
            double density = (plan ? 0.20 : 0.34) * opt.TextureDensity * Math.Min(1.4, _spec.Fullness);
            var direction = (ctx.Project(ToWorld(Spine(p, 0.9))) - ctx.Project(ToWorld(Spine(p, 0.2)))).Normalized();
            if (direction.LengthSquared < 1e-8) direction = new Vec2(0, -1);
            for (double y = b.MinY; y <= b.MaxY; y += step)
            for (double x = b.MinX; x <= b.MaxX; x += step)
            {
                var q = new Vec2(x + rng.Range(-0.45, 0.45) * step, y + rng.Range(-0.45, 0.45) * step);
                if (!poly.Contains(q)) continue;
                double tone = opt.Shading ? Tone(q) : 0.3;
                if (tone > 0.75 || !rng.Chance(density * (0.4 + 0.8 * Math.Sin(Math.PI * Math.Min(1, tone * 1.4 + 0.1))))) continue;
                double size = _spec.Needle * rng.Range(0.75, 1.35);
                var d = direction.Rotate(rng.Range(-0.55, 0.55)) * size;
                var side = d.Perp * 0.43;
                item.AddRange(Clip.Inside([q - d * 0.5, q + d * 0.7], poly), StrokeKind.Detail);
                item.AddRange(Clip.Inside([q - d * 0.15 - side, q + d * 0.25, q - d * 0.15 + side], poly), StrokeKind.Detail);
            }
        }
        items.Add(item);
    }

    /// <summary>Visible wood supporting each spray, with a tapered, curved axis.</summary>
    /// <param name="ctx">Rendering context.</param>
    /// <param name="items">Destination depth items.</param>
    /// <param name="p">Foliage pad supported by the branch.</param>
    /// <param name="depth">Camera depth used for ordering.</param>
    private void EmitBranch(RenderContext ctx, List<DepthItem> items, Pad p, double depth)
    {
        // Dense sprays conceal their bases; for sparse crowns the wood remains legible.
        if (_spec.Form != ConiferForm.Tiered && p.Start < 0.10) return;
        double end = Math.Min(0.82, p.Start + 0.30);
        var axis = Enumerable.Range(0, 7).Select(i => ctx.Project(ToWorld(Spine(p, end * i / 6)))).ToList();
        if (PolyOps.Length(axis) < 0.05) return;
        double root = Math.Min(_spec.Height * _spec.TrunkRadiusRatio * 0.46, p.Length * 0.045);
        var radii = Enumerable.Range(0, axis.Count).Select(i => Math.Max(0.025, root * (1 - 0.85 * i / (axis.Count - 1)))).ToList();
        var (left, right) = PolyOps.Tube(axis, radii);
        var item = new DepthItem(depth - 1e-4);
        item.Occluders.Add(Shading.TubePolygon(left, right));
        item.Add(left, StrokeKind.Outline);
        item.Add(right, StrokeKind.Outline);
        items.Add(item);
    }

    /// <summary>Maximum distance of the points per angular bin around <paramref name="c"/>, as a smooth closed outline.</summary>
    /// <param name="pts">Projected sample points.</param>
    /// <param name="bins">Number of angular bins.</param>
    /// <returns>Implicitly closed outline.</returns>
    /// <param name="c">Centre of the radial envelope.</param>
    private static List<Vec2> Envelope(List<Vec2> pts, Vec2 c, int bins)
    {
        var r = new double[bins];
        foreach (var q in pts)
        {
            var d = q - c;
            double a = Math.Atan2(d.Y, d.X);
            int b = (int)((a + Math.PI) / (Math.PI * 2) * bins) % bins;
            r[b] = Math.Max(r[b], d.Length);
        }
        // Interpolate gaps circularly using the original samples, not previous fill results.
        double max = r.Max();
        if (max <= 0) return [];
        var raw = (double[])r.Clone();
        for (int b = 0; b < bins; b++)
        {
            if (raw[b] > 0) continue;
            int l = 1, n = 1;
            while (l < bins && raw[(b - l + bins) % bins] <= 0) l++;
            while (n < bins && raw[(b + n) % bins] <= 0) n++;
            r[b] = (raw[(b - l + bins) % bins] * n + raw[(b + n) % bins] * l) / (l + n);
        }
        var smooth = new double[bins];
        for (int b = 0; b < bins; b++)
            smooth[b] = 0.25 * r[(b - 1 + bins) % bins] + 0.5 * r[b] + 0.25 * r[(b + 1) % bins];
        var res = new List<Vec2>(bins);
        for (int b = 0; b < bins; b++)
        {
            double a = -Math.PI + (b + 0.5) / bins * Math.PI * 2;
            res.Add(c + Vec2.FromAngle(a, Math.Max(smooth[b], max * 0.04)));
        }
        return res;
    }

    /// <summary>Grouped, fine needle fringe along a closed outline; longer underneath.</summary>
    /// <param name="closed">Implicitly closed input outline.</param>
    /// <param name="tooth">Nominal fringe size in drawing units.</param>
    /// <param name="hang">Projected direction of drooping needles.</param>
    /// <param name="rng">Deterministic fringe stream.</param>
    /// <returns>Implicitly closed polyline with a needle fringe.</returns>
    private static List<Vec2> Fringe(List<Vec2> closed, double tooth, Vec2 hang, Rng rng)
    {
        // Limit contour complexity per spray; the number of sprays now exceeds the old number of rings.
        double perimeter = PolyOps.Length(closed) + closed[^1].DistanceTo(closed[0]);
        var pts = PolyOps.ResampleClosed(closed, Math.Max(perimeter / 90, Math.Max(0.16, tooth * 0.95)));
        if (pts.Count < 6) return closed;
        double sign = new Polygon(pts).SignedArea() > 0 ? -1 : 1;
        var res = new List<Vec2>(pts.Count * 2);
        for (int i = 0; i < pts.Count; i++)
        {
            var a = pts[i];
            var b = pts[(i + 1) % pts.Count];
            var nrm = (b - a).Perp.Normalized() * sign;
            double down = hang.LengthSquared > 0 ? Math.Max(0, nrm.Dot(hang)) : 0;
            double up = hang.LengthSquared > 0 ? Math.Max(0, -nrm.Dot(hang)) : 0;
            // Small groups of needles, with shorter irregular tips instead of a uniform sawtooth.
            double cluster = 0.70 + 0.30 * Math.Sin(i * 0.68 + pts.Count * 0.13);
            double h = tooth * rng.Range(0.18, 0.72) * cluster * (1 + 0.85 * down) * (1 - 0.45 * up);
            if (rng.Chance(0.09)) h *= 1.45;
            var dir = hang.LengthSquared > 0 ? Vec2.Lerp(nrm, hang, 0.6 * down).Normalized() : nrm;
            res.Add(a);
            res.Add(Vec2.Lerp(a, b, rng.Range(0.24, 0.76)) + dir * h);
        }
        return res;
    }

    /// <summary>Emits ground shadow approximations for the conifer.</summary>
    /// <param name="light">Light travel direction.</param>
    /// <param name="ground">Destination ground polygons.</param>
    public override void EmitShadows(Vec3 light, List<Polygon> ground)
    {
        for (int i = 1; i < _trunk.Count; i++)
        {
            var q = SegmentShadow(ToWorld(_trunk[i - 1]), ToWorld(_trunk[i]), _trunkR[i - 1], _trunkR[i], light);
            if (q is not null) ground.Add(q);
        }
        foreach (var p in _pads)
        {
            if (_spec.Form == ConiferForm.Tiered || p.Start >= 0.10)
            {
                double root = Math.Min(_spec.Height * _spec.TrunkRadiusRatio * 0.46, p.Length * 0.045);
                var wood = SegmentShadow(ToWorld(p.Center), ToWorld(Spine(p, p.Start + 0.30)), root, root * 0.18, light);
                if (wood is not null) ground.Add(wood);
            }
            var cloud = Cloud(p).Select(q => ToGround(ToWorld(q), light)).ToList();
            var hull = PolyOps.ConvexHull(cloud);
            if (hull.Count >= 3) ground.Add(new Polygon(hull));
        }
    }
}
