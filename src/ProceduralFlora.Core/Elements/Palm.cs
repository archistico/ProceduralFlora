using ProceduralFlora.Processing;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Elements;

/// <summary>The three palms of the STANDARD page.</summary>
public enum PalmStyle
{
    /// <summary>Slender curved trunk, long arching pinnate fronds, coconuts under the crown.</summary>
    Coconut,
    /// <summary>Straight thick trunk covered by a lattice of leaf bases, dense crown of stiff pinnate fronds.</summary>
    Date,
    /// <summary>Very tall slender trunk, palmate fan leaves and a hanging skirt of dead leaves (Washingtonia).</summary>
    Fan,
}

/// <summary>Generation parameters for pinnate coconut/date palms and palmate fan palms.</summary>
public sealed class PalmSpec
{
    /// <summary>Morphological family selecting the trunk and frond construction.</summary>
    public PalmStyle Style { get; set; } = PalmStyle.Coconut;
    /// <summary>Nominal trunk height in world units, before fronds extend the crown.</summary>
    public double Height { get; set; } = 100;
    /// <summary>Base trunk radius divided by nominal height.</summary>
    public double TrunkRadiusRatio { get; set; } = 0.022;
    /// <summary>Horizontal offset of the crown / height.</summary>
    public double Lean { get; set; } = 0.12;
    /// <summary>Nominal number of living fronds distributed around the crown.</summary>
    public int Fronds { get; set; } = 16;
    /// <summary>Frond length / height.</summary>
    public double FrondLength { get; set; } = 0.34;
    /// <summary>Nominal number of leaflet subdivisions used to construct the frond or fan.</summary>
    public int Leaflets { get; set; } = 36;
    /// <summary>Leaflet length relative to frond length; also scales the fan blade.</summary>
    public double LeafletLength { get; set; } = 0.26;
    /// <summary>Controls the downward inclination of leaflet tips or fan segments.</summary>
    public double LeafletDroop { get; set; } = 0.6;
    /// <summary>Controls curvature and downward bending of the rachis or fan petiole.</summary>
    public double Gravity { get; set; } = 0.45;
    /// <summary>Nominal trunk surface ring spacing in world units, also used to size date-palm lattice details.</summary>
    public double RingSpacing { get; set; } = 1.6;
    /// <summary>Nominal number of fruit bodies near the crown.</summary>
    public int Fruits { get; set; } = 8;
    /// <summary>Nominal number of dead pinnate fronds retained below the crown.</summary>
    public int DeadFronds { get; set; } = 2;
    /// <summary>Length of the skirt of dead leaves (fan palms) / height.</summary>
    public double Skirt { get; set; }
    /// <summary>0..1: S-curved trunk, uneven and broken fronds.</summary>
    public double Irregularity { get; set; } = 0.5;

    /// <summary>Selects a palm style and derives its dimensions and detail counts from the seeded source and controls.</summary>
    /// <param name="r">Random source consumed by style selection and parameter sampling.</param>
    /// <param name="s">Generation settings, including an explicit variant or Auto.</param>
    /// <returns>New style-specific specification.</returns>
    public static PalmSpec Random(Rng r, GenerationSettings s)
    {
        var style = s.Variant switch
        {
            Variant.Coconut => PalmStyle.Coconut,
            Variant.Date => PalmStyle.Date,
            Variant.Fan => PalmStyle.Fan,
            _ => r.PickWeighted([PalmStyle.Coconut, PalmStyle.Date, PalmStyle.Fan], [1, 1, 0.8]),
        };
        var spec = style switch
        {
            PalmStyle.Date => new PalmSpec
            {
                Height = r.Range(70, 110),
                TrunkRadiusRatio = r.Range(0.032, 0.042),
                Lean = r.Range(0, 0.03),
                Fronds = r.Int(20, 28),
                FrondLength = r.Range(0.36, 0.46),
                Leaflets = r.Int(14, 20),
                LeafletLength = r.Range(0.13, 0.18),
                LeafletDroop = r.Range(0.15, 0.4),
                Gravity = r.Range(0.18, 0.35),
                RingSpacing = r.Range(2.2, 3.0),
                Fruits = r.Chance(0.5) ? r.Int(4, 9) : 0,
                DeadFronds = r.Int(1, 4),
            },
            PalmStyle.Fan => new PalmSpec
            {
                Height = r.Range(130, 190),
                TrunkRadiusRatio = r.Range(0.011, 0.015),
                Lean = r.Range(0, 0.04),
                Fronds = r.Int(8, 12),
                FrondLength = r.Range(0.09, 0.12),
                Leaflets = r.Int(20, 28),
                LeafletLength = r.Range(0.5, 0.65),
                LeafletDroop = r.Range(0.1, 0.3),
                Gravity = r.Range(0.1, 0.25),
                RingSpacing = r.Range(1.0, 1.6),
                Fruits = 0,
                DeadFronds = 0,
                Skirt = r.Range(0.22, 0.32),
            },
            _ => new PalmSpec
            {
                Height = r.Range(90, 140),
                TrunkRadiusRatio = r.Range(0.013, 0.018),
                Lean = r.Range(0.08, 0.24),
                Fronds = r.Int(11, 16),
                FrondLength = r.Range(0.3, 0.4),
                Leaflets = r.Int(16, 24),
                LeafletLength = r.Range(0.2, 0.28),
                LeafletDroop = r.Range(0.6, 1.0),
                Gravity = r.Range(0.45, 0.7),
                RingSpacing = r.Range(1.2, 1.8),
                Fruits = r.Chance(0.75) ? r.Int(5, 12) : 0,
                DeadFronds = r.Int(0, 2),
            },
        };
        spec.Style = style;
        spec.Irregularity = Math.Clamp(s.Irregularity, 0, 1);
        // sliders: the trunk is the "clear trunk" of a palm, the fronds its crown
        spec.Height *= s.HeightScale * Math.Sqrt(s.ClearK);
        spec.FrondLength *= s.WidthK / Math.Sqrt(s.ClearK);
        spec.TrunkRadiusRatio *= s.WoodK;
        spec.Fronds = Math.Max(5, (int)Math.Round(spec.Fronds * s.BranchK));
        spec.Leaflets = Math.Max(10, (int)Math.Round(spec.Leaflets * s.FoliageK));
        spec.LeafletLength *= s.MassK * s.LeafSizeScale;
        if (style == PalmStyle.Coconut) spec.Lean *= 0.5 + 1.2 * spec.Irregularity;
        return spec;
    }
}

/// <summary>Palm: ringed or latticed trunk and a crown of pinnate fronds or palmate fans, drawn with zig-zag leaflets.</summary>
public sealed class Palm : SceneElement
{
    /// <summary>One pinnate leaflet represented by its local base and tip.</summary>
    /// <param name="Base">Attachment point on the rachis.</param>
    /// <param name="Tip">Free endpoint of the leaflet.</param>
    /// <param name="Side">Side of the rachis, minus one or plus one.</param>
    private sealed record Leaflet(Vec3 Base, Vec3 Tip, int Side);
    /// <summary>One pinnate frond, including its sampled axis and leaflets.</summary>
    /// <param name="Rachis">Ordered local axis samples from base to tip.</param>
    /// <param name="Leaflets">Individual leaflets attached to the axis.</param>
    /// <param name="Dead">True for a dead frond, rendered with different depth bias and line style.</param>
    private sealed record Frond(List<Vec3> Rachis, List<Leaflet> Leaflets, bool Dead);
    /// <summary>Palmate leaf: hub at the end of the petiole, segment tips and notches between them.</summary>
    private sealed record Fan(Vec3 Hub, List<Vec3> Petiole, List<Vec3> Tips, List<Vec3> Notches);

    private readonly PalmSpec _spec;
    private readonly Rng _renderRng;
    private readonly List<Vec3> _trunk = [];
    private readonly List<double> _trunkR = [];
    private readonly List<Frond> _fronds = [];
    private readonly List<Fan> _fans = [];
    private double _footprint, _top;

    /// <summary>Builds the trunk and fronds with separate seeded growth and rendering streams.</summary>
    /// <param name="spec">Palm specification retained by the element; treat as read-only after construction.</param>
    /// <param name="rng">Random source from which the element derives deterministic streams.</param>
    public Palm(PalmSpec spec, Rng rng)
    {
        _spec = spec;
        _renderRng = rng.Fork("render");
        Build(rng.Fork("grow"));
    }

    /// <summary>Resolved style of the generated palm.</summary>
    public PalmStyle Style => _spec.Style;
    /// <inheritdoc/>
    public override string Category => _spec.Style switch { PalmStyle.Date => "Date palm", PalmStyle.Fan => "Fan palm", _ => "Coconut palm" };
    /// <inheritdoc/>
    public override double FootprintRadius => _footprint;
    /// <inheritdoc/>
    public override double Height => _top;

    /// <summary>Constructs the trunk and dispatches to the appropriate crown builder.</summary>
    /// <param name="r">Dedicated random source for growth.</param>
    private void Build(Rng r)
    {
        var s = _spec;
        double H = s.Height;
        double az = r.Range(0, Math.PI * 2);
        var lean = new Vec3(Math.Cos(az), 0, Math.Sin(az)) * (s.Lean * H);
        var sideDir = new Vec3(-Math.Sin(az), 0, Math.Cos(az));
        double bend = s.Style == PalmStyle.Coconut ? 0.08 : 0.02;
        var p1 = new Vec3(0, H * 0.5, 0) + lean * r.Range(0.0, 0.3) + sideDir * (H * bend * s.Irregularity * r.Range(-1, 1));
        var p2 = new Vec3(0, H, 0) + lean;
        double r0 = H * s.TrunkRadiusRatio;
        const int n = 40;
        for (int i = 0; i <= n; i++)
        {
            double t = (double)i / n;
            double u = 1 - t;
            _trunk.Add(Vec3.Zero * (u * u) + p1 * (2 * u * t) + p2 * (t * t));
            double flare = s.Style == PalmStyle.Date ? 0.25 : 0.45;
            double taper = s.Style switch { PalmStyle.Date => 0.08, PalmStyle.Fan => 0.25, _ => 0.18 };
            _trunkR.Add(r0 * (1 + flare * Math.Exp(-t * 14)) * (1 - taper * t) * (1 + 0.03 * Math.Sin(t * 23)));
        }
        var top = _trunk[^1];
        _top = top.Y;
        if (s.Style == PalmStyle.Fan) BuildFans(r, top);
        else BuildFronds(r, top, lean.Length);
    }

    /// <summary>Builds pinnate living and dead fronds with curved rachises and paired leaflets.</summary>
    /// <param name="r">Seeded random stream consumed by frond generation.</param>
    /// <param name="top">Local trunk tip in world units.</param>
    /// <param name="leanLength">Horizontal trunk lean length in world units, used in the footprint estimate.</param>
    /// <remarks>Appends fronds and updates the estimated footprint and top height; call during construction.</remarks>
    private void BuildFronds(Rng r, Vec3 top, double leanLength)
    {
        var s = _spec;
        double golden = Math.PI * (3 - Math.Sqrt(5));
        double baseL = s.Height * s.FrondLength;
        int total = s.Fronds + s.DeadFronds;
        bool date = s.Style == PalmStyle.Date;
        for (int i = 0; i < total; i++)
        {
            WorkCancellation.Check();
            bool dead = i >= s.Fronds;
            double rank = dead ? 1 : (double)i / Math.Max(1, s.Fronds - 1);
            // date palms: a full sphere of stiff fronds, from upright to drooping; coconuts: an arching umbrella
            double e = dead ? r.Range(-1.45, -1.15)
                : date ? Lerp(1.25, -0.75, rank) + r.Range(-0.15, 0.15)
                : Lerp(1.1, -0.35, Math.Pow(rank, 0.85)) + r.Range(-0.12, 0.12);
            double a = i * golden + r.Range(-0.2, 0.2);
            var dirH = new Vec3(Math.Cos(a), 0, Math.Sin(a));
            double irr = s.Irregularity;
            double L = baseL * r.Range(0.85 - 0.25 * irr, 1.1 + 0.1 * irr) * (rank < 0.15 ? 0.75 : 1) * (dead ? 0.55 : 1);
            double g = dead ? 0.05 : s.Gravity * (0.6 + 0.8 * rank) * (1 + irr * r.Range(-0.3, 0.4));
            double breakAt = !dead && r.Chance(0.15 * irr) ? r.Range(0.4, 0.7) : 2;
            var rachis = new List<Vec3>();
            const int seg = 20;
            for (int k = 0; k <= seg; k++)
            {
                double u = (double)k / seg;
                var pt = top + dirH * (L * u * Math.Cos(e)) + new Vec3(0, L * u * Math.Sin(e) - g * L * u * u, 0);
                if (u > breakAt)
                {
                    var hinge = top + dirH * (L * breakAt * Math.Cos(e)) + new Vec3(0, L * breakAt * Math.Sin(e) - g * L * breakAt * breakAt, 0);
                    pt = hinge + (dirH * 0.25 - Vec3.UnitY).Normalized() * ((u - breakAt) * L);
                }
                rachis.Add(pt);
            }
            var leaflets = new List<Leaflet>();
            double lf = L * s.LeafletLength;
            int m = dead ? s.Leaflets / 2 : s.Leaflets;
            for (int k = 0; k < m; k++)
            {
                double u = 0.1 + 0.9 * k / Math.Max(1, m - 1);
                var basePt = Sample(rachis, u);
                var tangent = (Sample(rachis, Math.Min(1, u + 0.02)) - Sample(rachis, Math.Max(0, u - 0.02))).Normalized();
                var lateral = tangent.Cross(Vec3.UnitY).Normalized();
                if (lateral.Length < 0.5) lateral = dirH.Cross(Vec3.UnitY).Normalized();
                // leaflets longest in the middle of the frond; date leaflets stay fairly even
                double profile = date ? 0.55 + 0.45 * Math.Sin(Math.PI * Math.Min(1, u * 1.1)) : Math.Pow(Math.Sin(Math.PI * (u * 0.9 + 0.05)), 0.7);
                double len = lf * profile * r.Range(0.85, 1.1);
                foreach (int side in new[] { -1, 1 })
                {
                    double droop = dead ? 1.35 : s.LeafletDroop * (0.5 + 0.7 * u) + r.Range(-0.12, 0.12);
                    // leaflets point forward along the frond, which gives the sawtooth outline
                    var dir = (lateral * (side * Math.Cos(droop)) - Vec3.UnitY * Math.Sin(droop) + tangent * (date ? 0.75 : 0.55)).Normalized();
                    leaflets.Add(new Leaflet(basePt, basePt + dir * len, side));
                }
            }
            _fronds.Add(new Frond(rachis, leaflets, dead));
            _footprint = Math.Max(_footprint, Math.Abs(L * Math.Cos(e)) + leanLength + lf);
            _top = Math.Max(_top, rachis.Max(p => p.Y) + lf * 0.3);
        }
    }

    /// <summary>Builds palmate fronds with curved petioles and radially split blades.</summary>
    /// <param name="r">Seeded random stream consumed by fan generation.</param>
    /// <param name="top">Local trunk tip in world units.</param>
    /// <remarks>Appends fans and updates footprint and height estimates.</remarks>
    private void BuildFans(Rng r, Vec3 top)
    {
        var s = _spec;
        double golden = Math.PI * (3 - Math.Sqrt(5));
        double petiole = s.Height * s.FrondLength;
        double blade = s.Height * s.FrondLength * s.LeafletLength * 2.6;
        for (int i = 0; i < s.Fronds; i++)
        {
            WorkCancellation.Check();
            double rank = (double)i / Math.Max(1, s.Fronds - 1);
            double e = Lerp(1.3, 0.0, rank) + r.Range(-0.15, 0.15) * (0.5 + s.Irregularity);
            double a = i * golden + r.Range(-0.25, 0.25);
            var dirH = new Vec3(Math.Cos(a), 0, Math.Sin(a));
            var d = (dirH * Math.Cos(e) + Vec3.UnitY * Math.Sin(e)).Normalized();
            var pet = new List<Vec3>();
            for (int k = 0; k <= 6; k++)
            {
                double u = k / 6.0;
                pet.Add(top + d * (petiole * u) - Vec3.UnitY * (s.Gravity * petiole * u * u * 0.5));
            }
            var hub = pet[^1];
            // the blade is roughly perpendicular to the petiole, facing outwards and up
            var lat = d.Cross(Vec3.UnitY);
            lat = lat.Length < 0.2 ? dirH.Cross(Vec3.UnitY).Normalized() : lat.Normalized();
            var spine = (d + Vec3.UnitY * 0.6).Normalized();
            spine = (spine - lat * spine.Dot(lat)).Normalized();
            int segs = Math.Max(8, s.Leaflets / 2);
            double spread = r.Range(1.35, 1.7); // half-angle of the fan
            double size = blade * r.Range(0.85, 1.15);
            var tips = new List<Vec3>();
            var notches = new List<Vec3>();
            for (int k = 0; k <= segs; k++)
            {
                double phi = -spread + 2 * spread * k / segs;
                var ray = (spine * Math.Cos(phi) + lat * Math.Sin(phi)).Normalized();
                double len = size * r.Range(0.9, 1.05) * (0.85 + 0.15 * Math.Cos(phi * 0.7));
                // split segment ends hang down a little
                var tip = hub + ray * len - Vec3.UnitY * (len * s.LeafletDroop * 0.35 * Math.Abs(Math.Sin(phi)));
                tips.Add(tip);
                if (k < segs)
                {
                    double phi2 = phi + spread / segs;
                    var ray2 = (spine * Math.Cos(phi2) + lat * Math.Sin(phi2)).Normalized();
                    notches.Add(hub + ray2 * (len * r.Range(0.72, 0.84)));
                }
            }
            _fans.Add(new Fan(hub, pet, tips, notches));
            _footprint = Math.Max(_footprint, new Vec2(hub.X, hub.Z).Length + size);
            _top = Math.Max(_top, tips.Max(p => p.Y));
        }
    }

    /// <summary>Linearly interpolates or extrapolates scalar values.</summary>
    /// <param name="a">Start value.</param>
    /// <param name="b">End value.</param>
    /// <param name="t">Interpolation factor; not clamped.</param>
    /// <returns>The value a + (b - a) * t.</returns>
    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    /// <summary>Interpolates a sampled three-dimensional curve by normalized vertex index.</summary>
    /// <param name="pts">Ordered samples, requiring at least two points.</param>
    /// <param name="u">Normalized index parameter, clamped to [0,1].</param>
    /// <returns>Interpolated point; not an arc-length parameterization.</returns>
    private static Vec3 Sample(List<Vec3> pts, double u)
    {
        double f = Math.Clamp(u, 0, 1) * (pts.Count - 1);
        int i = Math.Min(pts.Count - 2, (int)f);
        return Vec3.Lerp(pts[i], pts[i + 1], f - i);
    }

    /// <inheritdoc/>
    public override void EmitCasters(ShadowCasters casters, RenderOptions options)
    {
        for (int i = 2; i < _trunk.Count; i += 2)
            casters.AddCapsule(ToWorld(_trunk[i - 2]), ToWorld(_trunk[i]), _trunkR[i - 2], 1, this, -1);
        for (int fi = 0; fi < _fronds.Count; fi++)
        {
            var f = _fronds[fi];
            double lf = f.Leaflets.Count > 0 ? f.Leaflets.Max(l => l.Base.DistanceTo(l.Tip)) : 1;
            for (int i = 2; i < f.Rachis.Count; i += 2)
                casters.AddCapsule(ToWorld(f.Rachis[i - 2]), ToWorld(f.Rachis[i]), lf * 0.6, 0.45, this, fi);
        }
        for (int fi = 0; fi < _fans.Count; fi++)
        {
            var f = _fans[fi];
            var c = f.Tips.Aggregate(Vec3.Zero, (acc, p) => acc + p) / f.Tips.Count;
            casters.AddSphere(ToWorld(Vec3.Lerp(f.Hub, c, 0.5)), f.Hub.DistanceTo(c) * 0.9, 0.55, this, 1000 + fi);
        }
    }

    /// <inheritdoc/>
    public override void Emit(RenderContext ctx, List<DepthItem> items)
    {
        var opt = ctx.Options;
        var s = _spec;
        bool plan = ctx.Camera.Kind == ViewKind.Plan;

        // trunk
        var tp = _trunk.Select(p => ctx.Project(ToWorld(p))).ToList();
        var (tl, tr) = PolyOps.Tube(tp, _trunkR);
        var trunkPoly = Shading.TubePolygon(tl, tr);
        var trunk = new DepthItem(ctx.Depth(ToWorld(_trunk[_trunk.Count / 2])));
        trunk.Occluders.Add(trunkPoly);
        trunk.Add(tl, StrokeKind.Outline);
        trunk.Add(tr, StrokeKind.Outline);
        var rng = _renderRng.Fork("trunk");
        if (!plan)
        {
            if (s.Style == PalmStyle.Date) TrunkLattice(trunk, tp, tl, tr, rng);
            else TrunkRings(trunk, tp, tl, tr, rng);
            var tw = _trunk.Select(ToWorld).ToList();
            var up = tp[^1] - tp[0];
            Shading.Hatch(ctx, trunk, trunkPoly, Shading.Cylinder(ctx, tp, tl, _trunkR, tw, this, -1, 0.55, -0.2), 0.8,
                Math.Atan2(up.Y, up.X), 5, keepAngle: opt.Hatch == HatchStyle.Dashed,
                engravingAngle: up.Length > 1e-8 ? Math.Atan2(up.Y, up.X) : null);
        }
        else
        {
            // plan: the trunk seen from above is a small disc with the centre cross of the STANDARD plates
            var c = ctx.Project(ToWorld(_trunk[^1]));
            double k = Math.Max(0.8, s.Height * 0.012);
            var cross = new DepthItem(ctx.Depth(ToWorld(_trunk[^1])) + s.Height);
            cross.Add([c + new Vec2(-k, 0), c + new Vec2(k, 0)], StrokeKind.Detail);
            cross.Add([c + new Vec2(0, -k), c + new Vec2(0, k)], StrokeKind.Detail);
            items.Add(cross);
        }
        items.Add(trunk);

        if (s.Skirt > 0) EmitSkirt(ctx, items);

        // fruits under the crown
        if (s.Fruits > 0 && !plan)
        {
            var top = ToWorld(_trunk[^1]);
            var fruit = new DepthItem(ctx.Depth(top) + _trunkR[^1] * 1.5);
            var fr = _renderRng.Fork("fruits");
            for (int i = 0; i < s.Fruits; i++)
            {
                var off = new Vec3(fr.Range(-1, 1), -fr.Range(0.6, 2.0), fr.Range(-1, 1)) * (_trunkR[^1] * 1.6);
                var c = ctx.Project(top + off);
                var cp = new Polygon(PolyOps.Circle(c, _trunkR[^1] * fr.Range(0.55, 0.75), 12));
                fruit.OccludeOwn(cp);
                fruit.Occluders.Add(cp);
                fruit.Add(cp.ToClosedPolyline(), StrokeKind.Outline);
                Shading.Hatch(ctx, fruit, cp, p => Math.Clamp(0.5 + 0.9 * ((p - c) / (_trunkR[^1] * 0.7)).Dot(-ctx.TowardLight), 0, 1), 0.7, seed: (uint)i);
            }
            items.Add(fruit);
        }

        for (int fi = 0; fi < _fronds.Count; fi++)
        {
            WorkCancellation.Check();
            EmitFrond(ctx, items, _fronds[fi], fi);
        }
        for (int fi = 0; fi < _fans.Count; fi++)
        {
            WorkCancellation.Check();
            EmitFan(ctx, items, _fans[fi], fi);
        }
    }

    /// <summary>Adds short curved leaf-scar marks along the projected trunk.</summary>
    /// <param name="trunk">Depth item receiving detail strokes.</param>
    /// <param name="tp">Projected trunk centreline samples.</param>
    /// <param name="tl">Projected left boundary, corresponding to centreline samples.</param>
    /// <param name="tr">Projected right boundary, corresponding to centreline samples.</param>
    /// <param name="rng">Random stream for scar variation.</param>
    private void TrunkRings(DepthItem trunk, List<Vec2> tp, List<Vec2> tl, List<Vec2> tr, Rng rng)
    {
        double trunkLen = 0;
        for (int i = 1; i < _trunk.Count; i++) trunkLen += _trunk[i].DistanceTo(_trunk[i - 1]);
        int rings = (int)(trunkLen / _spec.RingSpacing);
        for (int k = 1; k < rings; k++)
        {
            double f = (double)k / rings * (tp.Count - 1);
            int i = Math.Min(tp.Count - 2, (int)f);
            double fr = f - i;
            var l = Vec2.Lerp(tl[i], tl[i + 1], fr);
            var rr = Vec2.Lerp(tr[i], tr[i + 1], fr);
            var c = Vec2.Lerp(tp[i], tp[i + 1], fr);
            var down = (tp[i] - tp[i + 1]).Normalized();
            double sag = _trunkR[i] * rng.Range(0.2, 0.4);
            var arc = PolyOps.Quadratic(l, c + down * (sag * 2), rr, 8);
            // STANDARD trunks: short ring ticks on the shaded side, longer ones now and then
            double keep = rng.Chance(0.2) ? rng.Range(0.5, 0.9) : rng.Range(0.15, 0.35);
            int from = (int)Math.Round((1 - keep) * (arc.Count - 1));
            trunk.Add(arc.Skip(from).ToList(), StrokeKind.Detail);
        }
    }

    /// <summary>Date palm trunk: rows of zig-zags offset by half a tooth, reading as the diamond lattice of leaf bases.</summary>
    private void TrunkLattice(DepthItem trunk, List<Vec2> tp, List<Vec2> tl, List<Vec2> tr, Rng rng)
    {
        double trunkLen = 0;
        for (int i = 1; i < _trunk.Count; i++) trunkLen += _trunk[i].DistanceTo(_trunk[i - 1]);
        double width = _trunkR[_trunkR.Count / 2] * 2;
        int teeth = Math.Clamp((int)Math.Round(width / (_spec.RingSpacing * 0.9)), 3, 6);
        double rowStep = width / teeth * 0.95;
        int rows = (int)(trunkLen * 0.97 / rowStep);
        for (int k = 1; k < rows; k++)
        {
            double f = (double)k / rows * (tp.Count - 1);
            int i = Math.Min(tp.Count - 2, (int)f);
            double fr = f - i;
            var l = Vec2.Lerp(tl[i], tl[i + 1], fr);
            var rr = Vec2.Lerp(tr[i], tr[i + 1], fr);
            var down = (tp[i] - tp[i + 1]).Normalized();
            double h = rowStep * 0.55;
            var zig = new List<Vec2>();
            double shift = k % 2 == 0 ? 0 : 0.5;
            for (int t = 0; t <= teeth * 2; t++)
            {
                double u = Math.Clamp((t * 0.5 + shift * (t > 0 && t < teeth * 2 ? 1 : 0)) / teeth, 0, 1);
                // perspective of the cylinder: teeth narrow towards the silhouettes
                double v = 0.5 - 0.5 * Math.Cos(Math.PI * u);
                var p = Vec2.Lerp(l, rr, v) + down * ((t % 2 == 0 ? 0 : h) + rng.Range(-0.08, 0.08) * h);
                zig.Add(p);
            }
            trunk.Add(zig, StrokeKind.Detail);
        }
    }

    /// <summary>Fan palms keep their dead leaves: a skirt hanging under the crown, drawn as dense vertical strokes.</summary>
    private void EmitSkirt(RenderContext ctx, List<DepthItem> items)
    {
        var rng = _renderRng.Fork("skirt");
        double len = _spec.Height * _spec.Skirt;
        var topW = ToWorld(_trunk[^1]);
        bool plan = ctx.Camera.Kind == ViewKind.Plan;
        double rTop = _trunkR[^1] * 5.5, rBottom = _trunkR[^1] * 3.6;
        var item = new DepthItem(ctx.Depth(topW) + _trunkR[^1]);
        if (plan)
        {
            var c = ctx.Project(topW);
            var ring = PolyOps.Circle(c, rTop, 24);
            item.Occluders.Add(new Polygon(ring));
            item.Add(ring.Append(ring[0]).ToList(), StrokeKind.Outline);
            items.Add(item);
            return;
        }
        var right = ctx.Camera.Right;
        var outline = new List<Vec2>();
        var bottom = new List<Vec2>();
        int n = 26;
        for (int i = 0; i <= n; i++)
        {
            double u = -1 + 2.0 * i / n;
            double drop = len * rng.Range(0.8, 1.05) * (1 - 0.12 * u * u);
            bottom.Add(ctx.Project(topW + right * (u * rBottom) - Vec3.UnitY * drop));
        }
        var tl = ctx.Project(topW - right * rTop + Vec3.UnitY * (len * 0.04));
        var trp = ctx.Project(topW + right * rTop + Vec3.UnitY * (len * 0.04));
        outline.Add(tl);
        outline.AddRange(bottom);
        outline.Add(trp);
        var poly = new Polygon(outline);
        item.Occluders.Add(poly);
        item.Add([tl, bottom[0]], StrokeKind.Outline);
        item.Add([trp, bottom[^1]], StrokeKind.Outline);
        // hanging dead leaves: many vertical strokes, longer and denser on the shaded side
        int strokes = (int)(rTop * 2 / Math.Max(0.12, ctx.Options.HatchSpacing * 0.28));
        for (int i = 0; i <= strokes; i++)
        {
            double u = (double)i / strokes;
            var a = Vec2.Lerp(tl, trp, u) + new Vec2(rng.Range(-0.2, 0.2), rng.Range(0, len * 0.08));
            var b = bottom[(int)Math.Round(u * n)] + new Vec2(rng.Range(-0.4, 0.4), -rng.Range(0, len * 0.15));
            double shade = Math.Clamp((u - 0.25) / 0.75, 0, 1);
            if (!rng.Chance(0.55 + 0.45 * shade)) continue;
            var line = new List<Vec2> { a, Vec2.Lerp(a, b, 0.5) + new Vec2(rng.Range(-0.3, 0.3), 0), b };
            item.Add(line, StrokeKind.Hatch);
        }
        foreach (var bp in bottom.Where((_, i) => i % 2 == 0))
            item.Add([bp, bp + new Vec2(rng.Range(-0.3, 0.3), len * rng.Range(0.02, 0.07))], StrokeKind.Detail);
        if (ctx.Options.ShadowFills && ctx.Options.Shading)
            item.Fills.Add(new Polygon([Vec2.Lerp(tl, trp, 0.62), trp, bottom[^1], bottom[(int)(n * 0.66)]]));
        items.Add(item);
    }

    /// <summary>Projects a pinnate frond and emits its rachis, blade occluders, leaflet strokes and optional shading.</summary>
    /// <param name="ctx">Camera and rendering context.</param>
    /// <param name="items">Destination depth items.</param>
    /// <param name="f">Local-space frond geometry.</param>
    /// <param name="fi">Frond index used for self-shadow exclusion and hatch seed.</param>
    /// <remarks>Strongly foreshortened blades use outline-only detail instead of dense leaflet strokes.</remarks>
    private void EmitFrond(RenderContext ctx, List<DepthItem> items, Frond f, int fi)
    {
        var rachis = f.Rachis.Select(p => ctx.Project(ToWorld(p))).ToList();
        var item = new DepthItem(f.Rachis.Average(p => ctx.Depth(ToWorld(p))) + (f.Dead ? -2 : 0));
        item.Add(rachis, StrokeKind.Outline);
        double length3 = 0, length2 = 0;
        for (int i = 1; i < f.Rachis.Count; i++)
        {
            length3 += f.Rachis[i].DistanceTo(f.Rachis[i - 1]);
            length2 += rachis[i].DistanceTo(rachis[i - 1]);
        }
        bool foreshortened = length2 < 0.55 * length3;
        foreach (int side in new[] { -1, 1 })
        {
            var lf = f.Leaflets.Where(l => l.Side == side).ToList();
            if (lf.Count < 2) continue;
            var bases = lf.Select(l => ctx.Project(ToWorld(l.Base))).ToList();
            var tips = lf.Select(l => ctx.Project(ToWorld(l.Tip))).ToList();
            var blade = new List<Vec2>(bases);
            for (int i = tips.Count - 1; i >= 0; i--) blade.Add(tips[i]);
            var bladePoly = new Polygon(blade);
            item.Occluders.Add(bladePoly);
            // fronds seen end-on (the young upright ones in plan) would only make a black knot: blade outline only
            if (foreshortened)
            {
                item.Add(bladePoly.ToClosedPolyline(), StrokeKind.Detail);
                continue;
            }
            // the STANDARD frond: a sawtooth running base -> tip -> next base, i.e. every leaflet is a tooth
            var saw = new List<Vec2>(bases.Count * 2);
            for (int i = 0; i < bases.Count; i++)
            {
                saw.Add(Vec2.Lerp(bases[i], tips[i], 0.08));
                saw.Add(tips[i]);
            }
            item.Add(saw, f.Dead ? StrokeKind.Hatch : StrokeKind.Detail);
            // a sparse inner line along the leaflets gives the herringbone of the drawings
            for (int i = 1; i < bases.Count; i += 2)
                item.Add([Vec2.Lerp(bases[i], tips[i], 0.08), Vec2.Lerp(bases[i], tips[i], 0.5)], StrokeKind.Hatch);
            // the STANDARD palms are pure line work seen from above; in elevation only the darkest blades are hatched
            if (ctx.Options.Shading && !f.Dead && ctx.Camera.Kind != ViewKind.Plan)
            {
                // the underside of the blade turned to the viewer reads darker
                var mid = f.Rachis[f.Rachis.Count / 2];
                var tipMid = lf[lf.Count / 2].Tip;
                var normal = (tipMid - lf[lf.Count / 2].Base).Cross(f.Rachis[^1] - f.Rachis[0]).Normalized();
                double facing = Math.Abs(normal.Dot(ctx.Camera.Toward));
                double lit = Math.Abs(normal.Dot(ctx.ToLight));
                double shadow = ctx.ShadowAt(ToWorld(mid), this, fi);
                double tone = Math.Clamp(0.5 * (1 - lit) + 0.5 * shadow + 0.15 * (1 - facing) - 0.25, 0, 1) * (ctx.Camera.Kind == ViewKind.Plan ? 0.6 : 1);
                if (tone > 0.42) Shading.Hatch(ctx, item, bladePoly, _ => tone, 1.1, seed: (uint)(fi * 2 + side + 2));
            }
        }
        items.Add(item);
    }

    /// <summary>Projects a palmate frond, including its split outline, petiole, alternating ribs and optional hatching.</summary>
    /// <param name="ctx">Camera and rendering context.</param>
    /// <param name="items">Destination depth items.</param>
    /// <param name="f">Local-space fan geometry.</param>
    /// <param name="fi">Fan index used for shadow ownership and hatch seed.</param>
    private void EmitFan(RenderContext ctx, List<DepthItem> items, Fan f, int fi)
    {
        var hub = ctx.Project(ToWorld(f.Hub));
        var pet = f.Petiole.Select(p => ctx.Project(ToWorld(p))).ToList();
        var tips = f.Tips.Select(p => ctx.Project(ToWorld(p))).ToList();
        var notches = f.Notches.Select(p => ctx.Project(ToWorld(p))).ToList();
        var item = new DepthItem(ctx.Depth(ToWorld(f.Hub)) + 0.5);
        var outline = new List<Vec2> { hub };
        for (int k = 0; k < tips.Count; k++)
        {
            WorkCancellation.Check();
            outline.Add(tips[k]);
            if (k < notches.Count) outline.Add(notches[k]);
        }
        var poly = new Polygon(outline);
        item.Occluders.Add(poly);
        var closed = new List<Vec2>(outline) { outline[0] };
        item.Add(closed, StrokeKind.Detail);
        item.Add(pet, StrokeKind.Outline);
        // ribs: every other segment drawn from the hub to its tip
        for (int k = 0; k < tips.Count; k += 2) item.Add([hub, Vec2.Lerp(hub, tips[k], 0.92)], StrokeKind.Hatch);
        if (ctx.Options.Shading && ctx.Camera.Kind != ViewKind.Plan)
        {
            var c = f.Tips.Aggregate(Vec3.Zero, (acc, p) => acc + p) / f.Tips.Count;
            double shadow = ctx.ShadowAt(ToWorld(Vec3.Lerp(f.Hub, c, 0.5)), this, 1000 + fi);
            var nrm = (f.Tips[0] - f.Hub).Cross(f.Tips[^1] - f.Hub).Normalized();
            double lit = Math.Abs(nrm.Dot(ctx.ToLight));
            double tone = Math.Clamp(0.6 * (1 - lit) + 0.45 * shadow - 0.15, 0, 1) * (ctx.Camera.Kind == ViewKind.Plan ? 0.6 : 0.8);
            if (tone > 0.35) Shading.Hatch(ctx, item, poly, _ => tone, 1.1, seed: (uint)(fi + 50));
        }
        items.Add(item);
    }

    /// <inheritdoc/>
    public override void EmitShadows(Vec3 light, List<Polygon> ground)
    {
        for (int i = 1; i < _trunk.Count; i++)
        {
            var q = SegmentShadow(ToWorld(_trunk[i - 1]), ToWorld(_trunk[i]), _trunkR[i - 1], _trunkR[i], light);
            if (q is not null) ground.Add(q);
        }
        foreach (var f in _fronds)
        {
            foreach (int side in new[] { -1, 1 })
            {
                var lf = f.Leaflets.Where(l => l.Side == side).ToList();
                if (lf.Count < 2) continue;
                // sawtooth shadow, like the frond itself
                var pts = new List<Vec2>();
                foreach (var l in lf) { pts.Add(ToGround(ToWorld(l.Base), light)); }
                for (int i = lf.Count - 1; i >= 0; i--)
                {
                    pts.Add(ToGround(ToWorld(lf[i].Tip), light));
                    if (i > 0) pts.Add(ToGround(ToWorld(Vec3.Lerp(lf[i].Tip, lf[i - 1].Base, 0.6)), light));
                }
                ground.Add(new Polygon(pts));
            }
        }
        foreach (var f in _fans)
        {
            var pts = new List<Vec2> { ToGround(ToWorld(f.Hub), light) };
            for (int k = 0; k < f.Tips.Count; k++)
            {
                pts.Add(ToGround(ToWorld(f.Tips[k]), light));
                if (k < f.Notches.Count) pts.Add(ToGround(ToWorld(f.Notches[k]), light));
            }
            ground.Add(new Polygon(pts));
        }
        if (_spec.Skirt > 0)
            ground.Add(SphereShadow(ToWorld(_trunk[^1] - Vec3.UnitY * (_spec.Height * _spec.Skirt * 0.5)), _trunkR[^1] * 3, light));
    }
}
