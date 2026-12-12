using ProceduralFlora.Processing;
using ProceduralFlora.Mathx;

namespace ProceduralFlora.Geometry;

/// <summary>Builds vector hatch lines, tonal patterns and shadow fills within projected polygons.</summary>
public static class Hatching
{
    /// <summary>
    /// Parallel hatch lines inside a polygon. Lines lie on a global grid (offset k*spacing from the origin),
    /// so adjacent shapes hatched with the same angle and spacing line up seamlessly.
    /// </summary>
    /// <param name="poly">Projected polygon to hatch.</param>
    /// <param name="angle">Line angle in radians in drawing coordinates.</param>
    /// <param name="spacing">Positive line spacing in drawing units.</param>
    /// <param name="phase">Offset of the global hatch grid in drawing units.</param>
    /// <returns>Clipped hatch polylines, or an empty list for invalid, unrepresentable or excessively dense input (more than 4000 grid intervals).</returns>
    public static List<List<Vec2>> Lines(Polygon poly, double angle, double spacing, double phase = 0)
    {
        var result = new List<List<Vec2>>();
        if (!double.IsFinite(spacing) || spacing <= 0 || !double.IsFinite(angle) ||
            !double.IsFinite(phase) || poly.Count < 3) return result;
        var d = Vec2.FromAngle(angle);
        var n = d.Perp;
        var b = poly.Bounds;
        Span<Vec2> corners = [new(b.MinX, b.MinY), new(b.MaxX, b.MinY), new(b.MaxX, b.MaxY), new(b.MinX, b.MaxY)];
        double nMin = double.MaxValue, nMax = double.MinValue, dMin = double.MaxValue, dMax = double.MinValue;
        foreach (var c in corners)
        {
            WorkCancellation.Check();
            double pn = c.Dot(n), pd = c.Dot(d);
            nMin = Math.Min(nMin, pn); nMax = Math.Max(nMax, pn);
            dMin = Math.Min(dMin, pd); dMax = Math.Max(dMax, pd);
        }
        if (!TryGridRange(Math.Ceiling((nMin - phase) / spacing),
                Math.Floor((nMax - phase) / spacing), 4000, out int k0, out int k1)) return result;
        for (int k = k0; k <= k1; k++)
        {
            WorkCancellation.Check();
            double o = k * spacing + phase;
            var a = n * o + d * (dMin - 1);
            var e = n * o + d * (dMax + 1);
            Clip.Split(new[] { a, e }, poly, result, null);
        }
        return result;
    }

    /// <summary>Checks an inclusive integral grid range before converting its bounds to integers.</summary>
    /// <param name="first">First grid index, already rounded to an integer.</param>
    /// <param name="last">Last grid index, already rounded to an integer.</param>
    /// <param name="maxIntervals">Maximum permitted difference between last and first.</param>
    /// <param name="start">First integer index on success; zero otherwise.</param>
    /// <param name="end">Last integer index on success; zero otherwise.</param>
    /// <returns>False for empty, nonfinite, overflowing or excessively large ranges.</returns>
    /// <remarks>The final index must be below Int32.MaxValue so an inclusive loop can increment safely.</remarks>
    internal static bool TryGridRange(double first, double last, int maxIntervals, out int start, out int end)
    {
        start = end = 0;
        if (!double.IsFinite(first) || !double.IsFinite(last) || first < int.MinValue ||
            last >= int.MaxValue || last < first || last - first > maxIntervals ||
            first != Math.Truncate(first) || last != Math.Truncate(last)) return false;
        start = (int)first; end = (int)last;
        return true;
    }

    /// <summary>One layer of tonal hatching, drawn above its darkness threshold.</summary>
    /// <param name="Threshold">Minimum darkness in the sampled tone field.</param>
    /// <param name="AngleOffset">Angular offset from the base hatch angle, in radians.</param>
    /// <param name="Phase">Fractional offset of the layer's line grid.</param>
    public readonly record struct ToneLayer(double Threshold, double AngleOffset, double Phase);

    /// <summary>
    /// Classic engraving layers: single hatch, doubled hatch (interleaved), cross hatch, doubled cross hatch.
    /// With spacing s each layer uses 2s, so two interleaved layers give s.
    /// </summary>
    public static readonly ToneLayer[] DefaultLayers =
    [
        new(0.24, 0, 0),
        new(0.5, 0, 0.5),
        new(0.74, Math.PI / 2, 0),
        new(0.9, Math.PI / 2, 0.5),
    ];

    /// <summary>
    /// A tone function (0 white .. 1 black) sampled once on a grid over a polygon, then read back by bilinear
    /// interpolation: expensive tone functions (cast shadows) are evaluated a few hundred times, not per point.
    /// </summary>
    public sealed class ToneField
    {
        private readonly double[,] _f;
        private readonly int _nx, _ny;
        private readonly double _x0, _y0;

        /// <summary>Samples an expensive tone function once on a regular grid for bilinear interpolation.</summary>
        /// <param name="poly">Projected polygon whose bounds define the sample grid.</param>
        /// <param name="tone">Tone evaluator, zero white to one black.</param>
        /// <param name="spacing">Nominal hatch spacing in drawing units.</param>
        /// <param name="maxCells">Target maximum number of cells along the larger axis, excluding padding.</param>
        public ToneField(Polygon poly, Func<Vec2, double> tone, double spacing, int maxCells = 60)
        {
            Poly = poly;
            var b = poly.Bounds;
            Cell = Math.Max(spacing * 0.75, Math.Max(b.Width, b.Height) / maxCells);
            _x0 = b.MinX - Cell;
            _y0 = b.MinY - Cell;
            _nx = (int)Math.Ceiling(b.Width / Cell) + 3;
            _ny = (int)Math.Ceiling(b.Height / Cell) + 3;
            _f = new double[_nx, _ny];
            for (int i = 0; i < _nx; i++)
            for (int j = 0; j < _ny; j++)
            {
                WorkCancellation.Check();
                double t = tone(new Vec2(_x0 + i * Cell, _y0 + j * Cell));
                _f[i, j] = t;
                Max = Math.Max(Max, t);
            }
        }

        /// <summary>Polygon whose bounds define the sampled field.</summary>
        public Polygon Poly { get; }
        /// <summary>Grid spacing in projected coordinate units.</summary>
        public double Cell { get; }
        /// <summary>Maximum sampled tone, in the range zero to one.</summary>
        public double Max { get; }
        /// <summary>Number of samples along the horizontal axis.</summary>
        public int Nx => _nx;
        /// <summary>Number of samples along the vertical axis.</summary>
        public int Ny => _ny;
        /// <summary>Returns the projected position of a grid node.</summary>
        /// <param name="i">Horizontal sample index.</param>
        /// <param name="j">Vertical sample index.</param>
        /// <returns>Node position in drawing coordinates.</returns>
        public Vec2 Node(int i, int j) => new(_x0 + i * Cell, _y0 + j * Cell);
        /// <summary>Direct access to a precomputed tone sample.</summary>
        /// <param name="i">Horizontal index, from zero to Nx minus one.</param>
        /// <param name="j">Vertical index, from zero to Ny minus one.</param>
        /// <returns>Stored tone.</returns>
        public double this[int i, int j] => _f[i, j];

        /// <summary>Interpolates tone bilinearly, clamping positions to the sampled grid.</summary>
        /// <param name="p">Projected position to evaluate.</param>
        /// <returns>Interpolated tone.</returns>
        public double Sample(Vec2 p)
        {
            double fx = Math.Clamp((p.X - _x0) / Cell, 0, _nx - 1.001);
            double fy = Math.Clamp((p.Y - _y0) / Cell, 0, _ny - 1.001);
            int ix = (int)fx, iy = (int)fy;
            double tx = fx - ix, ty = fy - iy;
            double a = _f[ix, iy] * (1 - tx) + _f[ix + 1, iy] * tx;
            double c = _f[ix, iy + 1] * (1 - tx) + _f[ix + 1, iy + 1] * tx;
            return a * (1 - ty) + c * ty;
        }
    }

    /// <summary>
    /// Tonal hatching of a polygon: <paramref name="tone"/> (0 white .. 1 black) is sampled on a coarse grid,
    /// then every layer keeps the parts of its hatch lines where the interpolated tone exceeds its threshold.
    /// This is what gives volume: lit sides stay white, terminators get single lines, cast shadows cross hatching.
    /// </summary>
    /// <param name="poly">Projected polygon to hatch.</param>
    /// <param name="tone">Tone evaluator from zero (white) to one (black).</param>
    /// <param name="spacing">Positive hatch spacing in drawing units.</param>
    /// <param name="angle">Base hatch orientation in radians.</param>
    /// <param name="layers">Threshold-ordered hatch layers; null selects defaults, empty disables the hatch.</param>
    /// <param name="minLength">Minimum retained stroke length as a multiple of spacing.</param>
    /// <returns>Hatch runs, or an empty list for invalid spacing or angle, insufficient vertices, or no layers.</returns>
    public static List<List<Vec2>> Tone(Polygon poly, Func<Vec2, double> tone, double spacing, double angle,
                                        ToneLayer[]? layers = null, double minLength = 0.5)
    {
        if (poly.Count < 3 || !double.IsFinite(spacing) || spacing <= 0 ||
            !double.IsFinite(angle) || layers is { Length: 0 }) return [];
        return Tone(new ToneField(poly, tone, spacing), spacing, angle, layers, minLength);
    }

    /// <summary>Generates layered hatch strokes from an already sampled tone field.</summary>
    /// <param name="field">Tone field and its associated clipping polygon.</param>
    /// <param name="spacing">Positive hatch spacing in drawing units.</param>
    /// <param name="angle">Base hatch orientation in radians.</param>
    /// <param name="layers">Ordered threshold layers; null selects defaults, empty disables the hatch.</param>
    /// <param name="minLength">Minimum retained length expressed as a multiple of spacing.</param>
    /// <returns>Clipped and simplified hatch runs.</returns>
    /// <remarks>Layers are assumed to be ordered by ascending threshold; iteration stops at the first threshold above the field maximum.</remarks>
    public static List<List<Vec2>> Tone(ToneField field, double spacing, double angle, ToneLayer[]? layers = null, double minLength = 0.5)
    {
        layers ??= DefaultLayers;
        var result = new List<List<Vec2>>();
        var poly = field.Poly;
        if (layers.Length == 0 || !double.IsFinite(spacing) || spacing <= 0 ||
            !double.IsFinite(angle) || field.Max < layers[0].Threshold) return result;

        // slight wobble of the threshold so that layer boundaries are not ruler-straight
        double Sample(Vec2 p) => field.Sample(p) + 0.045 * Math.Sin(p.X * 1.31 + Math.Sin(p.Y * 0.73) * 2.1);

        double step = Math.Max(0.15, field.Cell * 0.5);
        foreach (var layer in layers)
        {
            WorkCancellation.Check();
            if (field.Max < layer.Threshold) break;
            var lines = Lines(poly, angle + layer.AngleOffset, spacing * 2, layer.Phase * spacing * 2);
            foreach (var line in lines)
            {
                WorkCancellation.Check();
                var res = PolyOps.Resample(line, step);
                foreach (var piece in Clip.ByPredicate(res, p => Sample(p) > layer.Threshold))
                {
                    WorkCancellation.Check();
                    var simplified = PolyOps.Simplify(piece, 0.01);
                    if (PolyOps.Length(simplified) >= minLength * spacing) result.Add(simplified);
                }
            }
        }
        return result;
    }

    /// <summary>
    /// Dashed single-direction hatching, the technique of the STANDARD plates: parallel lines at a constant
    /// spacing are broken into dashes whose share of the line grows with the tone (light zones get a few short
    /// flecks, half-tones broken lines, shadows continuous lines). Above <paramref name="doubling"/> a second set
    /// of lines is interleaved, which takes the undersides of the masses almost to black.
    /// </summary>
    /// <param name="field">Sampled darkness field and clipping polygon.</param>
    /// <param name="spacing">Positive hatch spacing in drawing units.</param>
    /// <param name="angle">Global hatch angle in radians.</param>
    /// <param name="seed">Deterministic seed controlling breaks along hatch lines.</param>
    /// <param name="doubling">Darkness threshold for a second interleaved set.</param>
    /// <param name="floor">Minimum darkness for the first set.</param>
    /// <returns>Clipped and simplified dashed hatch runs.</returns>
    public static List<List<Vec2>> Dashed(ToneField field, double spacing, double angle, uint seed,
                                          double doubling = 0.62, double floor = 0.16)
    {
        var result = new List<List<Vec2>>();
        if (field.Max < floor) return result;
        double dash = spacing * 1.4;
        double step = Math.Max(0.12, Math.Min(field.Cell * 0.5, spacing * 0.6));
        var d = Vec2.FromAngle(angle);

        // a cheap 1D value noise along each line decides where the dashes break
        static double Hash(uint a)
        {
            a ^= a >> 16; a *= 0x7feb352d; a ^= a >> 15; a *= 0x846ca68b; a ^= a >> 16;
            return (a & 0xffffff) / (double)0x1000000;
        }
        void Pass(double phase, double lift, uint salt)
        {
            int lineIndex = 0;
            foreach (var line in Lines(field.Poly, angle, spacing, phase * spacing))
            {
                WorkCancellation.Check();
                uint ls = seed * 2654435761u + salt * 97u + (uint)(int)Math.Round(line[0].Dot(d.Perp) / spacing * 7.0) * 40503u;
                lineIndex++;
                double Threshold(Vec2 p)
                {
                    double u = p.Dot(d) / dash;
                    int k = (int)Math.Floor(u);
                    double f = u - k;
                    f = f * f * (3 - 2 * f);
                    double n = Hash(ls + (uint)k) * (1 - f) + Hash(ls + (uint)(k + 1)) * f;
                    return floor + lift + (1 - floor - lift) * n;
                }
                var res = PolyOps.Resample(line, step);
                foreach (var piece in Clip.ByPredicate(res, p => field.Sample(p) > Threshold(p)))
                    if (PolyOps.Length(piece) >= spacing * 0.35) result.Add(PolyOps.Simplify(piece, 0.01));
            }
        }
        Pass(0, 0, 1);
        if (field.Max > doubling) Pass(0.5, doubling - floor, 2);
        // deepest shadows: two more interleaved sets, the lines then almost touch
        double deep = doubling + (1 - doubling) * 0.55;
        if (field.Max > deep)
        {
            Pass(0.25, deep - floor, 3);
            Pass(0.75, deep - floor, 4);
        }
        return result;
    }

    /// <summary>
    /// Regions of a polygon where the tone exceeds <paramref name="threshold"/>, as closed polygons
    /// (marching squares on the sampled field, smoothed). Used for the optional solid shadow fills.
    /// </summary>
    /// <param name="field">Sampled darkness field and clipping polygon.</param>
    /// <param name="threshold">Darkness threshold above which the region is retained.</param>
    /// <param name="minArea">Additional minimum polygon area in squared drawing units.</param>
    /// <returns>Smoothed threshold contour polygons.</returns>
    /// <remarks>Independent rings are returned as polygons; this is not a multi-ring material representation.</remarks>
    public static List<Polygon> Regions(ToneField field, double threshold, double minArea = 0)
    {
        var result = new List<Polygon>();
        if (field.Max <= threshold) return result;
        int nx = field.Nx, ny = field.Ny;
        var poly = field.Poly;
        // signed field: positive inside the dark region, clamped to negative outside the polygon and on the border
        var v = new double[nx, ny];
        for (int i = 0; i < nx; i++)
        for (int j = 0; j < ny; j++)
        {
            WorkCancellation.Check();
            bool border = i == 0 || j == 0 || i == nx - 1 || j == ny - 1;
            v[i, j] = border || !poly.Contains(field.Node(i, j)) ? -1 : field[i, j] - threshold;
        }

        // segments between edge midpoints, keyed by integer edge ids so that loops can be chained exactly
        var next = new Dictionary<long, long>();
        var pos = new Dictionary<long, Vec2>();
        long Edge(int i, int j, int dir) => ((long)i * (ny + 1) + j) * 2 + dir; // dir 0: horizontal (i,j)-(i+1,j), 1: vertical (i,j)-(i,j+1)
        Vec2 Cross(int i0, int j0, int i1, int j1)
        {
            double a = v[i0, j0], b = v[i1, j1];
            double t = Math.Clamp(a / (a - b), 0, 1);
            return Vec2.Lerp(field.Node(i0, j0), field.Node(i1, j1), t);
        }
        void Seg(long a, Vec2 pa, long b, Vec2 pb)
        {
            next[a] = b;
            pos[a] = pa;
            pos[b] = pb;
        }
        for (int i = 0; i < nx - 1; i++)
        for (int j = 0; j < ny - 1; j++)
        {
            WorkCancellation.Check();
            // corners: 0 (i,j) 1 (i+1,j) 2 (i+1,j+1) 3 (i,j+1); bit set when inside
            int code = (v[i, j] > 0 ? 1 : 0) | (v[i + 1, j] > 0 ? 2 : 0) | (v[i + 1, j + 1] > 0 ? 4 : 0) | (v[i, j + 1] > 0 ? 8 : 0);
            if (code == 0 || code == 15) continue;
            long top = Edge(i, j, 0), right = Edge(i + 1, j, 1), bottom = Edge(i, j + 1, 0), left = Edge(i, j, 1);
            Vec2 T() => Cross(i, j, i + 1, j);
            Vec2 R() => Cross(i + 1, j, i + 1, j + 1);
            Vec2 B() => Cross(i, j + 1, i + 1, j + 1);
            Vec2 L() => Cross(i, j, i, j + 1);
            // orientation: inside region kept on the same side of every segment
            switch (code)
            {
                case 1: Seg(left, L(), top, T()); break;
                case 2: Seg(top, T(), right, R()); break;
                case 3: Seg(left, L(), right, R()); break;
                case 4: Seg(right, R(), bottom, B()); break;
                case 5: Seg(left, L(), bottom, B()); Seg(right, R(), top, T()); break;
                case 6: Seg(top, T(), bottom, B()); break;
                case 7: Seg(left, L(), bottom, B()); break;
                case 8: Seg(bottom, B(), left, L()); break;
                case 9: Seg(bottom, B(), top, T()); break;
                case 10: Seg(top, T(), left, L()); Seg(bottom, B(), right, R()); break;
                case 11: Seg(bottom, B(), right, R()); break;
                case 12: Seg(right, R(), left, L()); break;
                case 13: Seg(right, R(), top, T()); break;
                case 14: Seg(top, T(), left, L()); break;
            }
        }

        var visited = new HashSet<long>();
        foreach (var start in next.Keys)
        {
            WorkCancellation.Check();
            if (visited.Contains(start)) continue;
            var loop = new List<Vec2>();
            long cur = start;
            while (visited.Add(cur) && next.TryGetValue(cur, out long n))
            {
                loop.Add(pos[cur]);
                cur = n;
            }
            if (loop.Count < 4) continue;
            var smooth = PolyOps.ChaikinClosed(loop, 2);
            var pg = new Polygon(smooth);
            if (Math.Abs(pg.SignedArea()) < Math.Max(minArea, field.Cell * field.Cell * 1.5)) continue;
            result.Add(pg);
        }
        return result;
    }

    /// <summary>
    /// Crescent shading à la fishdraw's shade_shape: hatch lines inside <paramref name="poly"/>
    /// minus a copy of the polygon shifted towards the light. Ends near the lit side are
    /// randomly shortened for a softer, hand-made transition.
    /// </summary>
    /// <param name="poly">Projected region to shade.</param>
    /// <param name="towardLight">Projected direction towards the light.</param>
    /// <param name="shift">Distance of the translated exclusion polygon in drawing units.</param>
    /// <param name="angle">Hatch direction in radians.</param>
    /// <param name="spacing">Positive hatch spacing in drawing units.</param>
    /// <param name="rng">Random stream used to shorten lit endpoints.</param>
    /// <returns>Hatch strokes in the crescent-shaped remainder.</returns>
    public static List<List<Vec2>> Crescent(Polygon poly, Vec2 towardLight, double shift, double angle, double spacing, Rng rng)
    {
        var lines = Lines(poly, angle, spacing);
        var carve = poly.Translate(towardLight * shift);
        var result = new List<List<Vec2>>();
        foreach (var l in lines) Clip.Split(l, carve, null, result);
        foreach (var l in result)
        {
            WorkCancellation.Check();
            if (l.Count != 2) continue;
            // shorten the end that faces the light
            int lit = l[0].Dot(towardLight) > l[1].Dot(towardLight) ? 0 : 1;
            int other = 1 - lit;
            double s = rng.Next() * 0.55;
            l[lit] = Vec2.Lerp(l[lit], l[other], s);
        }
        result.RemoveAll(l => l.Count < 2 || PolyOps.Length(l) < spacing * 0.3);
        return result;
    }
}
