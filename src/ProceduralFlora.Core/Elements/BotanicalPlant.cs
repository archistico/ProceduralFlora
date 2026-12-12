using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Elements;

/// <summary>Seeded herbaceous and succulent specimens built from individual three-dimensional organs.
/// Leaves and petals are thin planar blades; cactus bodies are sampled rounded volumes.
/// </summary>
/// <remarks>Orthographic visibility is approximate (one depth per organ), as for other generators.
/// The organs retain closed visible outlines in every outline mode; seasons do not change these
/// stylized specimens. R31 optionally staggers blade emergence in ferns and agaves, and uses spiral
/// leaf placement and disk detail in flowering herbs. Other growth remains uniform.</remarks>
public sealed class BotanicalPlant : SceneElement
{
    /// <summary>Local planar organ boundary and its interior vein polylines.</summary>
    private sealed record Blade(Vec3[] Ring, Vec3[][] Details, double Birth);
    /// <summary>Local stalk segment and nominal shadow radius.</summary>
    private sealed record Stalk(Vec3 A, Vec3 B, double Radius);
    /// <summary>Local oriented rounded body, dimensions and surface detail policy.</summary>
    private sealed record Body(Vec3 Center, Vec3 Axis, Vec3 Across, Vec3 Side,
        double HalfLength, double Width, double Thickness, int Ribs, bool Spines, bool PhyllotacticDisk);
    private readonly List<Blade> _blades = [];
    private readonly List<Stalk> _stalks = [];
    private readonly List<Body> _bodies = [];
    private readonly string _category;
    private readonly bool _organExperiment, _development, _groundRosette;
    private double _height;
    private double _radius;

    /// <summary>Builds a fern, flowering herb, agave or cactus using independent seeded organ geometry.</summary>
    /// <param name="type">One of the four R10 botanical families.</param>
    /// <param name="settings">Generation controls; height, width, density, leaf size and irregularity influence the organs.</param>
    /// <param name="rng">Deterministic random source; child streams isolate organ generation.</param>
    /// <exception cref="ArgumentOutOfRangeException">The family is not one of the four supported botanical types.</exception>
    public BotanicalPlant(ElementType type, GenerationSettings settings, Rng rng)
    {
        if (type is not (ElementType.Fern or ElementType.FloweringHerb or ElementType.Agave or ElementType.Cactus))
            throw new ArgumentOutOfRangeException(nameof(type));
        _category = FloraFactory.Describe(type);
        _organExperiment = settings.DevelopingOrgans && type != ElementType.Cactus;
        _development = _organExperiment && (type is ElementType.Fern or ElementType.Agave);
        _groundRosette = type == ElementType.Agave;
        var r = rng.Fork("organs");
        var choices = FloraFactory.VariantsOf(type);
        Variant form = settings.Variant == Variant.Auto || !choices.Contains(settings.Variant)
            ? r.Pick(choices.Skip(1).ToArray()) : settings.Variant;
        switch (type)
        {
            case ElementType.Fern: BuildFern(settings, r, form); break;
            case ElementType.FloweringHerb: BuildFlowers(settings, r, form); break;
            case ElementType.Agave: BuildAgave(settings, r, form); break;
            case ElementType.Cactus: BuildCactus(settings, r, form); break;
            default: throw new ArgumentOutOfRangeException(nameof(type));
        }
        foreach (var b in _blades) Measure(b.Ring);
        foreach (var stem in _stalks) Measure([stem.A, stem.B]);
        foreach (var b in _bodies) Measure(Samples(b));
    }

    /// <inheritdoc/>
    public override string Category => _category;
    /// <inheritdoc/>
    public override double Height => _height;
    /// <inheritdoc/>
    public override double FootprintRadius => _radius;

    /// <inheritdoc/>
    public override bool SupportsGrowth => _development;

    /// <summary>Returns the effective local age of a blade, preserving mature and legacy geometry.</summary>
    /// <param name="blade">Adult blade and emergence time.</param>
    /// <param name="growth">Normalized global growth.</param>
    /// <returns>Local maturity from zero to one.</returns>
    private double BladeMaturity(Blade blade, double growth) => !_development || growth >= .999
        ? 1 : OrganDevelopment.Maturity(Math.Clamp(growth, .02, 1), blade.Birth);

    /// <summary>Transforms adult blade coordinates into the same staged geometry for drawing and ground shadows.</summary>
    /// <param name="blade">Adult blade containing the attachment and tip.</param>
    /// <param name="p">Adult local vertex or vein point.</param>
    /// <param name="growth">Normalized global growth.</param>
    /// <param name="maturity">Local blade maturity.</param>
    /// <returns>World point with the original element transform applied.</returns>
    private Vec3 BladeWorld(Blade blade, Vec3 p, double growth, double maturity)
    {
        if (!_development || growth >= .999) return ToWorld(p);
        var q = OrganDevelopment.BladePoint(p, blade.Ring[0], blade.Ring[blade.Ring.Length / 2], growth, maturity);
        if (_groundRosette && q.Y < 0) q = new Vec3(q.X, 0, q.Z);
        return ToWorld(q);
    }

    /// <summary>Scales a supporting stalk point only when the local development model owns growth.</summary>
    /// <param name="p">Adult local stalk point.</param>
    /// <param name="growth">Normalized global growth.</param>
    /// <returns>World point at the requested growth stage.</returns>
    private Vec3 StalkWorld(Vec3 p, double growth) => ToWorld(_development ? OrganDevelopment.ScalePlant(p, growth) : p);

    /// <summary>Accumulates local geometry bounds, excluding decorative spines.</summary>
    /// <param name="points">Local organ vertices, in world units.</param>
    private void Measure(IEnumerable<Vec3> points)
    {
        foreach (var p in points)
        {
            _height = Math.Max(_height, p.Y);
            _radius = Math.Max(_radius, Math.Sqrt(p.X * p.X + p.Z * p.Z));
        }
    }

    /// <summary>Returns a horizontal unit vector for an azimuth in radians.</summary>
    /// <param name="angle">Angle in radians around the plant base.</param>
    /// <returns>Direction in the X/Z ground plane.</returns>
    private static Vec3 Radial(double angle) => new(Math.Cos(angle), 0, Math.Sin(angle));

    /// <summary>Creates a tapered planar organ with optional curved midrib and interior veins.</summary>
    /// <param name="start">Local base point.</param>
    /// <param name="end">Local tip.</param>
    /// <param name="across">Approximate transverse direction, orthogonalized against the organ axis.</param>
    /// <param name="width">Maximum half-width in world units.</param>
    /// <param name="bend">Signed lateral midrib offset in world units.</param>
    /// <param name="power">Width-envelope exponent; larger values narrow the ends.</param>
    /// <param name="veins">Number of paired interior vein marks; zero keeps only the midrib.</param>
    /// <param name="grounded">Clamp sampled vertices and veins to the local ground plane for basal rosette leaves.</param>
    /// <param name="birth">Normalized blade emergence time for the optional development model.</param>
    private void AddBlade(Vec3 start, Vec3 end, Vec3 across, double width, double bend, double power, int veins, bool grounded = false, double birth = 0)
    {
        var axis = (end - start).Normalized();
        if (axis.Length < 1e-8 || width <= 0) return;
        var side = (across - axis * across.Dot(axis)).Normalized();
        if (side.Length < 1e-8)
            side = axis.Cross(Math.Abs(axis.Y) < .9 ? Vec3.UnitY : new Vec3(1, 0, 0)).Normalized();
        Vec3 Center(double t) => Vec3.Lerp(start, end, t) + side * (bend * Math.Sin(Math.PI * t));
        double Half(double t) => width * Math.Pow(Math.Max(0, Math.Sin(Math.PI * t)), power) * (1.1 - .35 * t);
        const int steps = 14;
        var ring = new List<Vec3> { start };
        for (int i = 1; i < steps; i++) { double t = (double)i / steps; ring.Add(Center(t) + side * Half(t)); }
        ring.Add(end);
        for (int i = steps - 1; i > 0; i--) { double t = (double)i / steps; ring.Add(Center(t) - side * Half(t)); }
        var details = new List<Vec3[]>();
        if (veins >= 0)
        {
            details.Add(Enumerable.Range(1, steps - 1).Select(i => Center((double)i / steps)).ToArray());
            for (int i = 0; i < veins; i++)
            {
                double t = .16 + .58 * (i + 1) / (veins + 1), u = t + .12;
                details.Add([Center(u) + side * Half(u) * .78, Center(t), Center(u) - side * Half(u) * .78]);
            }
        }
        if (grounded)
        {
            static Vec3 AboveGround(Vec3 p) => p.Y < 0 ? new Vec3(p.X, 0, p.Z) : p;
            _blades.Add(new Blade(ring.Select(AboveGround).ToArray(), details.Select(line => line.Select(AboveGround).ToArray()).ToArray(), birth));
        }
        else _blades.Add(new Blade(ring.ToArray(), details.ToArray(), birth));
    }

    /// <summary>Registers a slender stalk centreline with a radius for its ground shadow.</summary>
    /// <param name="a">Local segment start.</param>
    /// <param name="b">Local segment end.</param>
    /// <param name="radius">Stem shadow radius in world units; the visible stem is a vector centreline.</param>
    private void AddStalk(Vec3 a, Vec3 b, double radius)
    {
        if (a.DistanceTo(b) > 1e-8 && radius > 0) _stalks.Add(new Stalk(a, b, radius));
    }

    /// <summary>Builds a curved rachis with independently tapered pinnules on either side.</summary>
    /// <param name="s">Generation controls.</param>
    /// <param name="r">Dedicated seed stream.</param>
    /// <param name="form">Arching or upright fronds.</param>
    private void BuildFern(GenerationSettings s, Rng r, Variant form)
    {
        int count = Math.Clamp((int)Math.Round(r.Range(7, 11) * s.BranchK), 4, 17);
        double size = r.Range(7, 12) * s.HeightScale, phase = r.Range(0, Math.Tau);
        for (int i = 0; i < count; i++)
        {
            WorkCancellation.Check();
            var f = r.Fork(i);
            double a = phase + (_organExperiment ? i * OrganDevelopment.GoldenAngle : Math.Tau * i / count) + f.Range(-.3, .3) * s.Irregularity;
            var d = Radial(a); var side = Radial(a + Math.PI / 2);
            double length = size * f.Range(.65, 1.15), reach = length * s.WidthK * (form == Variant.Upright ? .48 : .95);
            double rise = length * (form == Variant.Upright ? .94 : .8);
            Vec3 P(double t) => d * (reach * t * t) + Vec3.UnitY * (rise * (form == Variant.Upright ? t : Math.Sin(t * 2.08)));
            const int segments = 12;
            // In the experimental model attach to the actual sampled rachis, not the ideal curve between samples.
            Vec3 Attachment(double t)
            {
                if (!_organExperiment) return P(t);
                double position = Math.Clamp(t, 0, 1) * segments;
                int k = Math.Min(segments - 1, (int)position);
                return Vec3.Lerp(P(k / (double)segments), P((k + 1d) / segments), position - k);
            }
            for (int k = 1; k <= segments; k++)
                AddStalk(P((k - 1d) / segments), P((double)k / segments), length * .009);
            int pairs = Math.Clamp((int)Math.Round(f.Range(9, 14) * s.FoliageK), 5, 20);
            for (int k = 0; k < pairs; k++)
            {
                double t = .16 + .77 * k / pairs;
                double span = length * .19 * Math.Pow(Math.Sin(Math.PI * t), .8) * (1 - .45 * t) * s.LeafSizeScale;
                var tangent = (P(Math.Min(1, t + .02)) - P(t)).Normalized();
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var basePt = Attachment(t + (sign > 0 ? .012 : 0));
                    var tip = basePt + side * (span * sign * f.Range(.88, 1.12)) + tangent * (span * .52);
                    AddBlade(basePt, tip, tangent + Vec3.UnitY * f.Range(-.4, .4), span * .17, span * .09 * sign, .9, 1, birth: .04 + .54 * t + .13 * i / count);
                }
            }
            AddBlade(Attachment(.92), P(1), side, length * .025, 0, .8, 0, birth: .65 + .13 * i / count);
        }
    }

    /// <summary>Creates branched flowering stems, alternate leaves and radial individual petals.</summary>
    /// <param name="s">Generation controls.</param>
    /// <param name="r">Dedicated seed stream.</param>
    /// <param name="form">Large daisylike flowers or clustered small blooms.</param>
    private void BuildFlowers(GenerationSettings s, Rng r, Variant form)
    {
        double size = r.Range(5, 9) * s.HeightScale, phase = r.Range(0, Math.Tau);
        int stems = Math.Clamp((int)Math.Round((form == Variant.Clustered ? 7 : 4) * s.BranchK), 2, 12);
        for (int i = 0; i < stems; i++)
        {
            WorkCancellation.Check();
            var f = r.Fork(i); double a = phase + i * Math.Tau / stems + f.Range(-.4, .4) * s.Irregularity;
            var d = Radial(a); var side = Radial(a + Math.PI / 2);
            double h = size * f.Range(.65, 1.15), reach = h * f.Range(.18, .42) * s.WidthK;
            Vec3 P(double t) => d * (reach * t * t) + Vec3.UnitY * (h * t);
            for (int k = 1; k <= 8; k++)
                AddStalk(P((k - 1d) / 8), P(k / 8d), h * .012);
            int leaves = Math.Clamp((int)Math.Round(4 * s.FoliageK), 2, 6);
            for (int k = 0; k < leaves; k++)
            {
                double t = .17 + .53 * k / leaves;
                var leafDir = _organExperiment
                    ? (Radial(a + k * OrganDevelopment.GoldenAngle) + Vec3.UnitY * .48).Normalized()
                    : (d * .55 + side * (k % 2 == 0 ? 1 : -1) + Vec3.UnitY * .48).Normalized();
                double len = h * .23 * s.LeafSizeScale * (1 - .5 * t);
                AddBlade(P(t), P(t) + leafDir * len, (_organExperiment ? Vec3.UnitY.Cross(leafDir) + Vec3.UnitY * .25 : Vec3.UnitY + d), len * .24, len * .09, .85, 3);
            }
            var center = P(1);
            var normal = (Vec3.UnitY + d * f.Range(.45, 1.05)).Normalized();
            if (form == Variant.Clustered)
            {
                for (int j = 0; j < 3; j++)
                {
                    var q = center + Radial(a + j * Math.Tau / 3) * (h * .105) + Vec3.UnitY * (j * h * .025);
                    AddStalk(center, q, h * .007);
                    AddBloom(q, normal, h * .115 * s.LeafSizeScale, f.Fork(j), 5);
                }
            }
            else AddBloom(center, normal, h * .23 * s.LeafSizeScale, f.Fork("bloom"), f.Int(8, 13));
        }
    }

    /// <summary>Arranges petal blades around an oriented central disk.</summary>
    /// <param name="center">Local flower receptacle.</param>
    /// <param name="normal">Unit flower-facing direction.</param>
    /// <param name="radius">Nominal flower radius in world units.</param>
    /// <param name="r">Seed stream for petal variation.</param>
    /// <param name="count">Number of petals.</param>
    private void AddBloom(Vec3 center, Vec3 normal, double radius, Rng r, int count)
    {
        var u = normal.Cross(new Vec3(1, 0, 0)).Normalized();
        var v = normal.Cross(u).Normalized();
        double phase = r.Range(0, Math.Tau);
        for (int i = 0; i < count; i++)
        {
            double a = phase + i * Math.Tau / count;
            var d = u * Math.Cos(a) + v * Math.Sin(a);
            var tangent = normal.Cross(d);
            AddBlade(center + d * radius * .10, center + d * radius * r.Range(.86, 1.1) + normal * radius * r.Range(.07, .25),
                tangent, radius * (count <= 5 ? .32 : .19), radius * r.Range(-.05, .05), .48, 0);
        }
        AddBody(center - normal * radius * .065, center + normal * radius * .19, u, radius * .24, radius * .24, 0, false, phyllotacticDisk: _organExperiment);
    }

    /// <summary>Builds two whorls of tapered succulent leaves around a common ground rosette.</summary>
    /// <param name="s">Generation controls.</param>
    /// <param name="r">Dedicated seed stream.</param>
    /// <param name="form">Open or compact rosette.</param>
    private void BuildAgave(GenerationSettings s, Rng r, Variant form)
    {
        double size = r.Range(7, 12) * s.HeightScale, phase = r.Range(0, Math.Tau);
        int count = Math.Clamp((int)Math.Round(r.Range(15, 23) * s.FoliageK), 9, 34);
        for (int i = 0; i < count; i++)
        {
            WorkCancellation.Check();
            var f = r.Fork(i); double t = (i + .5) / count;
            var d = Radial(phase + i * 2.399963229728653 + f.Range(-.15, .15) * s.Irregularity);
            var side = Vec3.UnitY.Cross(d);
            double lift = (form == Variant.CompactRosette ? .52 : .24) + .95 * t;
            double length = size * (1 - .38 * t) * f.Range(.86, 1.12);
            // The previous raised start made the whole rosette float. Preserve the seeded tip,
            // but anchor each leaf at the same basal ground point, in all views and growth stages.
            var oldBase = d * (size * .045) + Vec3.UnitY * (size * .045);
            var tip = oldBase + d * (length * Math.Cos(lift) * s.WidthK) + Vec3.UnitY * (length * Math.Sin(lift));
            // A tilted blade plane makes both the rosette and its individual leaves readable from above.
            AddBlade(Vec3.Zero, tip, side + Vec3.UnitY * f.Range(-.25, .25),
                length * .12 * s.LeafSizeScale, length * f.Range(-.09, .09) * s.Irregularity, .8, 0, grounded: true, birth: .65 * i / Math.Max(1, count - 1));
        }
    }

    /// <summary>Creates a main cactus body with upright rib-marked arms or branching flattened pads.</summary>
    /// <param name="s">Generation controls.</param>
    /// <param name="r">Dedicated seed stream.</param>
    /// <param name="form">Columnar or paddle-shaped cactus.</param>
    private void BuildCactus(GenerationSettings s, Rng r, Variant form)
    {
        double h = r.Range(12, 23) * s.HeightScale, az = r.Range(0, Math.Tau);
        var d = Radial(az); var side = Radial(az + Math.PI / 2);
        if (form == Variant.Paddle)
        {
            double length = h * .43, width = length * .32 * s.WidthK;
            AddBody(Vec3.Zero, Vec3.UnitY * length, d, width, width * .27, 0, true);
            int arms = Math.Clamp((int)Math.Round(4 * s.BranchK), 2, 6);
            for (int i = 0; i < arms; i++)
            {
                WorkCancellation.Check();
                var f = r.Fork(i); var dir = Radial(az + i * 2.399963229728653);
                var basePt = Vec3.UnitY * length * f.Range(.55, .91) + dir * width * .40;
                var tip = basePt + (dir * .75 + Vec3.UnitY).Normalized() * length * f.Range(.72, 1.02);
                AddBody(basePt, tip, dir, width * .79, width * .23, 0, true);
                if (i % 2 == 0)
                    AddBody(Vec3.Lerp(basePt, tip, .76), tip + (Vec3.UnitY + dir * .28) * length * .62,
                        dir, width * .61, width * .17, 0, true);
            }
        }
        else
        {
            double w = h * .105 * s.WidthK;
            AddBody(Vec3.Zero, Vec3.UnitY * h, d, w, w, 10, true);
            int arms = Math.Clamp((int)Math.Round(3 * s.BranchK), 1, 5);
            for (int i = 0; i < arms; i++)
            {
                WorkCancellation.Check();
                var f = r.Fork(i); var dir = Radial(az + i * 2.399963229728653);
                var start = Vec3.UnitY * h * f.Range(.26, .53);
                var joint = start + dir * w * f.Range(1.7, 2.5) + Vec3.UnitY * w * .6;
                AddBody(start, joint + dir * w * .2, side, w * .66, w * .66, 0, true);
                AddBody(joint - Vec3.UnitY * w * .32, joint + Vec3.UnitY * h * f.Range(.25, .44), dir, w * .67, w * .67, 8, true);
            }
        }
    }

    /// <summary>Registers a sampled rounded organ along a local segment.</summary>
    /// <param name="a">Lower pole.</param>
    /// <param name="b">Upper pole.</param>
    /// <param name="across">Approximate first transverse axis.</param>
    /// <param name="width">First transverse semi-axis in world units.</param>
    /// <param name="thickness">Second transverse semi-axis in world units.</param>
    /// <param name="ribs">Number of meridian rib marks; zero for smooth pads or disks.</param>
    /// <param name="spines">Whether to draw visible areoles and spines.</param>
    /// <param name="phyllotacticDisk">Use the optional Vogel arrangement for visible flower disk detail.</param>
    private void AddBody(Vec3 a, Vec3 b, Vec3 across, double width, double thickness, int ribs, bool spines, bool phyllotacticDisk = false)
    {
        var axis = (b - a).Normalized();
        var u = (across - axis * across.Dot(axis)).Normalized();
        if (u.Length < 1e-8) u = axis.Cross(Math.Abs(axis.Y) < .9 ? Vec3.UnitY : new Vec3(1, 0, 0)).Normalized();
        _bodies.Add(new Body((a + b) * .5, axis, u, axis.Cross(u).Normalized(), (b - a).Length * .5,
            width, thickness, ribs, spines, phyllotacticDisk));
    }

    /// <summary>Evaluates a body surface and outward normal from spherical parameters.</summary>
    /// <param name="b">Body to sample.</param>
    /// <param name="latitude">Angle from the lower to upper pole, in radians.</param>
    /// <param name="azimuth">Angle around the body axis, in radians.</param>
    /// <returns>Local point and normalized outward direction.</returns>
    private static (Vec3 Point, Vec3 Normal) Surface(Body b, double latitude, double azimuth)
    {
        double y = Math.Sin(latitude);
        // Columns with rib markings keep a fuller middle than ellipsoidal pads and disks.
        double exponent = b.Ribs > 0 ? .38 : 1;
        double radial = Math.Pow(Math.Max(0, Math.Cos(latitude)), exponent);
        double x = radial * Math.Cos(azimuth), z = radial * Math.Sin(azimuth);
        double verticalNormal = exponent * y * Math.Pow(Math.Max(1e-8, Math.Cos(latitude)), 2 * exponent - 2);
        return (b.Center + b.Across * (x * b.Width) + b.Axis * (y * b.HalfLength) + b.Side * (z * b.Thickness),
            (b.Across * (x / b.Width) + b.Axis * (verticalNormal / b.HalfLength) + b.Side * (z / b.Thickness)).Normalized());
    }

    /// <summary>Samples the poles and intermediate surface rings for view-independent geometry.</summary>
    /// <param name="b">Body to sample.</param>
    /// <returns>Local surface positions.</returns>
    private static IEnumerable<Vec3> Samples(Body b)
    {
        yield return b.Center - b.Axis * b.HalfLength;
        for (int k = 1; k < 16; k++)
            for (int j = 0; j < 32; j++)
                yield return Surface(b, -Math.PI / 2 + Math.PI * k / 16, Math.Tau * j / 32).Point;
        yield return b.Center + b.Axis * b.HalfLength;
    }

    /// <inheritdoc/>
    public override void Emit(RenderContext ctx, List<DepthItem> items)
    {
        foreach (var stem in _stalks)
        {
            WorkCancellation.Check();
            var a = StalkWorld(stem.A, ctx.Options.Growth); var b = StalkWorld(stem.B, ctx.Options.Growth);
            var p = ctx.Project(a); var q = ctx.Project(b);
            var dir = (q - p).Normalized();
            if (dir.Length < 1e-8) continue;
            var item = new DepthItem(ctx.Depth((a + b) * .5));
            // Single centre line keeps the thin rachis continuous through every joint.
            item.Strokes.Add(new Stroke([p, q], StrokeKind.Outline, BoundaryRole.Silhouette));
            // Stalks are deliberately not occluders: their tiny screen-space width would
            // otherwise erase adjoining stem segments and leaf bases at depth ties.
            items.Add(item);
        }
        foreach (var b in _blades)
        {
            WorkCancellation.Check();
            double maturity = BladeMaturity(b, ctx.Options.Growth);
            if (maturity <= 0) continue;
            var world = b.Ring.Select(p => BladeWorld(b, p, ctx.Options.Growth, maturity)).ToArray();
            var ring = world.Select(ctx.Project).ToList();
            var item = new DepthItem(world.Average(ctx.Depth));
            var polygon = new Polygon(ring);
            if (Math.Abs(polygon.SignedArea()) > 1e-8)
            {
                item.Occluders.Add(polygon);
                item.Strokes.Add(new Stroke(polygon.ToClosedPolyline(), StrokeKind.Outline, BoundaryRole.Silhouette));
                if (ctx.Options.Shading && Math.Abs(polygon.SignedArea()) > ctx.Options.HatchSpacing * ctx.Options.HatchSpacing * 4)
                {
                    var normal = (world[1] - world[0]).Cross(world[world.Length / 2] - world[0]).Normalized();
                    if (normal.Dot(ctx.Camera.Toward) < 0) normal = -normal;
                    double darkness = Math.Clamp(.67 * (1 - Math.Max(0, normal.Dot(ctx.ToLight))), 0, 1);
                    Shading.Hatch(ctx, item, polygon, _ => darkness, spacingFactor: 1.65);
                }
                if (ctx.Options.TextureDensity > 0)
                    foreach (var line in b.Details)
                        item.AddRange(Clip.Inside(line.Select(p => ctx.Project(BladeWorld(b, p, ctx.Options.Growth, maturity))).ToList(), polygon), StrokeKind.Detail);
            }
            else
            {
                // Edge-on blade: retain its visible length without an invalid occluder.
                var a = ring[0]; var tip = ring[ring.Count / 2];
                // A foreshortened blade can still span a visible lateral interval.
                var box = polygon.Bounds;
                if (a.DistanceTo(tip) < Math.Max(box.Width, box.Height) * .5)
                {
                    var first = box.Width >= box.Height ? ring.MinBy(p => p.X) : ring.MinBy(p => p.Y);
                    var last = box.Width >= box.Height ? ring.MaxBy(p => p.X) : ring.MaxBy(p => p.Y);
                    a = first; tip = last;
                }
                if (a.DistanceTo(tip) > 1e-8)
                    item.Strokes.Add(new Stroke([a, tip], StrokeKind.Outline, BoundaryRole.Silhouette));
            }
            items.Add(item);
        }
        foreach (var b in _bodies)
        {
            WorkCancellation.Check();
            var hull = PolyOps.ConvexHull(Samples(b).Select(p => ctx.Project(ToWorld(p))));
            if (hull.Count < 3) continue;
            var polygon = new Polygon(hull);
            var item = new DepthItem(ctx.Depth(ToWorld(b.Center)));
            item.Occluders.Add(polygon);
            item.Strokes.Add(new Stroke(polygon.ToClosedPolyline(), StrokeKind.Outline, BoundaryRole.Silhouette));
            if (ctx.Options.Shading && Math.Abs(polygon.SignedArea()) > ctx.Options.HatchSpacing * ctx.Options.HatchSpacing * 4)
            {
                // Screen-space tonal approximation for rounded organs; no claim of ray tracing.
                var c = ctx.Project(ToWorld(b.Center));
                double radius = Math.Max(1e-8, hull.Max(p => Math.Abs((p - c).Dot(ctx.TowardLight))));
                Shading.Hatch(ctx, item, polygon, p => Math.Clamp(.42 - .45 * (p - c).Dot(ctx.TowardLight) / radius, 0, 1), spacingFactor: 1.25);
            }
            if (ctx.Options.TextureDensity > 0 && b.PhyllotacticDisk)
                EmitDiskDetail(ctx, item, polygon, b);
            else if (ctx.Options.TextureDensity > 0)
            {
                for (int j = 0; j < b.Ribs; j++)
                {
                    var run = new List<Vec2>();
                    for (int k = 1; k < 24; k++)
                    {
                        var sample = Surface(b, -Math.PI / 2 + Math.PI * k / 24, Math.Tau * j / b.Ribs);
                        if (sample.Normal.RotateY(Yaw).Dot(ctx.Camera.Toward) > .05)
                            run.Add(ctx.Project(ToWorld(sample.Point)));
                        else { item.AddRange(Clip.Inside(run, polygon), StrokeKind.Detail); run = []; }
                    }
                    item.AddRange(Clip.Inside(run, polygon), StrokeKind.Detail);
                }
                int rows = Math.Clamp((int)Math.Round(7 * ctx.Options.TextureDensity), 2, 14);
                int cols = b.Ribs > 0 ? b.Ribs : 12;
                for (int k = 1; k <= rows; k++)
                for (int j = 0; j < cols; j++)
                {
                    var q = Surface(b, -1.15 + 2.3 * k / (rows + 1), Math.Tau * (j + (b.Ribs == 0 ? .5 * (k % 2) : 0)) / cols);
                    if (q.Normal.RotateY(Yaw).Dot(ctx.Camera.Toward) <= .12) continue;
                    var p = ctx.Project(ToWorld(q.Point));
                    if (!polygon.Contains(p)) continue;
                    double len = Math.Min(b.Width, b.HalfLength) * (b.Spines ? .14 : .055);
                    var n = ctx.Camera.ProjectDirection(q.Normal.RotateY(Yaw)).Normalized();
                    if (n.Length < .1) n = new Vec2(0, -1);
                    item.Add([p - n.Perp * len * .40, p, p + n.Perp * len * .40], StrokeKind.Detail);
                    if (b.Spines) item.Add([p, p + n * len], StrokeKind.Detail);
                }
            }
            items.Add(item);
        }
    }

    /// <summary>Projects Vogel samples on the existing rounded receptacle, emitting only visible, clipped vector marks.</summary>
    /// <param name="ctx">Camera and texture density.</param>
    /// <param name="item">Owner of the receptacle's projected strokes.</param>
    /// <param name="polygon">Projected body outline.</param>
    /// <param name="body">Adult flower receptacle.</param>
    private void EmitDiskDetail(RenderContext ctx, DepthItem item, Polygon polygon, Body body)
    {
        int count = Math.Clamp((int)Math.Round(48 * ctx.Options.TextureDensity), 1, 96);
        double len = body.Width * .095;
        for (int i = 0; i < count; i++)
        {
            var v = OrganDevelopment.Vogel(i, count);
            var sample = Surface(body, Math.Acos(.88 * v.Length), Math.Atan2(v.Y, v.X));
            // Avoid the singular normal exactly at the pole in the rounded-body formula.
            if (i == 0) sample = (body.Center + body.Axis * body.HalfLength, body.Axis);
            if (sample.Normal.RotateY(Yaw).Dot(ctx.Camera.Toward) <= .12) continue;
            var p = ctx.Project(ToWorld(sample.Point));
            item.AddRange(Clip.Inside([p - new Vec2(len, 0), p + new Vec2(len, 0)], polygon), StrokeKind.Detail);
        }
    }

    /// <inheritdoc/>
    public override void EmitShadows(Vec3 light, List<Polygon> ground) => EmitStageShadows(light, ground, 1);

    /// <inheritdoc/>
    public override void EmitShadows(Vec3 light, List<Polygon> ground, RenderOptions options)
    {
        if (_development) EmitStageShadows(light, ground, options.Growth);
        else base.EmitShadows(light, ground, options);
    }

    /// <summary>Emits ground shadows using the same staged organ geometry as the visible drawing.</summary>
    /// <param name="light">Light travel direction.</param>
    /// <param name="ground">Destination ground plane polygons.</param>
    /// <param name="growth">Normalized global growth.</param>
    private void EmitStageShadows(Vec3 light, List<Polygon> ground, double growth)
    {
        foreach (var stem in _stalks)
        {
            WorkCancellation.Check();
            double radius = _development && growth < .999 ? stem.Radius * Math.Pow(Math.Clamp(growth, .02, 1), .85) : stem.Radius;
            var p = SegmentShadow(StalkWorld(stem.A, growth), StalkWorld(stem.B, growth), radius, radius, light);
            if (p is not null) ground.Add(p);
        }
        foreach (var b in _blades)
        {
            WorkCancellation.Check();
            double maturity = BladeMaturity(b, growth);
            if (maturity <= 0) continue;
            var p = new Polygon(b.Ring.Select(q => ToGround(BladeWorld(b, q, growth, maturity), light)));
            if (Math.Abs(p.SignedArea()) > 1e-8) ground.Add(p);
        }
        foreach (var b in _bodies)
        {
            WorkCancellation.Check();
            var hull = PolyOps.ConvexHull(Samples(b).Select(q => ToGround(ToWorld(q), light)));
            if (hull.Count >= 3) ground.Add(new Polygon(hull));
        }
    }
}
