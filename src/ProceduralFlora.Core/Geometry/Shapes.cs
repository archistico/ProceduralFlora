using ProceduralFlora.Mathx;

namespace ProceduralFlora.Geometry;

/// <summary>How the border of a foliage mass is drawn.</summary>
public enum LeafEdge
{
    /// <summary>Cloud-like rounded scallops (broadleaf trees, rounded shrubs).</summary>
    Scallop,
    /// <summary>Small sharp teeth (conifers, holly-like shrubs).</summary>
    Jagged,
    /// <summary>Irregular small bumps (fine-leaved species).</summary>
    Fine,
    /// <summary>
    /// Small, almost regular rounded scallops on a lobed mass, as in the STANDARD broadleaf drawings: the border reads
    /// as a crisp chain of semicircles.
    /// </summary>
    Tufted,
    /// <summary>Sawtooth fringe of needles, longer on the underside (conifer tiers).</summary>
    Needles,
}

/// <summary>Small texture marks drawn inside foliage masses.</summary>
public enum LeafMark
{
    /// <summary>Omits the interior leaf texture marks.</summary>
    None,
    /// <summary>Curved stroke suggesting a leaf edge.</summary>
    Arc,
    /// <summary>Short tick used as a foliage texture stroke.</summary>
    Tick,
    /// <summary>Small dot within a foliage mass.</summary>
    Dot,
    /// <summary>Individual leaf-shaped mark.</summary>
    Leaf,
    /// <summary>Tiny "m" scribble of two bumps (STANDARD broadleaf texture).</summary>
    Squiggle,
    /// <summary>Small inked triangle, like a little fir seen from afar (STANDARD conifer texture).</summary>
    Tri,
}

/// <summary>Constructs planar outlines and texture strokes for botanical geometry.</summary>
public static class Shapes
{
    /// <summary>
    /// Builds the outline of a foliage mass: a noisy blob whose border is broken into small leaf-sized lobes.
    /// With <paramref name="lobing"/> &gt; 0 the base shape is the union of several offset circles (no longer a disc),
    /// the border lobes vary in size and a few notches separate leaf clusters.
    /// Returned as an open list of points (closing edge implied).
    /// </summary>
    /// <param name="c">Projected centre.</param>
    /// <param name="r">Nominal radius in drawing units.</param>
    /// <param name="leafSize">Nominal edge-detail size in drawing units, clamped to at least 0.2.</param>
    /// <param name="edge">Graphical edge treatment.</param>
    /// <param name="irregularity">Strength of shape variation.</param>
    /// <param name="rng">Random stream for shape and edge variation.</param>
    /// <param name="noise">Coherent shape noise.</param>
    /// <param name="lobing">Relative base lobing, clamped to [0,1].</param>
    /// <returns>Boundary vertices without an explicit closing duplicate.</returns>
    public static List<Vec2> LeafyOutline(Vec2 c, double r, double leafSize, LeafEdge edge, double irregularity, Rng rng, Perlin noise, double lobing = 0)
    {
        leafSize = Math.Max(leafSize, 0.2);
        lobing = Math.Clamp(lobing, 0, 1);

        // base shape: union of circles, all containing the centre so the outline stays star-shaped
        bool tufted = edge == LeafEdge.Tufted;
        var lobes = new List<(Vec2 o, double rho)> { (Vec2.Zero, r * (1 - (tufted ? 0.3 : 0.22) * lobing)) };
        int extra = lobing <= 0 ? 0 : (int)Math.Round(lobing * (tufted ? rng.Range(2.5, 5.5) : rng.Range(0.6, 3.6)));
        for (int k = 0; k < extra; k++)
        {
            double rho = r * (tufted ? rng.Range(0.36, 0.6) : rng.Range(0.42, 0.72));
            double dist = Math.Min(rho * 0.85, r * (tufted ? rng.Range(0.4, 0.7) : rng.Range(0.3, 0.62)));
            lobes.Add((Vec2.FromAngle(rng.Range(0, Math.PI * 2), dist), rho));
        }
        double ox = rng.Range(0, 100), oy = rng.Range(0, 100);
        double Radius(double a)
        {
            var u = Vec2.FromAngle(a);
            double best = 0;
            foreach (var (o, rho) in lobes)
            {
                double b = o.Dot(u);
                double disc = rho * rho - (o.LengthSquared - b * b);
                if (disc > 0) best = Math.Max(best, b + Math.Sqrt(disc));
            }
            return best * (1 + irregularity * noise.Signed(Math.Cos(a) * 1.1 + ox, Math.Sin(a) * 1.1 + oy));
        }

        // walk around the border with leaf clusters of varying size
        double phase = rng.Next() * Math.PI * 2;
        double baseLeaf = leafSize * edge switch { LeafEdge.Jagged => 0.7, LeafEdge.Tufted => 0.42, LeafEdge.Needles => 0.45, _ => 1.0 };
        var basePts = new List<Vec2>();
        for (double a = phase; a < phase + 2 * Math.PI - 1e-6 && basePts.Count < 400;)
        {
            double R = Math.Max(Radius(a), r * 0.2);
            basePts.Add(c + Vec2.FromAngle(a, R));
            double size = edge == LeafEdge.Tufted
                ? baseLeaf * rng.Range(0.75, 1.25) * (rng.Chance(0.12) ? 1.7 : 1)
                : baseLeaf * rng.Range(0.8, 1.2) * (1 + lobing * rng.Range(-0.45, 0.7));
            a += Math.Clamp(size / R, 0.03, 1.1);
        }
        if (basePts.Count < 6)
        {
            basePts.Clear();
            for (int i = 0; i < 8; i++) { double a = phase + Math.PI * 2 * i / 8; basePts.Add(c + Vec2.FromAngle(a, Radius(a))); }
        }

        int n = basePts.Count;
        var outPts = new List<Vec2>(n * 6);
        for (int i = 0; i < n; i++)
        {
            var a = basePts[i];
            var b = basePts[(i + 1) % n];
            var mid = Vec2.Lerp(a, b, 0.5);
            var chord = b - a;
            double len = chord.Length;
            var nrm = chord.Perp.Normalized();
            if (nrm.Dot(mid - c) < 0) nrm = -nrm;
            if (lobing > 0 && edge is not (LeafEdge.Tufted or LeafEdge.Needles) && rng.Chance(0.1 * lobing))
            {
                // notch between two leaf clusters
                outPts.Add(a);
                outPts.Add(mid - nrm * (len * rng.Range(0.25, 0.5)));
                continue;
            }
            switch (edge)
            {
                case LeafEdge.Scallop:
                {
                    double h = len * rng.Range(0.18, 0.42 + 0.15 * lobing);
                    var q = PolyOps.Quadratic(a, mid + nrm * (2 * h) + chord * rng.Range(-0.15, 0.15) * lobing, b, 5);
                    for (int k = 0; k < q.Count - 1; k++) outPts.Add(q[k]);
                    break;
                }
                case LeafEdge.Tufted:
                {
                    // near semicircle: the quadratic control point at 1.1 chord lengths gives a round bump
                    double h = len * rng.Range(0.42, 0.6);
                    var q = PolyOps.Quadratic(a, mid + nrm * (2 * h) + chord * rng.Range(-0.12, 0.12), b, 6);
                    for (int k = 0; k < q.Count - 1; k++) outPts.Add(q[k]);
                    break;
                }
                case LeafEdge.Needles:
                {
                    outPts.Add(a);
                    // teeth hang: longer where the outward normal points down (screen y down)
                    double down = Math.Max(0, nrm.Y);
                    double h = len * rng.Range(0.6, 1.1) * (1 + 1.6 * down);
                    var tip = Vec2.Lerp(a, b, rng.Range(0.3, 0.6)) + Vec2.Lerp(nrm, new Vec2(0, 1), 0.55 * down).Normalized() * h;
                    outPts.Add(tip);
                    break;
                }
                case LeafEdge.Jagged:
                {
                    outPts.Add(a);
                    double h = len * rng.Range(0.35, 0.8);
                    outPts.Add(Vec2.Lerp(a, b, rng.Range(0.35, 0.65)) + nrm * h);
                    break;
                }
                default:
                {
                    outPts.Add(a);
                    const int bumps = 2;
                    for (int k = 1; k <= bumps; k++)
                    {
                        double t = (double)k / (bumps + 1);
                        outPts.Add(Vec2.Lerp(a, b, t) + nrm * (len * rng.Range(0.05, 0.3)));
                    }
                    break;
                }
            }
        }
        return outPts;
    }

    /// <summary>
    /// "Lost edges": breaks a closed outline where it faces the light and the shape is bright, as pen-and-ink
    /// illustrators do. Bright masses then merge with their neighbours instead of reading as separate balloons.
    /// </summary>
    /// <param name="closed">Explicitly closed projected outline.</param>
    /// <param name="center">Projected centre.</param>
    /// <param name="towardLight">Projected direction towards light.</param>
    /// <param name="amount">Lost-edge intensity; nonpositive values return the original outline.</param>
    /// <param name="tone">Optional darkness evaluator.</param>
    /// <param name="noise">Coherent noise for edge retention.</param>
    /// <param name="freq">Spatial noise frequency in inverse drawing units.</param>
    /// <param name="minLength">Minimum retained stroke length in drawing units.</param>
    /// <returns>Retained outline fragments; does not determine silhouette ownership.</returns>
    public static List<List<Vec2>> OpenOutline(List<Vec2> closed, Vec2 center, Vec2 towardLight, double amount,
                                               Func<Vec2, double>? tone, Perlin noise, double freq, double minLength)
    {
        if (amount <= 0) return [closed];
        var keep = OutlinePredicate(center, towardLight, amount, tone, noise, freq);
        var pieces = Clip.ByPredicate(PolyOps.Resample(closed, Math.Max(0.1, minLength * 0.25)), keep);
        pieces.RemoveAll(l => PolyOps.Length(l) < minLength);
        return pieces;
    }

    /// <summary>Creates the deterministic light-side contour retention predicate used by artistic lost edges.</summary>
    /// <param name="center">Projected mass centre in drawing units.</param>
    /// <param name="towardLight">Projected direction toward the light.</param>
    /// <param name="amount">Lost-edge intensity; nonpositive values retain all points.</param>
    /// <param name="tone">Optional tone function sampled slightly inside the boundary.</param>
    /// <param name="noise">Coherent noise field.</param>
    /// <param name="freq">Spatial noise frequency in inverse drawing units.</param>
    /// <returns>Predicate returning true for retained contour samples.</returns>
    /// <remarks>The predicate does not classify silhouette ownership; the caller must protect external boundaries separately.</remarks>
    internal static Func<Vec2, bool> OutlinePredicate(Vec2 center, Vec2 towardLight, double amount,
        Func<Vec2, double>? tone, Perlin noise, double freq) => p =>
        {
            if (amount <= 0) return true;
            var dir = (p - center).Normalized();
            double facing = Math.Clamp((dir.Dot(towardLight) - 0.1) / 0.6, 0, 1);
            if (facing <= 0) return true;
            double bright = tone is null ? 1 : Math.Clamp(1 - 2.5 * tone(Vec2.Lerp(center, p, 0.85)), 0, 1);
            double erase = amount * facing * facing * (3 - 2 * facing) * bright;
            return erase < 0.04 || noise.Noise(p.X * freq + 7, p.Y * freq + 3) > 0.16 + 0.6 * erase;
        };

    /// <summary>Pushes points of a closed outline outward/inward alternately, giving a serrated edge.</summary>
    /// <param name="poly">Closed boundary to resample.</param>
    /// <param name="step">Resampling distance in drawing units.</param>
    /// <param name="amplitude">Nominal displacement in drawing units.</param>
    /// <param name="rng">Random stream for alternating tooth heights.</param>
    /// <returns>Serrated boundary vertices.</returns>
    public static List<Vec2> Serrate(IReadOnlyList<Vec2> poly, double step, double amplitude, Rng rng)
    {
        var pts = PolyOps.ResampleClosed(poly, step);
        if (pts.Count < 4) return pts;
        double area = new Polygon(pts).SignedArea();
        double sign = area > 0 ? -1 : 1; // outward normal direction for this winding
        var result = new List<Vec2>(pts.Count);
        for (int i = 0; i < pts.Count; i++)
        {
            var prev = pts[(i - 1 + pts.Count) % pts.Count];
            var next = pts[(i + 1) % pts.Count];
            var nrm = (next - prev).Perp.Normalized() * sign;
            double k = i % 2 == 0 ? rng.Range(0.6, 1.0) : -rng.Range(0.1, 0.35);
            result.Add(pts[i] + nrm * (amplitude * k));
        }
        return result;
    }

    /// <summary>Small leaf texture mark centred on <paramref name="p"/>, opening away from the light.</summary>
    /// <param name="kind">Graphic mark type.</param>
    /// <param name="p">Projected mark centre.</param>
    /// <param name="size">Nominal mark size in drawing units.</param>
    /// <param name="towardLight">Projected direction towards light.</param>
    /// <param name="rng">Random stream for mark orientation and shape.</param>
    /// <returns>Mark polyline or null when the type produces no mark.</returns>
    public static List<Vec2>? Mark(LeafMark kind, Vec2 p, double size, Vec2 towardLight, Rng rng)
    {
        double baseAngle = Math.Atan2(towardLight.Y, towardLight.X) + rng.Range(-0.6, 0.6);
        switch (kind)
        {
            case LeafMark.Arc:
            {
                var r = new List<Vec2>(5);
                double a0 = baseAngle + Math.PI * 0.5 + rng.Range(-0.2, 0.2);
                for (int i = 0; i < 5; i++)
                {
                    double a = a0 + Math.PI * i / 4.0;
                    r.Add(p + Vec2.FromAngle(a, size * 0.5));
                }
                return r;
            }
            case LeafMark.Tick:
            {
                double a = baseAngle + Math.PI * 0.5 + rng.Range(-0.5, 0.5);
                var d = Vec2.FromAngle(a, size * 0.5);
                var bend = d.Perp * 0.25;
                return [p - d, p + bend, p + d];
            }
            case LeafMark.Squiggle:
            {
                // "m": two small bumps on a nearly horizontal baseline
                double a = rng.Range(-0.35, 0.35);
                var d = Vec2.FromAngle(a, size * 0.5);
                var up = new Vec2(d.Y, -d.X).Normalized() * (size * rng.Range(0.28, 0.4));
                var s0 = p - d;
                var m = p + up * 0.15;
                var e = p + d;
                var r = new List<Vec2>(PolyOps.Quadratic(s0, Vec2.Lerp(s0, m, 0.5) + up * 1.6, m, 4));
                r.AddRange(PolyOps.Quadratic(m, Vec2.Lerp(m, e, 0.5) + up * 1.6, e, 4).Skip(1));
                return r;
            }
            case LeafMark.Tri:
            {
                // small inked triangle: outline plus a stroke down the middle fills it at plate scale
                double h = size * rng.Range(0.45, 0.6), w = h * rng.Range(0.7, 0.9);
                var apex = p + new Vec2(0, -h * 0.6);
                var l = p + new Vec2(-w / 2, h * 0.4);
                var rr = p + new Vec2(w / 2, h * 0.4);
                return [l, apex, rr, p + new Vec2(0, h * 0.4), apex, l];
            }
            case LeafMark.Dot:
                return [p, p + Vec2.FromAngle(rng.Range(0, 6.28), size * 0.12)];
            case LeafMark.Leaf:
            {
                double a = baseAngle + rng.Range(-1.2, 1.2);
                var d = Vec2.FromAngle(a, size * 0.55);
                var w = d.Perp * 0.35;
                var tip = p + d;
                var tail = p - d;
                var r = new List<Vec2>(PolyOps.Quadratic(tail, p + w * 2, tip, 4));
                r.AddRange(PolyOps.Quadratic(tip, p - w * 2, tail, 4).Skip(1));
                return r;
            }
            default:
                return null;
        }
    }

    /// <summary>A tiny five- or six-petal flower glyph (outline and centre) and its occluding polygon.</summary>
    /// <param name="c">Projected flower centre.</param>
    /// <param name="r">Nominal flower radius in drawing units.</param>
    /// <param name="rng">Random stream for petal count and angular phase.</param>
    /// <returns>Explicitly closed flower and centre strokes, with an implicitly closed occluding polygon.</returns>
    public static (List<List<Vec2>> strokes, Polygon disc) Flower(Vec2 c, double r, Rng rng)
    {
        int petals = rng.Chance(0.3) ? 6 : 5;
        double phase = rng.Next() * Math.PI * 2;
        var outline = new List<Vec2>();
        for (int i = 0; i < petals; i++)
        {
            double a0 = phase + 2 * Math.PI * i / petals;
            double a1 = phase + 2 * Math.PI * (i + 1) / petals;
            var p0 = c + Vec2.FromAngle(a0, r * 0.25);
            var p1 = c + Vec2.FromAngle(a1, r * 0.25);
            var tip = c + Vec2.FromAngle((a0 + a1) / 2, r * 1.6);
            var q = PolyOps.Quadratic(p0, tip, p1, 6);
            outline.AddRange(q.Take(q.Count - 1));
        }
        var closed = new List<Vec2>(outline) { outline[0] };
        var centre = PolyOps.Circle(c, r * 0.22, 8);
        centre.Add(centre[0]);
        return ([closed, centre], new Polygon(outline));
    }
}
