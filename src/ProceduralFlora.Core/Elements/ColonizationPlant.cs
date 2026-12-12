using ProceduralFlora.Processing;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Elements;

/// <summary>Crown envelope used to place branch attractors.</summary>
public enum CrownShape
{
    /// <summary>Rounded crown with a broad middle.</summary>
    Round,
    /// <summary>Elongated crown with rounded ends.</summary>
    Oval,
    /// <summary>Low crown extending out to the sides.</summary>
    Spreading,
    /// <summary>Crown that tapers toward the top.</summary>
    Conical,
    /// <summary>Raised canopy with a broad, flattened top.</summary>
    Umbrella,
    /// <summary>Tall, narrow growth habit.</summary>
    Columnar,
    /// <summary>Crown with drooping foliage.</summary>
    Weeping,
    /// <summary>Asymmetric crown with an uneven outline.</summary>
    Irregular,
}

/// <summary>Parameters of a plant grown by space colonization (broadleaf trees and woody shrubs).</summary>
public sealed class ColonizationSpec
{
    // --- size and crown envelope (world units: 1 = 10 cm) ---
    /// <summary>Target plant height in world units.</summary>
    public double Height { get; set; } = 120;
    /// <summary>Height of the crown bottom as a fraction of the total height.</summary>
    public double CrownBase { get; set; } = 0.35;
    /// <summary>Crown diameter / total height.</summary>
    public double CrownWidth { get; set; } = 0.75;
    /// <summary>Depth (Z) radius / width (X) radius of the crown.</summary>
    public double CrownDepthRatio { get; set; } = 1.0;
    /// <summary>Envelope used to distribute attractors within the crown.</summary>
    public CrownShape Shape { get; set; } = CrownShape.Round;
    /// <summary>Noise amplitude on the crown envelope.</summary>
    public double ShapeNoise { get; set; } = 0.22;
    /// <summary>0..1, holes in the attractor cloud (gives airy, irregular crowns).</summary>
    public double Gaps { get; set; } = 0.25;
    /// <summary>No attractors below this fraction of the height (keeps shrubs off the ground).</summary>
    public double MinAttractorHeight { get; set; } = 0.0;

    // --- space colonization ---
    /// <summary>Target number of points that guide branch growth.</summary>
    public int Attractors { get; set; } = 900;
    /// <summary>Maximum distance at which an attractor can guide a branch node.</summary>
    public double Influence { get; set; } = 15;
    /// <summary>Distance at which a branch node consumes an attractor.</summary>
    public double KillDistance { get; set; } = 3.6;
    /// <summary>Length of a new branch segment in world units.</summary>
    public double Step { get; set; } = 1.8;
    /// <summary>Maximum number of colonization iterations.</summary>
    public int MaxIterations { get; set; } = 320;
    /// <summary>Directional bias added to each new growth direction.</summary>
    public Vec3 Tropism { get; set; } = new(0, 0.12, 0);
    /// <summary>Amplitude of the random perturbation to branch direction.</summary>
    public double Jitter { get; set; } = 0.25;

    // --- stems ---
    /// <summary>Number of stems from which growth begins.</summary>
    public int Roots { get; set; } = 1;
    /// <summary>Outward tilt of the stems for multi-stem plants (0 = vertical).</summary>
    public double RootSpread { get; set; } = 0;
    /// <summary>Magnitude of the initial sideways bias of the stems.</summary>
    public double TrunkLean { get; set; } = 0.05;

    /// <summary>Enables the experimental three-component angular deformation of the adult skeleton.</summary>
    public bool HarmonicBranches { get; set; }
    /// <summary>Enables anchored wood axes and bounded child-base flares for true junctions.</summary>
    public bool SmoothJunctions { get; set; }
    /// <summary>Optional experimental broadleaf skeleton; default uses attractors.</summary>
    public BranchArchitecture Architecture { get; set; }
    /// <summary>Requested mass generator, reserved for the broadleaf integration.</summary>
    public FoliageMassEngine MassEngine { get; set; } = FoliageMassEngine.Legacy;

    // --- pipe model ---
    /// <summary>Exponent relating branch radius to the number of tips it supports.</summary>
    public double PipeExponent { get; set; } = 2.4;
    /// <summary>Trunk base radius / total height.</summary>
    public double BaseRadiusRatio { get; set; } = 0.032;
    /// <summary>Amount by which the trunk widens near ground level.</summary>
    public double Flare { get; set; } = 0.5;

    // --- foliage ---
    /// <summary>Target number of foliage masses formed from branch tips.</summary>
    public int Clumps { get; set; } = 42;
    /// <summary>Fit organic 3D lobed foliage to the branch tips (broadleaf and shrub factories).</summary>
    public bool OrganicFoliage { get; set; }
    /// <summary>
    /// Amount of foliage around 1: below 1 some masses are left out and the others shrink, so the crown turns
    /// airy and shows its limbs; above 1 the masses swell into a full crown.
    /// </summary>
    public double Fullness { get; set; } = 1;
    /// <summary>Extra radius around a group of tips, in world units.</summary>
    public double ClumpPad { get; set; } = 4.5;
    /// <summary>Nominal size of leaf detail in drawing units.</summary>
    public double LeafSize { get; set; } = 3.0;
    /// <summary>Pattern used along the boundary of each foliage mass.</summary>
    public LeafEdge Edge { get; set; } = LeafEdge.Scallop;
    /// <summary>Amount of variation in the foliage fringe.</summary>
    public double EdgeIrregularity { get; set; } = 0.18;
    /// <summary>0..1 density of leaf texture marks.</summary>
    public double FoliageDensity { get; set; } = 0.55;
    /// <summary>Shape of the texture marks inside foliage masses.</summary>
    public LeafMark Mark { get; set; } = LeafMark.Arc;
    /// <summary>0..1 amount of flowers on the foliage masses.</summary>
    public double Flowers { get; set; } = 0;
    /// <summary>Whether to render the branch skeleton without foliage.</summary>
    public bool Leafless { get; set; }
    /// <summary>Evergreen plants keep their foliage in every season.</summary>
    public bool Evergreen { get; set; }
    /// <summary>Vertical stretch of the foliage masses (&gt;1 hanging curtains of a weeping tree, &lt;1 flat pine pads).</summary>
    public double MassStretch { get; set; } = 1;
    /// <summary>Downward shift of the masses, as a fraction of their radius.</summary>
    public double MassDrop { get; set; } = 0;
    /// <summary>
    /// 0..1 irregularity: asymmetric multi-lobed crowns, pruned sides, uneven and lobed foliage masses.
    /// </summary>
    public double Irregularity { get; set; } = 0.5;
    /// <summary>Hatch angle used inside the foliage (radians, screen space).</summary>
    public double HatchAngle { get; set; } = Math.PI / 4;
}

/// <summary>
/// Broadleaf tree or woody shrub: skeleton grown by space colonization, thickness by the pipe model,
/// foliage grouped in leafy masses drawn in front of the branches with hidden-line removal.
/// </summary>
public sealed partial class ColonizationPlant : SceneElement
{
    /// <summary>Adult foliage cluster centred on grouped branch tips.</summary>
    /// <param name="Center">Local centre of the cluster.</param>
    /// <param name="Radius">Nominal local radius, used by the legacy shape and approximate shadows.</param>
    /// <param name="Form">Optional organic form; null selects the legacy mass geometry.</param>
    private sealed record Mass(Vec3 Center, double Radius, OrganicFoliageForm? Form = null);

    /// <summary>Ordered skeleton-node indices forming a branch chain, with its parent chain reference.</summary>
    private sealed class Chain
    {
        /// <summary>Mutable ordered indices into the plant skeleton.</summary>
        public List<int> Nodes { get; } = [];
        /// <summary>Parent chain index, or minus one for a root chain.</summary>
        public int Parent { get; init; } = -1;
    }

    private readonly ColonizationSpec _spec;
    private readonly string _category;
    private readonly Rng _renderRng;
    private readonly Perlin _noise;

    private readonly List<Vec3> _p = [];
    private readonly List<int> _parent = [];
    private readonly Dictionary<int, int> _continuations = [];
    private readonly List<List<int>> _children = [];
    private readonly List<int> _iter = [];
    private double[] _radius = [];
    private double[] _pathDist = [];
    private double _maxPath = 1;
    private double[] _massDist = [];
    private readonly List<Chain> _chains = [];
    private readonly List<Mass> _masses = [];
    private double _height, _footprint;

    /// <summary>Grows the plant skeleton and constructs its foliage masses.</summary>
    /// <param name="spec">Species and growth parameters.</param>
    /// <param name="rng">Deterministic element stream.</param>
    /// <param name="category">Human-readable element category.</param>
    public ColonizationPlant(ColonizationSpec spec, Rng rng, string category)
    {
        FoliageMassPolicy.EnsureAvailable(spec.MassEngine);
        _spec = spec;
        _category = category;
        _renderRng = rng.Fork("render");
        _noise = new Perlin(rng.Fork("noise"));
        Grow(rng.Fork("grow"));
    }

    /// <inheritdoc/>
    public override string Category => _category;
    /// <inheritdoc/>
    public override double FootprintRadius => _footprint;
    /// <inheritdoc/>
    public override double Height => _height;
    /// <summary>Number of nodes in the generated adult skeleton.</summary>
    public int NodeCount => _p.Count;
    /// <summary>Maximum recorded growth iteration, or zero for an empty skeleton.</summary>
    public int Iterations => _iter.Count == 0 ? 0 : _iter.Max();

    /// <summary>Returns the adult Enhanced mass families after thinning, in stable mass order.</summary>
    /// <returns>Empty for other engines or a leafless plant.</returns>
    public IReadOnlyList<string> GetEnhancedMassFamilies() => _masses.Where(m => m.Form?.AnalyticFamily is not null)
        .Select(m => m.Form!.AnalyticFamily!).ToArray();

    /// <summary>Returns the adult Enhanced nominal radii after hierarchy, in stable mass order.</summary>
    /// <returns>Empty for other engines or a leafless plant.</returns>
    public IReadOnlyList<double> GetEnhancedMassRadii() => _masses.Where(m => m.Form?.AnalyticFamily is not null)
        .Select(m => m.Radius).ToArray();

    // ------------------------------------------------------------------ envelope

    /// <summary>Evaluates the radial crown envelope at a normalized height.</summary>
    /// <param name="t">Normalized height through the crown.</param>
    /// <returns>Relative crown radius.</returns>
    private double Profile(double t)
    {
        t = Math.Clamp(t, 0, 1);
        double round = Math.Sqrt(Math.Max(0, 1 - (2 * t - 1) * (2 * t - 1)));
        switch (_spec.Shape)
        {
            case CrownShape.Oval: return Math.Pow(round, 0.8);
            case CrownShape.Spreading: return Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(2 * t - 1), 2.6)), 0.5);
            case CrownShape.Conical: return Math.Min(1, t * 7) * Math.Pow(1 - t, 0.9);
            case CrownShape.Umbrella:
            {
                double r = Math.Sqrt(Math.Max(0, 1 - (1 - t) * (1 - t)));
                if (t > 0.82) r *= 0.45 + 0.55 * Math.Sqrt((1 - t) / 0.18);
                return r;
            }
            case CrownShape.Columnar: return t < 0.5 ? Math.Min(1, Math.Sin(Math.PI * t) * 1.9) : Math.Pow((1 - t) / 0.5, 0.8);
            default: return round;
        }
    }

    // irregular crowns: secondary lobes (normalised crown coordinates) and an optional pruned side
    private readonly List<(Vec3 c, double r)> _lobes = [];
    private Vec2 _shift;
    private Vec2 _pruneDir;
    private double _pruneAt = double.MaxValue;

    /// <summary>Initializes asymmetric offsets, additional lobes and an optional pruned side.</summary>
    /// <param name="r">Deterministic envelope stream.</param>
    private void BuildIrregularEnvelope(Rng r)
    {
        double irr = Math.Clamp(_spec.Irregularity, 0, 1);
        _shift = new Vec2(r.Range(-1, 1), r.Range(-1, 1)) * (0.18 * irr);
        int lobes = (int)Math.Round(irr * r.Range(0.5, 3.5));
        for (int i = 0; i < lobes; i++)
        {
            double a = r.Range(0, Math.PI * 2);
            double d = r.Range(0.45, 0.85);
            _lobes.Add((new Vec3(Math.Cos(a) * d, r.Range(0.25, 0.85), Math.Sin(a) * d), r.Range(0.3, 0.5)));
        }
        if (r.Chance(0.55 * irr))
        {
            _pruneDir = Vec2.FromAngle(r.Range(0, Math.PI * 2));
            _pruneAt = r.Range(0.35, 0.7);
        }
    }

    /// <summary>Tests whether a candidate attractor lies within the allowed crown envelope.</summary>
    /// <param name="p">Local candidate point.</param>
    /// <param name="y0">Lower crown height.</param>
    /// <param name="y1">Upper crown height.</param>
    /// <param name="rx">Horizontal X radius.</param>
    /// <param name="rz">Horizontal Z radius.</param>
    /// <returns>True when the point passes the height, pruning and envelope tests.</returns>
    private bool InCrown(Vec3 p, double y0, double y1, double rx, double rz)
    {
        if (p.Y < y0 || p.Y > y1 || p.Y < _spec.MinAttractorHeight * _spec.Height) return false;
        double t = (p.Y - y0) / (y1 - y0);
        double nx = p.X / rx - _shift.X, nz = p.Z / rz - _shift.Y;
        if (nx * _pruneDir.X + nz * _pruneDir.Y > _pruneAt) return false;
        double ang = Math.Atan2(nz, nx);
        double k = 1 + _spec.ShapeNoise * _noise.Signed(Math.Cos(ang) * 0.9 + 10, Math.Sin(ang) * 0.9 + 10, t * 1.6);
        if (Math.Sqrt(nx * nx + nz * nz) <= Profile(t) * k) return true;
        foreach (var (c, r) in _lobes)
        {
            double dx = nx - c.X, dy = (t - c.Y) * (y1 - y0) / Math.Max(rx, 1e-6), dz = nz - c.Z;
            if (dx * dx + dy * dy + dz * dz <= r * r) return true;
        }
        return false;
    }

    // ------------------------------------------------------------------ growth

    /// <summary>Appends a skeleton node and updates the parent-child relation.</summary>
    /// <param name="p">Local node position.</param>
    /// <param name="parent">Parent index, or -1 for a root.</param>
    /// <param name="iter">Growth iteration when added.</param>
    /// <returns>Index of the added node.</returns>
    private int AddNode(Vec3 p, int parent, int iter)
    {
        int i = _p.Count;
        _p.Add(p);
        _parent.Add(parent);
        _children.Add([]);
        _iter.Add(iter);
        if (parent >= 0) _children[parent].Add(i);
        return i;
    }

    /// <summary>Grows the skeleton by space colonization and builds radii, chains and foliage.</summary>
    /// <param name="rng">Deterministic growth stream.</param>
    private void Grow(Rng rng)
    {
        var s = _spec;
        if (s.Architecture != BranchArchitecture.Colonization)
        {
            foreach (var node in TreeArchitecture.Build(s, rng.Fork("architecture")))
            {
                int index = AddNode(node.Position, node.Parent, node.Iteration);
                if (node.Parent >= 0 && node.Continuation) _continuations.Add(node.Parent, index);
            }
            CompleteGrowth(rng);
            return;
        }
        double H = s.Height;
        double y0 = H * s.CrownBase, y1 = H;
        double rx = H * s.CrownWidth / 2, rz = rx * s.CrownDepthRatio;
        BuildIrregularEnvelope(rng.Fork("envelope"));

        // 1. attractors
        var attractors = new List<Vec3>(s.Attractors);
        double gapF = 1.0 / Math.Max(4, rx * 0.5);
        double gapThreshold = s.Gaps <= 0 ? -1 : 0.34 + 0.16 * s.Gaps;
        double pad = 1 + s.ShapeNoise + 0.6 * s.Irregularity;
        for (int tries = 0; attractors.Count < s.Attractors && tries < s.Attractors * 400; tries++)
        {
            WorkCancellation.Check();
            var p = new Vec3(rng.Range(-rx, rx) * pad, rng.Range(y0, y1), rng.Range(-rz, rz) * pad);
            if (!InCrown(p, y0, y1, rx, rz)) continue;
            if (gapThreshold > 0 && _noise.Noise(p.X * gapF + 50, p.Y * gapF + 50, p.Z * gapF + 50) < gapThreshold) continue;
            attractors.Add(p);
        }
        if (attractors.Count == 0) attractors.Add(new Vec3(0, (y0 + y1) / 2, 0));
        var alive = Enumerable.Repeat(true, attractors.Count).ToArray();

        // 2. stems: grow straight-ish until they reach the crown
        int roots = Math.Max(1, s.Roots);
        double inf2 = s.Influence * s.Influence;
        for (int r = 0; r < roots; r++)
        {
            double az = 2 * Math.PI * r / roots + rng.Range(-0.4, 0.4);
            var outward = new Vec3(Math.Cos(az), 0, Math.Sin(az));
            var basePos = roots == 1 ? Vec3.Zero : outward * rng.Range(0.3, 1.2);
            var lean = new Vec3(rng.Range(-1, 1), 0, rng.Range(-1, 1)) * s.TrunkLean;
            var dir = (Vec3.UnitY + outward * s.RootSpread * rng.Range(0.6, 1.3) + lean).Normalized();
            int cur = AddNode(basePos, -1, 0);
            double noiseOff = rng.Range(0, 100);
            int maxSteps = (int)(H / s.Step * 1.2);
            for (int k = 0; k < maxSteps; k++)
            {
                var p = _p[cur];
                bool near = false;
                foreach (var a in attractors)
                    if (a.DistanceSquaredTo(p) < inf2) { near = true; break; }
                if (near && k > 2) break;
                var wob = new Vec3(_noise.Signed(k * 0.08, noiseOff), 0, _noise.Signed(k * 0.08, noiseOff + 7)) * 0.18;
                var d = (dir + wob).Normalized();
                cur = AddNode(p + d * s.Step, cur, 0);
            }
        }

        // 3. space colonization
        var grid = new SpatialHash(s.Influence);
        for (int i = 0; i < _p.Count; i++) grid.Add(i, _p[i]);
        double kill2 = s.KillDistance * s.KillDistance;
        var acc = new List<Vec3>();
        var cnt = new List<int>();
        const int maxNodes = 16000;
        for (int it = 1; it <= s.MaxIterations && _p.Count < maxNodes; it++)
        {
            WorkCancellation.Check();
            while (acc.Count < _p.Count) { acc.Add(Vec3.Zero); cnt.Add(0); }
            for (int i = 0; i < acc.Count; i++) { acc[i] = Vec3.Zero; cnt[i] = 0; }

            bool anyAlive = false;
            for (int a = 0; a < attractors.Count; a++)
            {
                WorkCancellation.Check();
                if (!alive[a]) continue;
                var ap = attractors[a];
                int nearest = grid.Nearest(ap, _p, s.Influence, out double d2);
                if (nearest < 0) { anyAlive = true; continue; }
                if (d2 < kill2) { alive[a] = false; continue; }
                anyAlive = true;
                acc[nearest] += (ap - _p[nearest]).Normalized();
                cnt[nearest]++;
            }
            if (!anyAlive) break;

            int before = _p.Count;
            for (int n = 0; n < before; n++)
            {
                if (cnt[n] == 0) continue;
                var dir = acc[n].Normalized();
                if (dir.Length < 0.5) continue;
                var tropism = s.Tropism;
                if (s.Shape == CrownShape.Weeping) tropism += new Vec3(0, -0.25 * Math.Min(1, it / 40.0), 0);
                dir = (dir + tropism + rng.OnUnitSphere() * s.Jitter).Normalized();
                var np = _p[n] + dir * s.Step;
                bool dup = false;
                foreach (int c in _children[n])
                    if (_p[c].DistanceSquaredTo(np) < s.Step * s.Step * 0.25) { dup = true; break; }
                if (dup) continue;
                int idx = AddNode(np, n, it);
                grid.Add(idx, np);
            }
            if (_p.Count == before) break;
        }

        CompleteGrowth(rng);
    }

    /// <summary>Builds radii, rendering chains, optional deformation, foliage and bounds for either skeleton.</summary>
    /// <param name="rng">Deterministic growth and foliage stream.</param>
    private void CompleteGrowth(Rng rng)
    {
        var s = _spec;
        ComputeRadii();
        BuildChains();
        if (s.HarmonicBranches)
        {
            // Parent-before-child axes reuse node indices. Deform before fitting any foliage or growth data.
            var axes = _chains.Select(c => new BranchAxis(c.Nodes, c.Parent)).ToArray();
            var positions = BranchMorphology.Deform(_p, axes, rng.Fork("harmonic-branches"), s.Height * .06);
            for (int i = 0; i < _p.Count; i++) _p[i] = positions[i];
        }
        if (!s.Leafless) BuildMasses(rng);
        if (s.MassEngine == FoliageMassEngine.LegacyEnhanced)
        {
            var stream = rng.Fork("le04-analytic");
            var families = FoliageMassPolicy.EnhancedFamilies(_masses.Count, s.Irregularity, stream);
            for (int i=0;i<_masses.Count;i++)
            {
                WorkCancellation.Check();
                var m = _masses[i];
                if (m.Form is null) throw new InvalidOperationException("Enhanced requires organic foliage.");
                string family = families[i];
                _masses[i] = m with { Form=m.Form.WithAnalyticShape(family,m.Form.PrefersHorizontal,stream.Fork(i)) };
            }
        }
        ComputeGrowthOrder();

        // bounds
        double h = 0, f = 0;
        foreach (var p in _p) { h = Math.Max(h, p.Y); f = Math.Max(f, Math.Sqrt(p.X * p.X + p.Z * p.Z)); }
        foreach (var m in _masses)
        {
            double vertical = m.Radius * (m.Form?.VerticalExtent ?? 1);
            double cy = m.Form is null ? m.Center.Y : Math.Max(vertical, m.Center.Y - m.Radius * s.MassDrop);
            h = Math.Max(h, cy + vertical);
            f = Math.Max(f, Math.Sqrt(m.Center.X * m.Center.X + m.Center.Z * m.Center.Z) + m.Radius * (m.Form?.HorizontalExtent ?? 1));
        }
        _height = h;
        _footprint = f;
    }

    /// <summary>Computes branch thickness according to the pipe model.</summary>
    private void ComputeRadii()
    {
        var s = _spec;
        int n = _p.Count;
        _radius = new double[n];
        const double tip = 0.1;
        for (int i = n - 1; i >= 0; i--)
        {
            if (_children[i].Count == 0) { _radius[i] = tip; continue; }
            double sum = 0;
            foreach (int c in _children[i]) sum += Math.Pow(_radius[c], s.PipeExponent);
            _radius[i] = Math.Pow(sum, 1.0 / s.PipeExponent);
        }
        double rawBase = 0;
        for (int i = 0; i < n; i++) if (_parent[i] < 0) rawBase = Math.Max(rawBase, _radius[i]);
        double target = s.Height * s.BaseRadiusRatio;
        double k = rawBase > 0 ? target / rawBase : 1;
        double flareH = s.Height * 0.03;
        for (int i = 0; i < n; i++)
        {
            double r = Math.Max(0.07, _radius[i] * k);
            if (_p[i].Y < flareH * 4) r *= 1 + s.Flare * Math.Exp(-_p[i].Y / flareH);
            _radius[i] = r;
        }
    }

    /// <summary>Groups connected skeleton nodes into branch chains for rendering.</summary>
    private void BuildChains()
    {
        var stack = new Stack<(int start, int parentChain, int joint)>();
        for (int i = _p.Count - 1; i >= 0; i--) if (_parent[i] < 0) stack.Push((i, -1, -1));
        while (stack.Count > 0)
        {
            var (start, pc, joint) = stack.Pop();
            var chain = new Chain { Parent = pc };
            int ci = _chains.Count;
            _chains.Add(chain);
            if (joint >= 0) chain.Nodes.Add(joint);
            int cur = start;
            while (true)
            {
                chain.Nodes.Add(cur);
                var kids = _children[cur];
                if (kids.Count == 0) break;
                int main = kids[0];
                if (_continuations.TryGetValue(cur, out int continuation)) main = continuation;
                else foreach (int k in kids) if (_radius[k] > _radius[main]) main = k;
                foreach (int k in kids) if (k != main) stack.Push((k, ci, cur));
                cur = main;
            }
        }
    }

    /// <summary>Groups branch tips using clustering and constructs their foliage masses.</summary>
    /// <param name="rng">Deterministic clustering and mass stream.</param>
    private void BuildMasses(Rng rng)
    {
        var tips = new List<Vec3>();
        for (int i = 0; i < _p.Count; i++)
            if (_children[i].Count == 0 && _parent[i] >= 0) { tips.Add(_p[i]); }
        // nodes just below the tips also carry foliage
        for (int i = 0; i < _p.Count; i++)
            if (_children[i].Count == 1 && _children[_children[i][0]].Count == 0 && _radius[i] < 0.35) { tips.Add(_p[i]); }
        if (tips.Count == 0) return;

        int k = Math.Clamp(_spec.Clumps, 1, Math.Max(1, tips.Count / 3));
        var centers = KMeans(tips, k, rng);
        var members = new List<Vec3>[centers.Count];
        for (int i = 0; i < members.Length; i++) members[i] = [];
        for (int j = 0; j < tips.Count; j++)
        {
            int ci = NearestIndex(centers, tips[j]);
            members[ci].Add(tips[j]);
        }
        for (int i = 0; i < centers.Count; i++)
        {
            var m = members[i];
            if (m.Count == 0) continue;
            var c = new Vec3(m.Average(p => p.X), m.Average(p => p.Y), m.Average(p => p.Z));
            var d = m.Select(p => p.DistanceTo(c)).OrderBy(x => x).ToList();
            double r = d[(int)Math.Min(d.Count - 1, d.Count * 0.72)] + _spec.ClumpPad * 0.85;
            double irr = _spec.Irregularity;
            r = Math.Max(r, _spec.ClumpPad * 1.1) * rng.Range(0.85, 1.12) * (1 + irr * rng.Range(-0.3, 0.35));
            // foliage never sinks into the ground: low masses are lifted, which also reveals the stems
            if (c.Y < r * 1.05) c = c with { Y = r * 1.05 };
            OrganicFoliageForm? form = null;
            if (_spec.OrganicFoliage)
            {
                var formRng = rng.Fork("organic-mass").Fork(i);
                // A hierarchy of large support groups and smaller peripheral groups. The parent RNG
                // and branch skeleton are untouched, including when switching the form off for comparison.
                double relative = m.Count / Math.Max(1.0, (double)tips.Count / centers.Count);
                r *= Math.Clamp(Math.Pow(relative, 0.20), 0.73, 1.23) * formRng.Range(0.88, 1.12);
                form = OrganicFoliageForm.Fit(m, c, r, _spec.Shape, _spec.MassStretch, irr, formRng);
            }
            _masses.Add(new Mass(c, r, form));
        }

        // airy crowns: drop some masses (rather the inner ones, which would be hidden anyway) and shrink the rest
        double full = _spec.Fullness;
        if (Math.Abs(full - 1) > 1e-3 && _masses.Count > 3)
        {
            var mid = new Vec3(_masses.Average(m => m.Center.X), _masses.Average(m => m.Center.Y), _masses.Average(m => m.Center.Z));
            double far = _masses.Max(m => m.Center.DistanceTo(mid)) + 1e-6;
            double drop = Math.Max(0, 1 - full) * 0.75;
            var kept = new List<Mass>();
            foreach (var m in _masses)
            {
                double inner = 1 - m.Center.DistanceTo(mid) / far;
                if (rng.Chance(drop * (0.6 + 0.8 * inner))) continue;
                kept.Add(m with { Radius = m.Radius * Math.Clamp(0.72 + 0.28 * full, 0.6, 1.18) });
            }
            if (kept.Count >= 3)
            {
                _masses.Clear();
                _masses.AddRange(kept);
            }
        }
    }

    // ------------------------------------------------------------------ growth

    /// <inheritdoc/>
    public override bool SupportsGrowth => true;

    /// <summary>Distance along the skeleton from the root: the growth front advances along it.</summary>
    private void ComputeGrowthOrder()
    {
        int n = _p.Count;
        _pathDist = new double[n];
        for (int i = 0; i < n; i++) // parents always precede their children
            _pathDist[i] = _parent[i] < 0 ? 0 : _pathDist[_parent[i]] + _p[i].DistanceTo(_p[_parent[i]]);
        _maxPath = Math.Max(1, _pathDist.Max());
        _massDist = new double[_masses.Count];
        for (int mi = 0; mi < _masses.Count; mi++)
        {
            WorkCancellation.Check();
            double best = double.MaxValue;
            int bi = 0;
            for (int i = 0; i < n; i++)
            {
                double d = _p[i].DistanceSquaredTo(_masses[mi].Center);
                if (d < best) { best = d; bi = i; }
            }
            _massDist[mi] = _pathDist[bi];
        }
    }

    /// <summary>Growth snapshot used to warp the adult skeleton and evaluate reached branches.</summary>
    /// <param name="Radius">Branch radius at each skeleton node for this growth stage.</param>
    /// <param name="Front">Maximum path distance reached by growth along the branch skeleton.</param>
    /// <param name="Scale">Overall size of the young plant relative to the adult (the whole skeleton is scaled around the base).</param>
    /// <param name="Bole">Factor applied to the clear trunk below the crown (young trees branch lower).</param>
    /// <param name="BoleY">Height of the crown base in local coordinates.</param>
    private sealed record GrowthState(double[] Radius, double Front, double Scale, double Bole = 1, double BoleY = 0);

    /// <summary>Juvenile form: the clear bole is shortened and everything above it moves down.</summary>
    /// <param name="p">Adult skeleton position.</param>
    /// <param name="st">Current growth state.</param>
    /// <returns>Warped local point.</returns>
    private static Vec3 Warp(Vec3 p, GrowthState st)
    {
        if (st.Bole >= 0.999 || st.BoleY <= 0) return p;
        double y = p.Y <= st.BoleY ? p.Y * st.Bole : p.Y - st.BoleY * (1 - st.Bole);
        return p with { Y = y };
    }

    /// <summary>Local skeleton point to world at a growth stage.</summary>
    /// <param name="local">Adult local position.</param>
    /// <param name="st">Growth state.</param>
    /// <returns>World-space position at the current stage.</returns>
    private Vec3 G(Vec3 local, GrowthState st) => ToWorld(Warp(local, st) * st.Scale);

    /// <summary>
    /// Skeleton at growth stage g: only the nodes reached by the growth front are kept and the pipe model is
    /// recomputed on that young skeleton, so thin young twigs are not drawn with adult thickness.
    /// </summary>
    /// <param name="g">Growth fraction.</param>
    /// <returns>Growth state for rendering the requested age.</returns>
    private GrowthState Grown(double g)
    {
        if (g >= 0.999) return new GrowthState(_radius, double.MaxValue, 1);
        var s = _spec;
        int n = _p.Count;
        // young trees already carry a small crown: the front advances quickly at first
        double bole = 0.3 + 0.7 * g;
        double boleY = Math.Max(0, s.Height * s.CrownBase * 0.9);
        var probe = new GrowthState([], 0, 1, bole, boleY);
        double front = Adj(_maxPath, probe) * Math.Pow(Math.Clamp(g, 0.02, 1), 0.55);
        var rv = new double[n];
        const double tip = 0.1;
        for (int i = n - 1; i >= 0; i--)
        {
            if (Adj(_pathDist[i], probe) > front) continue;
            double sum = 0;
            foreach (int c in _children[i])
                if (Adj(_pathDist[c], probe) <= front) sum += Math.Pow(rv[c], s.PipeExponent);
            rv[i] = sum > 0 ? Math.Pow(sum, 1.0 / s.PipeExponent) : tip;
        }
        double rawBase = 0;
        for (int i = 0; i < n; i++) if (_parent[i] < 0) rawBase = Math.Max(rawBase, rv[i]);
        double scale = 0.3 + 0.7 * g;
        // radii are later multiplied by the growth scale too
        double k = rawBase > 0 ? s.Height * s.BaseRadiusRatio * Math.Pow(g, 0.6) / rawBase : 1;
        double flareH = s.Height * 0.03;
        for (int i = 0; i < n; i++)
        {
            if (Adj(_pathDist[i], probe) > front) continue;
            double r = Math.Max(0.07, rv[i] * k);
            if (_p[i].Y < flareH * 4) r *= 1 + s.Flare * g * Math.Exp(-_p[i].Y / flareH);
            rv[i] = r;
        }
        return new GrowthState(rv, front, scale, bole, boleY);
    }

    /// <summary>Path distance measured on the juvenile skeleton (bole shortened).</summary>
    private static double Adj(double d, GrowthState st) =>
        st.BoleY <= 0 || st.Bole >= 0.999 ? d : d <= st.BoleY ? d * st.Bole : d - st.BoleY * (1 - st.Bole);

    /// <summary>Selects the prefix of a branch reached by the current growth front.</summary>
    /// <param name="nodes">Ordered branch node indices.</param>
    /// <param name="st">Current growth state.</param>
    /// <returns>Original list for adult growth, otherwise a new list of reached nodes.</returns>
    /// <remarks>The adult result aliases the input; callers must not mutate it as a new independent list.</remarks>
    private List<int> Visible(List<int> nodes, GrowthState st)
    {
        if (st.Front == double.MaxValue) return nodes;
        var r = new List<int>(nodes.Count);
        foreach (int i in nodes)
        {
            if (Adj(_pathDist[i], st) > st.Front) break;
            r.Add(i);
        }
        return r;
    }

    /// <summary>Foliage mass growth: it appears when the front reaches it and swells for a while.</summary>
    private double Bloom(int mi, GrowthState st)
    {
        if (st.Front == double.MaxValue) return 1;
        double f = Math.Clamp((st.Front - Adj(_massDist[mi], st)) / (0.25 * _maxPath), 0, 1);
        return Math.Pow(f, 0.6);
    }

    // ------------------------------------------------------------------ seasons

    /// <summary>Determines whether the plant should be rendered without foliage.</summary>
    /// <param name="o">Rendering options including season.</param>
    /// <returns>True for explicit leafless settings or deciduous winter.</returns>
    private bool Bare(RenderOptions o) => o.Leafless || _spec.Leafless || (o.Season == Season.Winter && !_spec.Evergreen);

    /// <summary>Seasonal size factor of a foliage mass: 0 when the mass is shed (deterministic per mass).</summary>
    private double SeasonFactor(int mi, RenderOptions o)
    {
        if (_spec.Evergreen || o.Season == Season.Summer) return 1;
        var r = _renderRng.Fork(50_000 + mi);
        return o.Season switch
        {
            Season.Autumn => r.Chance(0.42) ? 0 : r.Range(0.75, 0.95),
            Season.Spring => r.Chance(0.12) ? 0 : r.Range(0.85, 0.97),
            _ => 1,
        };
    }

    /// <summary>Finds the nearest cluster centre to a point.</summary>
    /// <param name="centers">Nonempty cluster centres.</param>
    /// <param name="p">Local point.</param>
    /// <returns>Index of the closest centre.</returns>
    private static int NearestIndex(List<Vec3> centers, Vec3 p)
    {
        int best = 0;
        double bd = double.MaxValue;
        for (int i = 0; i < centers.Count; i++)
        {
            double d = centers[i].DistanceSquaredTo(p);
            if (d < bd) { bd = d; best = i; }
        }
        return best;
    }

    /// <summary>Clusters branch-tip positions using iterative nearest-centre assignment.</summary>
    /// <param name="pts">Input branch-tip positions.</param>
    /// <param name="k">Requested cluster count.</param>
    /// <param name="rng">Deterministic initialization stream.</param>
    /// <returns>Cluster centres in local coordinates.</returns>
    private static List<Vec3> KMeans(List<Vec3> pts, int k, Rng rng)
    {
        var centers = new List<Vec3> { pts[rng.Int(pts.Count)] };
        var d2 = new double[pts.Count];
        while (centers.Count < k)
        {
            double total = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                d2[i] = pts[i].DistanceSquaredTo(centers[NearestIndex(centers, pts[i])]);
                total += d2[i];
            }
            double r = rng.Next() * total;
            int pick = pts.Count - 1;
            for (int i = 0; i < pts.Count; i++) { r -= d2[i]; if (r <= 0) { pick = i; break; } }
            centers.Add(pts[pick]);
        }
        for (int it = 0; it < 10; it++)
        {
            WorkCancellation.Check();
            var sum = new Vec3[k];
            var cnt = new int[k];
            foreach (var p in pts) { int c = NearestIndex(centers, p); sum[c] += p; cnt[c]++; }
            for (int c = 0; c < k; c++) if (cnt[c] > 0) centers[c] = sum[c] / cnt[c];
        }
        return centers;
    }

    // ------------------------------------------------------------------ rendering

    /// <summary>Prepares the same anchored 3D wood axis for projection and approximate shadow proxies.</summary>
    /// <param name="chain">Actual skeleton chain, including its shared first node for a lateral branch.</param>
    /// <param name="nodes">Growth-visible prefix of the chain.</param>
    /// <param name="state">Current growth state.</param>
    /// <returns>World-space axis and growth-scaled radii; no mutation of the skeleton.</returns>
    private (List<Vec3> Points, List<double> Radii) PrepareJunctionAxis(Chain chain, List<int> nodes, GrowthState state)
    {
        var points = nodes.Select(i => G(_p[i], state)).ToList();
        var radii = nodes.Select(i => state.Radius[i] * state.Scale).ToList();
        var anchors = new HashSet<int>();
        for (int i = 1; i < nodes.Count - 1; i++)
            if (_children[nodes[i]].Count > 1) anchors.Add(i);
        double parentRadius = 0;
        if (chain.Parent >= 0 && nodes.Count > 1)
        {
            parentRadius = radii[0]; radii[0] = radii[1];
        }
        if (nodes.Count > 1 && (_children[nodes[^1]].Count == 0 || nodes.Count < chain.Nodes.Count)) radii[^1] *= .5;
        return BranchJunctions.Prepare(points, radii, anchors, parentRadius);
    }

    /// <summary>Coarsens the prepared axis into bounded-cost shadow segments with effective radii.</summary>
    /// <param name="chain">Skeleton chain.</param>
    /// <param name="nodes">Growth-visible node prefix.</param>
    /// <param name="state">Growth-adjusted dimensions.</param>
    /// <returns>World endpoints, endpoint radii and maximum sampled radius for each approximate segment.</returns>
    private IEnumerable<(Vec3 A, Vec3 B, double Ra, double Rb, double MaxRadius)> JunctionShadowSegments(Chain chain, List<int> nodes, GrowthState state)
    {
        var (pts, radii) = PrepareJunctionAxis(chain, nodes, state);
        for (int i = 0; i + 1 < pts.Count; i += 4)
        {
            WorkCancellation.Check();
            int j = Math.Min(i + 4, pts.Count - 1);
            if (pts[i].DistanceTo(pts[j]) < 1e-9) continue;
            double max = radii[i];
            for (int k = i + 1; k <= j; k++) max = Math.Max(max, radii[k]);
            yield return (pts[i], pts[j], radii[i], radii[j], max);
        }
    }

    /// <summary>Registers the plant&#x27;s growth-adjusted shadow casters.</summary>
    /// <param name="casters">Destination shadow registry.</param>
    /// <param name="options">Render options including growth and season.</param>
    public override void EmitCasters(ShadowCasters casters, RenderOptions options)
    {
        var state = Grown(options.Growth);
        double gs = state.Scale;
        if (!Bare(options))
            for (int mi = 0; mi < _masses.Count; mi++)
            {
                WorkCancellation.Check();
                double bloom = Bloom(mi, state) * SeasonFactor(mi, options);
                if (bloom > 0.02) casters.AddSphere(MassCenter(_masses[mi], state, bloom), _masses[mi].Radius * (_masses[mi].Form?.ShadowScale ?? 1) * 0.85 * bloom * gs, 0.5, this, mi);
            }
        for (int ci = 0; ci < _chains.Count; ci++)
        {
            WorkCancellation.Check();
            var nodes = Visible(_chains[ci].Nodes, state);
            if (_spec.SmoothJunctions)
            {
                foreach (var segment in JunctionShadowSegments(_chains[ci], nodes, state))
                    if (segment.MaxRadius >= .5 * gs)
                        casters.AddCapsule(segment.A, segment.B, segment.MaxRadius, 1.0, this, ChainOwner(ci));
                continue;
            }
            for (int i = 2; i < nodes.Count; i += 2)
            {
                int a = nodes[i - 2], b = nodes[i];
                if (state.Radius[a] < 0.5) break;
                casters.AddCapsule(G(_p[a], state), G(_p[b], state), state.Radius[a] * gs, 1.0, this, ChainOwner(ci));
            }
        }
    }

    private const int ChainOwnerBase = 1_000_000;
    /// <summary>Maps a branch chain to its shadow-owner namespace.</summary>
    /// <param name="ci">Zero-based chain index.</param>
    /// <returns>Chain-specific identifier offset from foliage identifiers.</returns>
    private static int ChainOwner(int ci) => ChainOwnerBase + ci;

    /// <summary>Computes a foliage centre at the current growth stage, lifting organic masses above the ground.</summary>
    /// <param name="m">Adult foliage mass.</param>
    /// <param name="state">Growth state.</param>
    /// <param name="bloom">Relative swelling of the mass at this stage.</param>
    /// <returns>World-space centre of the mass.</returns>
    private Vec3 MassCenter(Mass m, GrowthState state, double bloom)
    {
        var c = G(m.Center, state);
        if (m.Form is null) return c;
        double r = m.Radius * bloom * state.Scale;
        return c with { Y = Math.Max(Position.Y + r * m.Form.VerticalExtent, c.Y - r * _spec.MassDrop) };
    }

    /// <summary>Radius of an inscribed circle, so the dark crown core never spills outside an organic mass.</summary>
    /// <param name="center">Interior mass centre.</param>
    /// <param name="poly">Projected mass polygon.</param>
    /// <returns>Distance to the nearest edge in drawing units.</returns>
    private static double InscribedRadius(Vec2 center, Polygon poly)
    {
        double r = double.PositiveInfinity;
        for (int i = 0; i < poly.Count; i++)
        {
            var a = poly.Points[i]; var b = poly.Points[(i + 1) % poly.Count];
            var d = b - a;
            double t = d.LengthSquared < 1e-20 ? 0 : Math.Clamp((center - a).Dot(d) / d.LengthSquared, 0, 1);
            r = Math.Min(r, center.DistanceTo(a + d * t));
        }
        return r;
    }

    /// <summary>Centre and radius of the whole crown, used for the "depth inside the foliage" darkening.</summary>
    /// <param name="state">Growth state.</param>
    /// <returns>World centre and approximate radius at this stage.</returns>
    private (Vec3 center, double radius) Crown(GrowthState state)
    {
        double gs = state.Scale;
        if (_masses.Count == 0) return (G(new Vec3(0, _height * 0.6, 0), state), Math.Max(1, _footprint * gs));
        var c = new Vec3(_masses.Average(m => m.Center.X), _masses.Average(m => m.Center.Y), _masses.Average(m => m.Center.Z));
        double r = _masses.Max(m => m.Center.DistanceTo(c) + m.Radius);
        return (G(c, state), Math.Max(1, r * gs));
    }

    /// <inheritdoc/>
    internal override List<Stroke> PlanBranches(RenderContext ctx)
    {
        var state = Grown(ctx.Options.Growth);
        var result = new List<Stroke>();
        double largest = state.Radius.DefaultIfEmpty(0).Max();
        double threshold = Math.Max(0.10, largest * 0.12);
        foreach (var chain in _chains)
        {
            WorkCancellation.Check();
            var nodes = Visible(chain.Nodes, state);
            if (nodes.Count < 2 || nodes.Max(i => state.Radius[i]) < threshold) continue;
            var pts = nodes.Select(i => ctx.Project(G(_p[i], state))).ToList();
            if (PolyOps.Length(pts) > 0.05) result.Add(new Stroke(pts, StrokeKind.Detail));
        }
        return result;
    }

    /// <summary>Projects wood and foliage, emitting depth items and resolving the foliage outline.</summary>
    /// <param name="ctx">Rendering context.</param>
    /// <param name="items">Destination list of depth items.</param>
    public override void Emit(RenderContext ctx, List<DepthItem> items)
    {
        var opt = ctx.Options;
        var cam = ctx.Camera;
        var toLight = ctx.ToLight;
        int n = _p.Count;
        var state = Grown(opt.Growth);
        double gs = state.Scale;
        var world = new Vec3[n];
        var sp = new Vec2[n];
        var dep = new double[n];
        for (int i = 0; i < n; i++)
        {
            world[i] = G(_p[i], state);
            sp[i] = ctx.Project(world[i]);
            dep[i] = ctx.Depth(world[i]);
        }

        var chainItems = new DepthItem[_chains.Count];
        var chainPoly = new Polygon?[_chains.Count];
        var chainBase = new Polygon?[_chains.Count];
        var jointAxes = new List<Vec3>?[_chains.Count];
        var jointLeft = new List<Vec2>?[_chains.Count];
        var jointRight = new List<Vec2>?[_chains.Count];
        const double twigHalfWidth = 0.2;
        var radius = gs == 1 ? state.Radius : state.Radius.Select(r => r * gs).ToArray();

        for (int ci = 0; ci < _chains.Count; ci++)
        {
            WorkCancellation.Check();
            var ch = _chains[ci];
            var nodes = Visible(ch.Nodes, state);
            if (nodes.Count < 2) continue;
            var dec = new List<int>();
            for (int i = 0; i < nodes.Count; i += 2) dec.Add(nodes[i]);
            if (dec[^1] != nodes[^1]) dec.Add(nodes[^1]);
            var rawPts = dec.Select(i => sp[i]).ToList();
            var rawRad = dec.Select(i => radius[i]).ToList();
            if (ch.Parent >= 0 && nodes.Count > 1) rawRad[0] = radius[nodes[1]];
            if (_children[nodes[^1]].Count == 0 || nodes.Count < ch.Nodes.Count) rawRad[^1] *= 0.5;
            List<Vec2> pts; List<double> rad; List<Vec3> w3;
            if (_spec.SmoothJunctions)
            {
                (w3, rad) = PrepareJunctionAxis(ch, nodes, state);
                pts = w3.Select(ctx.Project).ToList();
                jointAxes[ci] = w3;
            }
            else
            {
                (pts, rad) = PolyOps.Chaikin(rawPts, rawRad, 2);
                w3 = PolyOps.Chaikin(dec.Select(i => world[i]).ToList(), 2);
            }
            ctx.Diagnostics?.Axis("chain/" + ci, ch.Parent < 0 ? null : "chain/" + ch.Parent, w3, rad, Position, 1);

            double depth = nodes.Average(i => dep[i]);
            var item = new DepthItem(depth);
            chainItems[ci] = item;
            items.Add(item);

            double maxR = rad.Max();
            if (maxR < twigHalfWidth || pts.Count < 2)
            {
                item.Add(pts, StrokeKind.Detail);
                continue;
            }

            var (left, right) = PolyOps.Tube(pts, rad);
            if (_spec.SmoothJunctions) { jointLeft[ci] = left; jointRight[ci] = right; }
            var polyPts = new List<Vec2>(left);
            for (int i = right.Count - 1; i >= 0; i--) polyPts.Add(right[i]);
            var poly = new Polygon(polyPts);
            chainPoly[ci] = poly;
            item.Occluders.Add(poly);
            item.Add(left, StrokeKind.Outline);
            item.Add(right, StrokeKind.Outline);
            if (rad[^1] > 0.12)
            {
                var t = (pts[^1] - pts[^2]).Normalized();
                item.Add(PolyOps.Quadratic(left[^1], pts[^1] + t * rad[^1] * 1.6, right[^1], 5), StrokeKind.Outline);
            }

            // base polygon used to merge the joint with the parent branch
            if (ch.Parent >= 0)
            {
                double parentR = radius[nodes[0]];
                double limit = Math.Max(2.0, parentR * 2.5);
                double acc = 0;
                int kEnd = 1;
                for (; kEnd < pts.Count - 1; kEnd++)
                {
                    acc += _spec.SmoothJunctions ? w3[kEnd].DistanceTo(w3[kEnd - 1]) : pts[kEnd].DistanceTo(pts[kEnd - 1]);
                    if (acc > limit) break;
                }
                var bp = new List<Vec2>();
                for (int i = 0; i <= kEnd; i++) bp.Add(left[i]);
                for (int i = kEnd; i >= 0; i--) bp.Add(right[i]);
                chainBase[ci] = new Polygon(bp);
            }

            if (opt.Shading && maxR > 0.45)
            {
                int owner = ChainOwner(ci);
                // cylinder shading: rebuild the surface normal from the lateral position across the tube
                double Tone(Vec2 p)
                {
                    int i = PolyOps.NearestIndex(pts, p);
                    var nrm = (left[i] - pts[i]) / Math.Max(rad[i], 1e-9);
                    double s = Math.Clamp((p - pts[i]).Dot(nrm) / Math.Max(rad[i], 1e-9), -1, 1);
                    var normal = ctx.Unproject(nrm) * s + cam.Toward * Math.Sqrt(1 - s * s);
                    double diffuse = Math.Max(0, normal.Dot(toLight));
                    double shadow = ctx.ShadowAt(w3[i], this, owner);
                    return Math.Clamp(0.85 * (1 - diffuse) + 0.45 * shadow - 0.12, 0, 1);
                }
                var axisDir = pts[^1] - pts[0];
                Shading.Hatch(ctx, item, poly, Tone, 0.85, opt.Hatch == HatchStyle.Dashed ? Math.Atan2(axisDir.Y, axisDir.X) : _spec.HatchAngle + Math.PI / 2,
                    (uint)ci * 31 + 3, keepAngle: true, engravingAngle: axisDir.Length > 1e-8 ? Math.Atan2(axisDir.Y, axisDir.X) : null);

                // a few bark marks along the limb
                if (maxR > 0.9)
                {
                    var line = new List<Vec2>(pts.Count);
                    for (int i = 0; i < pts.Count; i++)
                    {
                        var nrm = (left[i] - pts[i]) / Math.Max(rad[i], 1e-9);
                        line.Add(pts[i] - nrm * (rad[i] * 0.4));
                    }
                    double off = ci * 13.7;
                    foreach (var piece in Clip.ByPredicate(PolyOps.Resample(line, 0.5), p => _noise.Noise(p.X * 0.25 + off, p.Y * 0.25) > 0.56))
                        item.Add(piece, StrokeKind.Detail);
                }
            }
        }

        // merge joints: child strokes inside the parent and parent strokes inside the child's base disappear
        for (int ci = 0; ci < _chains.Count; ci++)
        {
            WorkCancellation.Check();
            int pc = _chains[ci].Parent;
            if (pc < 0 || chainItems[ci] is null || chainItems[pc] is null) continue;
            if (chainPoly[pc] is { } pp)
            {
                if (_spec.SmoothJunctions && jointAxes[pc] is { } axis && jointLeft[pc] is { } l && jointRight[pc] is { } r)
                {
                    int joint = _chains[ci].Nodes[0];
                    var (first, last) = BranchJunctions.LocalWindow(axis, world[joint], Math.Max(2.0, radius[joint] * 2.5));
                    var patch = new Polygon(l.Skip(first).Take(last-first+1).Concat(r.Skip(first).Take(last-first+1).Reverse()));
                    if (Math.Abs(patch.SignedArea()) > 1e-10) chainItems[ci].OccludeOwn(patch);
                }
                else chainItems[ci].OccludeOwn(pp);
            }
            if (chainBase[ci] is { } bp && chainPoly[pc] is not null &&
                (!_spec.SmoothJunctions || Math.Abs(bp.SignedArea()) > 1e-10)) chainItems[pc].OccludeOwn(bp);
        }

        // plan of a tree: the small centre cross of the STANDARD plates marks the trunk
        if (cam.Kind == ViewKind.Plan && opt.PlanStyle == PlanStyle.Inherit && _spec.Roots == 1 && _spec.CrownBase > 0)
        {
            var c0 = ctx.Project(ToWorld(Vec3.Zero));
            double k = Math.Max(0.8, _height * 0.012);
            var cross = new DepthItem(ctx.Depth(ToWorld(Vec3.Zero)) + _height * 3);
            cross.Add([c0 + new Vec2(-k, 0), c0 + new Vec2(k, 0)], StrokeKind.Detail);
            cross.Add([c0 + new Vec2(0, -k), c0 + new Vec2(0, k)], StrokeKind.Detail);
            items.Add(cross);
        }

        if (Bare(opt)) return;
        EmitMasses(ctx, items, state);
    }

    /// <summary>Emits the projected foliage, detail marks, shading and flowers for visible masses.</summary>
    /// <param name="ctx">Rendering context.</param>
    /// <param name="items">Destination list of depth items.</param>
    /// <param name="state">Growth state.</param>
    private void EmitMasses(RenderContext ctx, List<DepthItem> items, GrowthState state)
    {
        double front = state.Front, gs = state.Scale;
        var opt = ctx.Options;
        var s = _spec;
        var cam = ctx.Camera;
        var light = ctx.TowardLight;
        var toLight = ctx.ToLight;
        var (crownC, crownR) = Crown(state);
        var up = cam.ProjectDirection(Vec3.UnitY);
        var shapes = new List<(Vec2 c, double r)>();
        bool plan = cam.Kind == ViewKind.Plan;
        double minY = _masses.Count > 0 ? _masses.Min(m => m.Center.Y) : 0;
        double spanY = _masses.Count > 0 ? Math.Max(1, _masses.Max(m => m.Center.Y) - minY) : 1;

        var season = _spec.Evergreen ? Season.Summer : opt.Season;
        double seasonBias = season switch { Season.Spring => -0.08, Season.Autumn => -0.05, _ => 0 };
        var markKind = season == Season.Autumn && s.Mark != LeafMark.None ? LeafMark.Leaf : s.Mark;
        double flowers = s.Flowers > 0 ? s.Flowers : season == Season.Spring ? 0.6 : 0;
        bool drafting = opt.Hatch == HatchStyle.Dashed;

        for (int mi = 0; mi < _masses.Count; mi++)
        {
            WorkCancellation.Check();
            var m = _masses[mi];
            double bloom = Bloom(mi, state) * SeasonFactor(mi, opt);
            if (bloom <= 0.02) continue;
            var rng = _renderRng.Fork(mi);
            var c3 = MassCenter(m, state, bloom);
            var c = ctx.Project(c3);
            // in plan the masses are spread over the crown disc with gaps, so branches and ground show between them
            double r = m.Radius * bloom * gs * (plan && m.Form is null ? 0.84 : 1);
            // in plan, depth is rebuilt from the height: the lower a mass, the darker it reads
            double height01 = (m.Center.Y - minY) / spanY;
            double lowness = plan ? 1 - height01 : 0;
            // STANDARD drawings: the lower masses, under the crown, are darker than the top ones
            double underCrown = plan ? 0 : Math.Clamp(0.55 - height01, 0, 0.55);
            double lobing = s.Edge == LeafEdge.Tufted ? 0.55 + 0.45 * s.Irregularity : 0.15 + 0.85 * s.Irregularity;
            var projection = m.Form?.Project(cam, Yaw);
            var outline = projection is null
                ? Shapes.LeafyOutline(c, r, s.LeafSize, s.Edge, s.EdgeIrregularity, rng, _noise, lobing)
                : projection.Outline(c, r, s.LeafSize, s.Edge, Math.Clamp(s.EdgeIrregularity + 0.65 * s.Irregularity, 0, 1), rng, _noise);
            double stretch = s.MassStretch == 1 ? 1 : s.MassStretch * rng.Range(0.85, 1.15);
            if (projection is null && (stretch != 1 || s.MassDrop != 0))
            {
                // stretch along the projected vertical (no effect in plan, where the vertical is the view axis)
                for (int i = 0; i < outline.Count; i++)
                {
                    var d = outline[i] - c;
                    double along = d.Dot(up);
                    var p = outline[i] + up * (along * (stretch - 1));
                    if (stretch > 1 && along < 0) p -= up * (-along * 0.35);
                    outline[i] = p - up * (r * s.MassDrop);
                }
                c -= up * (r * s.MassDrop);
            }
            var poly = new Polygon(outline);
            shapes.Add((c, projection is null ? r * Math.Min(1, stretch) : InscribedRadius(c, poly))); // flat pads (pines) must not leak their core into the sky
            var item = new DepthItem(ctx.Depth(c3) + r * 0.55);
            item.Occluders.Add(poly);

            // light on the visible hemisphere of the mass + shadows cast by the rest of the scene
            double vScale = Math.Max(0.3, stretch);
            if (opt.LocalSurfaceDepth)
            {
                // Match the projected frame of the existing tone sampler, but use an analytically clippable parabolic cap.
                Vec2 Unit(Vec2 d)
                {
                    if (projection is not null) return projection.ToUnit(d / r);
                    double along = d.Dot(up);
                    if (up.Length > 0.1) d -= up * (along * (1 - 1 / vScale));
                    return d / r;
                }
                item.SurfaceDepth = new SurfaceDepthProfile(c, Unit(new Vec2(1,0)), Unit(new Vec2(0,1)),
                    ctx.Depth(c3), r * (m.Form?.ShadowScale ?? 1));
            }
            int massIndex = mi; // deferred outline classification must retain this mass index
            // Keep the new surface treatment exclusive to Enhanced in the inherited classical engraving style.
            bool analyticEngraving = m.Form?.AnalyticFamily is not null &&
                opt.DrawingStyle == DrawingStyle.ArchitecturalEngraving && opt.PlanStyle == PlanStyle.Inherit;
            double Tone(Vec2 p)
            {
                if (analyticEngraving && projection is not null && r > 1e-9 &&
                    projection.TryFringeSurface((p-c)/r,out var hit,out var hitNormal))
                {
                    var physical = c3+hit*r;
                    return DrawingStyles.EngravingTone(Math.Max(0,hitNormal.Dot(toLight)),
                        ctx.ShadowAt(physical,this,massIndex),ctx.ContactAt(physical,this,massIndex));
                }
                var d = p - c;
                if (projection is not null) d = projection.ToUnit(d / r);
                else
                {
                    double along = d.Dot(up);
                    if (up.Length > 0.1) d -= up * (along * (1 - 1 / vScale));
                    d /= r;
                }
                double l = d.Length;
                if (l > 0.999) d *= 0.999 / l;
                double z = Math.Sqrt(Math.Max(0, 1 - d.LengthSquared));
                // Approximate the ellipsoidal normal in the projected frame; preserve legacy shading for other families.
                var normal = projection is null ? ctx.Unproject(d) + cam.Toward * z
                    : (ctx.Unproject(projection.ToUnit(d)) + cam.Toward * (z / m.Form!.ShadowScale)).Normalized();
                var surface = projection is null ? c3 + normal * r
                    : c3 + ctx.Unproject(p - c) + cam.Toward * (z * r * m.Form!.ShadowScale);
                double diffuse = Math.Max(0, normal.Dot(toLight));
                double shadow = ctx.ShadowAt(surface, this, massIndex);
                if (opt.DrawingStyle == DrawingStyle.OrganicSketch)
                    return DrawingStyles.OrganicTone(Math.Max(0, normal.Normalized().Dot(toLight)), shadow,
                        ctx.ContactAt(surface, this, massIndex));
                if (opt.DrawingStyle is DrawingStyle.ArchitecturalEngraving or DrawingStyle.FacetedSketch)
                    return DrawingStyles.EngravingTone(Math.Max(0, normal.Normalized().Dot(toLight)), shadow,
                        ctx.ContactAt(surface, this, massIndex));
                double inner = Math.Clamp(1 - surface.DistanceTo(crownC) / crownR, 0, 1);
                if (drafting)
                    return Math.Clamp(1.15 * (1 - diffuse) + 0.55 * shadow + 0.3 * inner + 0.55 * lowness + 0.45 * underCrown - 0.3 + seasonBias, 0, 1);
                return Math.Clamp(0.9 * Math.Pow(1 - diffuse, 1.4) + 0.5 * shadow + 0.25 * inner + 0.55 * lowness - 0.22 + seasonBias, 0, 1);
            }

            // outline, left open on the bright side facing the light
            Func<Vec2, double>? toneFn = opt.Shading ? Tone : null;
            FoliageVolume? volume = DrawingStyles.GroupsFoliage(opt.DrawingStyle) && m.Form is not null
                ? new FoliageVolume(c3, m.Radius * bloom * gs * m.Form.ShadowScale) : null;
            ctx.Diagnostics?.Mass(item, poly, c3, volume?.Radius, Position, 1);
            FoliageOutlines.Add(item, poly, opt, c, light, opt.LostEdges, toneFn, _noise,
                0.35 / Math.Max(0.5, s.LeafSize), s.LeafSize * 0.6, volume);

            // Legacy interior arcs: suggest the lit edge of one or two front sublobes.
            if (projection is not null && r > s.LeafSize * 2.2 && opt.TextureDensity > 0)
            {
                foreach (var detail in projection.Details(c, r, light, rng.Fork("organic-details"), s.LeafSize))
                {
                    var visible = opt.Shading ? Clip.ByPredicate(detail, q => Tone(q) < 0.78) : [detail];
                    foreach (var piece in visible) item.AddRange(Clip.Inside(piece, poly), StrokeKind.Detail);
                }
            }
            else if (projection is null && s.Edge == LeafEdge.Tufted && r > s.LeafSize * 2.2)
            {
                int inner = rng.Chance(0.35 + 0.4 * s.Irregularity) ? 2 : 1;
                for (int k = 0; k < inner; k++)
                {
                    var away = -light;
                    double ang = Math.Atan2(away.Y, away.X) + rng.Range(-1.1, 1.1);
                    double rr = r * rng.Range(0.38, 0.55);
                    var oc = c + Vec2.FromAngle(ang, r - rr * rng.Range(0.75, 1.05));
                    // Arc facing the light: the visible border of the front sublobe.
                    double a0 = Math.Atan2(light.Y, light.X);
                    var arc = new List<Vec2>();
                    double span = rng.Range(1.1, 1.7);
                    double step = s.LeafSize * 0.55 / rr;
                    for (double a = a0 - span; a <= a0 + span; a += step * rng.Range(0.8, 1.2))
                        arc.Add(oc + Vec2.FromAngle(a, rr));
                    if (arc.Count < 3) continue;
                    var tufts = new List<Vec2>();
                    for (int i = 0; i + 1 < arc.Count; i++)
                    {
                        var a = arc[i]; var b = arc[i + 1];
                        var nrm = (b - a).Perp.Normalized();
                        if (nrm.Dot(Vec2.Lerp(a, b, 0.5) - oc) < 0) nrm = -nrm;
                        var q = PolyOps.Quadratic(a, Vec2.Lerp(a, b, 0.5) + nrm * ((b - a).Length * rng.Range(0.8, 1.1)), b, 5);
                        tufts.AddRange(i == 0 ? q : q.Skip(1));
                    }
                    var visible = opt.Shading ? Clip.ByPredicate(tufts, q => Tone(q) < 0.78) : [tufts];
                    foreach (var piece in visible)
                        item.AddRange(Clip.Inside(piece, poly), StrokeKind.Detail);
                }
            }

            double? coherentAngle = analyticEngraving ? MaterialEngravingHatch.CoherentAngle(
                EngravingHatch.PrincipalAngle(poly,opt.HatchAngle),opt.HatchAngle) : null;
            Shading.Hatch(ctx, item, poly, Tone, 1, s.HatchAngle, (uint)mi * 7 + 1,
                engravingAngle: coherentAngle, facetSurface: true);

            double density = s.FoliageDensity * opt.TextureDensity * season switch { Season.Spring => 0.6, Season.Autumn => 1.3, _ => 1.0 };
            if (density > 0 && markKind != LeafMark.None)
            {
                double step = s.LeafSize * (markKind == LeafMark.Squiggle ? 0.95 : 1.15);
                var b = poly.Bounds;
                for (double y = b.MinY; y <= b.MaxY; y += step)
                for (double x = b.MinX; x <= b.MaxX; x += step)
                {
                    var p = new Vec2(x + rng.Range(-0.45, 0.45) * step, y + rng.Range(-0.45, 0.45) * step);
                    if ((projection is null && (p - c).Length > r * 0.92 * Math.Max(1, stretch)) || !poly.Contains(p)) continue;
                    double tone = opt.Shading ? Tone(p) : Math.Clamp(0.5 - 0.65 * ((p - c) / r).Dot(light), 0, 1);
                    // marks live mostly in the half-tones: the lit side stays clean, the dark side is hatched
                    double prob = markKind == LeafMark.Squiggle
                        ? density * (tone > 0.8 ? 0.1 : 0.3 + 0.55 * Math.Sin(Math.PI * Math.Min(1, tone * 1.2)))
                        : density * (0.08 + 0.9 * Math.Sin(Math.PI * Math.Min(1, tone * 1.1)));
                    if (projection is not null)
                    {
                        // Low-frequency texture grouping: quieter patches between small leaf clusters.
                        double f = 1 / Math.Max(0.5, s.LeafSize * 2.4);
                        prob *= 0.72 + 0.55 * _noise.Noise(p.X * f + 180, p.Y * f + 180, mi * 0.73);
                    }
                    if (!rng.Chance(prob)) continue;
                    double markSize = s.LeafSize * (markKind == LeafMark.Squiggle ? 0.55 : 0.75);
                    if (projection is not null) markSize *= rng.Range(0.74, 1.18);
                    var mark = Shapes.Mark(markKind, p, markSize, light, rng);
                    if (mark is null) continue;
                    item.AddRange(Clip.Inside(mark, poly), StrokeKind.Detail);
                }
            }

            // flowers smaller than the pen would print as blots: skip them at small paper scales
            if (flowers > 0 && s.LeafSize * 0.6 > opt.HatchSpacing * 0.45)
            {
                double perMass = (r / s.LeafSize) * (r / s.LeafSize) * 0.35;
                int count = (int)Math.Round(perMass * flowers * rng.Range(0.6, 1.4));
                for (int f = 0; f < count; f++)
                {
                    var p = c + Vec2.FromAngle(rng.Range(0, Math.PI * 2), r * Math.Sqrt(rng.Next()) * 0.8);
                    if (!poly.Contains(p)) continue;
                    if (opt.Shading && Tone(p) > 0.55) continue; // flowers read on the lit side
                    var (strokes, disc) = Shapes.Flower(p, s.LeafSize * 0.6, rng);
                    item.OccludeOwn(disc);
                    item.AddRange(strokes, StrokeKind.Outline);
                }
            }
            items.Add(item);
        }

        if (season == Season.Autumn && _masses.Count > 0)
            EmitAutumnLeaves(ctx, items, state);

        // dark core of the crown: seen only through the gaps between the masses
        if (opt.Shading && shapes.Count > 2 && cam.Kind != ViewKind.Plan)
            items.Add(CrownCore(ctx, shapes, ctx.Depth(crownC) - crownR * 0.15, s.HatchAngle));
    }

    /// <summary>Autumn: a few leaves falling from the crown and a scatter of fallen leaves under it.</summary>
    /// <param name="ctx">Rendering context.</param>
    /// <param name="items">Destination depth items.</param>
    /// <param name="state">Growth state.</param>
    private void EmitAutumnLeaves(RenderContext ctx, List<DepthItem> items, GrowthState state)
    {
        var opt = ctx.Options;
        var rng = _renderRng.Fork("autumn");
        var (cc, cr) = Crown(state);
        double leaf = _spec.LeafSize * 0.7 * Math.Max(0.6, state.Scale);
        var basePos = Position;
        bool flatten = ctx.Camera.Kind == ViewKind.Elevation;
        double crownBottom = Math.Max(1, cc.Y - cr * 0.5);

        bool plan = ctx.Camera.Kind == ViewKind.Plan;
        // seen from above, leaves in the air are hardly readable: only a few
        int falling = (int)(cr * (plan ? 0.2 : 0.9) * opt.TextureDensity);
        for (int i = 0; i < falling; i++)
        {
            double a = rng.Range(0, Math.PI * 2), d = cr * 1.15 * Math.Sqrt(rng.Next());
            var w = new Vec3(cc.X + Math.Cos(a) * d, crownBottom * rng.Range(0.08, 0.9), cc.Z + Math.Sin(a) * d);
            var item = new DepthItem(ctx.Depth(w)) { Decoration = true };
            var mark = Shapes.Mark(LeafMark.Leaf, ctx.Project(w), leaf, Vec2.FromAngle(rng.Range(0, 6.28)), rng);
            if (mark is not null) item.Add(mark, StrokeKind.Detail);
            items.Add(item);
        }

        int fallen = (int)(cr * (plan ? 2.0 : 3.5) * opt.TextureDensity);
        for (int i = 0; i < fallen; i++)
        {
            double a = rng.Range(0, Math.PI * 2), d = cr * 1.25 * Math.Sqrt(rng.Next());
            var w = new Vec3(basePos.X + (cc.X - basePos.X) * 0.5 + Math.Cos(a) * d, 0, basePos.Z + (cc.Z - basePos.Z) * 0.5 + Math.Sin(a) * d);
            var p = ctx.Project(w);
            var mark = Shapes.Mark(LeafMark.Leaf, p, leaf * 0.9, Vec2.FromAngle(rng.Range(0, 6.28)), rng);
            if (mark is null) continue;
            if (flatten) mark = mark.Select(q => new Vec2(q.X, p.Y + (q.Y - p.Y) * 0.3 - leaf * 0.25)).ToList();
            var item = new DepthItem(ctx.Depth(w)) { Decoration = true };
            item.Add(mark, StrokeKind.Detail);
            items.Add(item);
        }
    }

    /// <summary>
    /// Dense cross hatching filling the union of the (shrunk) foliage masses. Being placed at the depth of the
    /// crown centre, it is hidden by the front masses and only shows in the holes, like the shaded inside of a real crown.
    /// </summary>
    /// <param name="ctx">Rendering context.</param>
    /// <param name="shapes">Projected centres and radii used for the tone field.</param>
    /// <param name="depth">Camera depth of the core.</param>
    /// <param name="angle">Hatching angle in radians.</param>
    /// <returns>Depth item containing the core shading.</returns>
    internal static DepthItem CrownCore(RenderContext ctx, List<(Vec2 c, double r)> shapes, double depth, double angle)
    {
        var item = new DepthItem(depth);
        var b = BBox.Empty;
        foreach (var (c, r) in shapes) b = b.Union(new BBox(c.X - r, c.Y - r, c.X + r, c.Y + r));
        var box = new Polygon([new Vec2(b.MinX, b.MinY), new Vec2(b.MaxX, b.MinY), new Vec2(b.MaxX, b.MaxY), new Vec2(b.MinX, b.MaxY)]);
        double Tone(Vec2 p)
        {
            double best = 0;
            foreach (var (c, r) in shapes)
            {
                double d = (p - c).Length / (r * 0.82);
                if (d < 1) best = Math.Max(best, 0.95 - 0.25 * d * d);
            }
            return best;
        }
        if (ctx.Options.Hatch == HatchStyle.Dashed)
            Shading.Hatch(ctx, item, box, Tone, 0.8, angle, 99, fillBias: 0.05);
        else
            item.AddRange(Hatching.Tone(box, Tone, ctx.Options.HatchSpacing * 0.8, angle,
                [new(0.5, 0, 0), new(0.5, 0, 0.5), new(0.75, Math.PI / 2, 0), new(0.82, Math.PI / 2, 0.5)]), StrokeKind.Hatch);
        return item;
    }

    /// <summary>Emits ground shadows using default rendering options.</summary>
    /// <param name="light">Light travel direction.</param>
    /// <param name="ground">Destination ground polygons.</param>
    public override void EmitShadows(Vec3 light, List<Polygon> ground) => EmitShadows(light, ground, new RenderOptions());

    /// <summary>Emits ground shadows for branches and foliage at the requested growth and season.</summary>
    /// <param name="light">Light travel direction.</param>
    /// <param name="ground">Destination ground polygons.</param>
    /// <param name="options">Rendering options.</param>
    public override void EmitShadows(Vec3 light, List<Polygon> ground, RenderOptions options)
    {
        var state = Grown(options.Growth);
        double gs = state.Scale;
        if (!Bare(options))
            for (int mi = 0; mi < _masses.Count; mi++)
            {
                WorkCancellation.Check();
                double bloom = Bloom(mi, state) * SeasonFactor(mi, options);
                if (bloom > 0.02) ground.Add(SphereShadow(MassCenter(_masses[mi], state, bloom), _masses[mi].Radius * (_masses[mi].Form?.ShadowScale ?? 1) * 0.95 * bloom * gs, light));
            }
        foreach (var ch in _chains)
        {
            var nodes = Visible(ch.Nodes, state);
            if (_spec.SmoothJunctions)
            {
                foreach (var segment in JunctionShadowSegments(ch, nodes, state))
                {
                    if (segment.MaxRadius < .3 * gs) continue;
                    var patch = SegmentShadow(segment.A, segment.B, segment.Ra, segment.Rb, light);
                    if (patch is not null) ground.Add(patch);
                }
                continue;
            }
            for (int i = 2; i < nodes.Count; i += 2)
            {
                int a = nodes[i - 2], b = nodes[i];
                if (state.Radius[a] < 0.3) break;
                var q = SegmentShadow(G(_p[a], state), G(_p[b], state), state.Radius[a] * gs, state.Radius[b] * gs, light);
                if (q is not null) ground.Add(q);
            }
        }
    }

    // ------------------------------------------------------------------ spatial hash

    /// <summary>Indexes skeleton nodes in cubic cells for local nearest-node queries.</summary>
    /// <param name="cell">Positive cell width in world units.</param>
    /// <remarks>Nearest searches only the 27 cells around the query; callers currently use the cell width as search radius.</remarks>
    private sealed class SpatialHash(double cell)
    {
        private readonly Dictionary<(int, int, int), List<int>> _map = [];

        /// <summary>Maps a point to its containing cell using floor division.</summary>
        /// <param name="p">Local-space point in world units.</param>
        /// <returns>Integer cell coordinates.</returns>
        private (int, int, int) Key(Vec3 p) => ((int)Math.Floor(p.X / cell), (int)Math.Floor(p.Y / cell), (int)Math.Floor(p.Z / cell));

        /// <summary>Registers a skeleton node index in the cell containing its position.</summary>
        /// <param name="index">Index into the caller-owned node list.</param>
        /// <param name="p">Local-space node position in world units.</param>
        public void Add(int index, Vec3 p)
        {
            var k = Key(p);
            if (!_map.TryGetValue(k, out var l)) _map[k] = l = [];
            l.Add(index);
        }

        /// <summary>Searches the current cell and its 26 neighbors for the closest node strictly inside the search radius.</summary>
        /// <param name="p">Query position.</param>
        /// <param name="pts">Caller-owned node positions addressed by registered indices.</param>
        /// <param name="radius">Positive search radius; use at most one cell width for completeness.</param>
        /// <param name="bestD2">Squared distance of the selected node, or radius squared when no node qualifies.</param>
        /// <returns>Closest registered index, or -1 when none qualifies.</returns>
        /// <remarks>Equal-distance candidates retain the first encountered index.</remarks>
        public int Nearest(Vec3 p, List<Vec3> pts, double radius, out double bestD2)
        {
            var (kx, ky, kz) = Key(p);
            int best = -1;
            bestD2 = radius * radius;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            for (int dz = -1; dz <= 1; dz++)
            {
                if (!_map.TryGetValue((kx + dx, ky + dy, kz + dz), out var l)) continue;
                foreach (int i in l)
                {
                    double d = pts[i].DistanceSquaredTo(p);
                    if (d < bestD2) { bestD2 = d; best = i; }
                }
            }
            return best;
        }
    }
}
