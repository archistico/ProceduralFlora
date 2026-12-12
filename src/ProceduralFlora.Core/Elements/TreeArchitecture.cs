using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Processing;

namespace ProceduralFlora.Elements;

/// <summary>Alternative adult skeleton construction for the broadleaf architecture experiment.</summary>
public enum BranchArchitecture
{
    /// <summary>The unchanged attractor-based space colonization generator.</summary>
    Colonization,
    /// <summary>A persistent main apex produces lateral branches.</summary>
    Monopodial,
    /// <summary>Each apex is replaced by two inclined successors.</summary>
    Sympodial,
}

/// <summary>A node in a parent-first experimental tree, including explicit straight-axis continuation.</summary>
/// <param name="Position">Position in world units.</param>
/// <param name="Parent">Parent index, or -1 for the root.</param>
/// <param name="Iteration">Discrete derivation step, not biological age.</param>
/// <param name="Continuation">Whether this edge continues the parent's declared axis.</param>
public readonly record struct ArchitectureNode(Vec3 Position, int Parent, int Iteration, bool Continuation);

/// <summary>
/// Bounded, direct graph expansion inspired by ABOP chapter 2. Not a general L-system interpreter,
/// species-calibrated simulation or exact reproduction of the book's examples.
/// </summary>
public static class TreeArchitecture
{
    private readonly record struct Bud(int Parent, Vec3 Heading, double Length, bool Leader, bool Continuation, double Azimuth, int Side);

    /// <summary>Turns a heading toward a tropism vector by a bounded cross-product correction.</summary>
    /// <param name="heading">Nonzero initial direction.</param>
    /// <param name="target">Preferred direction, whose magnitude scales the correction.</param>
    /// <param name="susceptibility">Nonnegative angular susceptibility in radians per unit target magnitude.</param>
    /// <returns>Unit heading, with zero correction for a parallel or antiparallel target.</returns>
    public static Vec3 TurnToward(Vec3 heading, Vec3 target, double susceptibility)
    {
        var h = heading.Normalized();
        if (h.LengthSquared < .5 || !double.IsFinite(h.LengthSquared) || !double.IsFinite(target.LengthSquared) ||
            !double.IsFinite(susceptibility) || susceptibility < 0)
            throw new ArgumentException("Invalid tropism parameters.");
        var tangent = target - h * h.Dot(target);
        double strength = tangent.Length;
        if (strength < 1e-12) return h;
        double angle = Math.Min(Math.Min(.35, susceptibility * strength), Math.Acos(Math.Clamp(h.Dot(target.Normalized()), -1, 1)));
        return (h * Math.Cos(angle) + tangent / strength * Math.Sin(angle)).Normalized();
    }

    /// <summary>Constructs a single-stem adult graph and fits its crown skeleton to nominal height.</summary>
    /// <param name="spec">Broadleaf dimensions, density and growth bias. The legacy attractor envelope is not used.</param>
    /// <param name="rng">Deterministic stream; the caller supplies an independent fork.</param>
    /// <returns>Parent-first nodes, with a fixed root and positive edge lengths.</returns>
    public static ArchitectureNode[] Build(ColonizationSpec spec, Rng rng)
    {
        if (spec.Architecture is not (BranchArchitecture.Monopodial or BranchArchitecture.Sympodial) ||
            !double.IsFinite(spec.Height) || spec.Height <= 0 || !double.IsFinite(spec.CrownBase) ||
            !double.IsFinite(spec.CrownWidth) || !double.IsFinite(spec.Irregularity))
            throw new ArgumentException("Invalid experimental architecture specification.", nameof(spec));
        bool mono = spec.Architecture == BranchArchitecture.Monopodial;
        double baseY = Math.Clamp(spec.CrownBase, .08, .78);
        double spread = Math.Clamp(spec.CrownWidth, .2, 1.5);
        double irregular = Math.Clamp(spec.Irregularity, 0, 1);
        int rounds = spec.Attractors < 650 ? 6 : spec.Attractors < 1250 ? 7 : 8;
        var nodes = new List<ArchitectureNode> { new(Vec3.Zero, -1, 0, false) };
        const int boleSegments = 8;
        for (int j = 1; j <= boleSegments; j++)
            nodes.Add(new(new Vec3(0, baseY * j / boleSegments, 0), nodes.Count - 1, 0, true));
        double startAzimuth = rng.Range(0, Math.PI * 2);
        // The first crown internode continues the bole before producing two apices.
        var buds = new List<Bud> { new(boleSegments, Vec3.UnitY, .20, true, true, startAzimuth, 1) };
        for (int step = 1; step <= rounds; step++)
        {
            var next = new List<Bud>(buds.Count * 2);
            foreach (var bud in buds)
            {
                WorkCancellation.Check();
                var h = bud.Heading;
                var target = spec.Shape == CrownShape.Weeping && !bud.Leader ? new Vec3(0,-.18,0) : spec.Tropism;
                int p = bud.Parent;
                // Three subdivisions per internode enable existing smoothing and harmonic experiments.
                for (int j = 0; j < 3; j++)
                {
                    h = TurnToward(h, target, .30);
                    // The initial laboratory model deliberately excludes descending wood axes.
                    if (h.Y < .08) h = new Vec3(h.X, .08, h.Z).Normalized();
                    nodes.Add(new(nodes[p].Position + h * (bud.Length / 3), p, step, j > 0 || bud.Continuation));
                    p = nodes.Count - 1;
                }
                if (step == rounds) continue;
                var radial = new Vec3(Math.Cos(bud.Azimuth), 0, Math.Sin(bud.Azimuth));
                var side = bud.Leader ? radial - h * radial.Dot(h) : Vec3.UnitY.Cross(h);
                if (side.LengthSquared < 1e-8) side = radial - h * radial.Dot(h);
                if (side.LengthSquared < 1e-8) side = h.Cross(new Vec3(1,0,0));
                side = side.Normalized() * bud.Side;
                double angle = (22 + 23 * spread + rng.Range(-5,5) * irregular) * Math.PI / 180;
                if (mono)
                {
                    next.Add(new(p, h, bud.Length * .86, bud.Leader, true, bud.Azimuth + 2.39996323, bud.Leader ? 1 : -bud.Side));
                    next.Add(new(p, Incline(h, side, angle), bud.Length * Math.Clamp(.46 + .25 * spread,.50,.82), false, false, bud.Azimuth, -bud.Side));
                }
                else
                {
                    // Neither successor is the original apex; both are inclined.
                    double az = bud.Azimuth + 2.39996323;
                    next.Add(new(p, Incline(h, side, angle * .65), bud.Length * .82, false, false, az, -bud.Side));
                    next.Add(new(p, Incline(h, -side, angle), bud.Length * .73, false, false, az + Math.PI, bud.Side));
                }
            }
            buds = next;
        }
        double crownHeight = nodes.Max(n => n.Position.Y) - baseY;
        double scale = (1 - baseY) / crownHeight;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i]; var p = n.Position;
            if (i > boleSegments) p = new(p.X * scale, baseY + (p.Y - baseY) * scale, p.Z * scale);
            nodes[i] = n with { Position = p * spec.Height };
        }
        return nodes.ToArray();
    }

    /// <summary>Constructs a unit direction at an angle in the plane of two orthonormal directions.</summary>
    private static Vec3 Incline(Vec3 h, Vec3 side, double angle) => (h * Math.Cos(angle) + side * Math.Sin(angle)).Normalized();
}
