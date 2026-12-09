using ProceduralFlora.Processing;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Elements;

/// <summary>Generation parameters for an ornamental grass tuft and its optional flowering stalks.</summary>
public sealed class GrassSpec
{
    /// <summary>Nominal number of ordinary tapered blades before adding plumes.</summary>
    public int Blades { get; set; } = 40;
    /// <summary>Nominal blade height in world units, before individual variation and bending.</summary>
    public double Height { get; set; } = 10;
    /// <summary>0..1 how much the blades fan out.</summary>
    public double Spread { get; set; } = 0.6;
    /// <summary>Nominal half-width of a blade in world units; tapered towards its tip.</summary>
    public double BladeWidth { get; set; } = 0.35;
    /// <summary>Radius in world units of the disk in which blade bases are distributed.</summary>
    public double BaseRadius { get; set; } = 1.2;
    /// <summary>Number of flowering stalks with feathery plumes.</summary>
    public int Plumes { get; set; } = 4;

    /// <summary>Derives a tuft specification from the seeded random source and generation controls.</summary>
    /// <param name="r">Random source consumed to select dimensions, blade count and plumes.</param>
    /// <param name="s">Generation controls applied to the sampled specification.</param>
    /// <returns>New independent specification.</returns>
    public static GrassSpec Random(Rng r, GenerationSettings s) => new()
    {
        Blades = (int)(r.Range(25, 60) * s.FoliageK),
        Height = r.Range(6, 15) * s.HeightScale,
        Spread = r.Range(0.35, 0.95) * s.WidthK,
        BladeWidth = r.Range(0.22, 0.45) * s.LeafSizeScale,
        BaseRadius = r.Range(0.6, 1.6),
        Plumes = r.Chance(0.6) || s.Flowers ? r.Int(2, 8) : 0,
        Irregularity = Math.Clamp(s.Irregularity, 0, 1),
    };

    /// <summary>0..1: one-sided, uneven tufts.</summary>
    public double Irregularity { get; set; } = 0.5;
}

/// <summary>Ornamental grass: a fan of arching tapered blades, optionally with plumes.</summary>
public sealed class GrassTuft : SceneElement
{
    /// <summary>Sampled grass blade or flowering plume before projection.</summary>
    /// <param name="Points">Ordered local centreline samples from base to tip.</param>
    /// <param name="Width">Corresponding half-width samples in drawing units for the tube renderer.</param>
    /// <param name="Plume">True for a feathery seed head rather than a filled blade.</param>
    private sealed record Blade(List<Vec3> Points, List<double> Width, bool Plume);

    private readonly GrassSpec _spec;
    private readonly Rng _renderRng;
    private readonly List<Blade> _blades = [];
    private double _footprint;

    /// <summary>Builds a deterministic three-dimensional tuft, separating growth and drawing random streams.</summary>
    /// <param name="spec">Tuft specification retained by the element; do not mutate during rendering.</param>
    /// <param name="rng">Seeded random source used to fork growth and rendering streams.</param>
    public GrassTuft(GrassSpec spec, Rng rng)
    {
        _spec = spec;
        _renderRng = rng.Fork("render");
        Build(rng.Fork("grow"));
    }

    /// <inheritdoc/>
    public override string Category => "Grass";
    /// <inheritdoc/>
    public override double FootprintRadius => _footprint;
    /// <inheritdoc/>
    public override double Height => _spec.Height * 1.2;

    /// <summary>Creates arching blade centre lines and tapered half-widths and records the footprint.</summary>
    /// <param name="r">Dedicated growth random stream.</param>
    private void Build(Rng r)
    {
        var s = _spec;
        int total = s.Blades + s.Plumes;
        double leanAz = r.Range(0, Math.PI * 2);
        for (int i = 0; i < total; i++)
        {
            WorkCancellation.Check();
            bool plume = i >= s.Blades;
            double az = r.Range(0, Math.PI * 2);
            // irregular tufts lean to one side (wind, light)
            if (r.Chance(0.5 * s.Irregularity)) az = leanAz + r.Range(-0.9, 0.9);
            var dirH = new Vec3(Math.Cos(az), 0, Math.Sin(az));
            var basePt = dirH * (s.BaseRadius * Math.Sqrt(r.Next()));
            double tilt = plume ? r.Range(0, 0.25) : s.Spread * Math.Pow(r.Next(), 0.6) * 1.3;
            double h = s.Height * (plume ? r.Range(1.1, 1.35) : r.Range(0.5 - 0.2 * s.Irregularity, 1.0 + 0.1 * s.Irregularity));
            double droop = plume ? 0.05 : 0.45 * Math.Sin(tilt) * r.Range(0.6, 1.4);
            var pts = new List<Vec3>();
            var wid = new List<double>();
            const int seg = 10;
            for (int k = 0; k <= seg; k++)
            {
                double u = (double)k / seg;
                pts.Add(basePt + dirH * (h * Math.Sin(tilt) * u + h * droop * 0.6 * u * u) + new Vec3(0, h * Math.Cos(tilt) * u - h * droop * u * u, 0));
                wid.Add(plume ? 0.06 : s.BladeWidth * Math.Pow(1 - u, 0.8) + 0.02);
            }
            _blades.Add(new Blade(pts, wid, plume));
            _footprint = Math.Max(_footprint, Math.Sqrt(pts[^1].X * pts[^1].X + pts[^1].Z * pts[^1].Z));
        }
        _footprint = Math.Max(_footprint, s.BaseRadius + 1);
    }

    /// <inheritdoc/>
    public override void Emit(RenderContext ctx, List<DepthItem> items)
    {
        for (int bi = 0; bi < _blades.Count; bi++)
        {
            WorkCancellation.Check();
            var b = _blades[bi];
            var w = b.Points.Select(ToWorld).ToList();
            var pts = w.Select(ctx.Project).ToList();
            var item = new DepthItem(w.Average(ctx.Depth));
            if (b.Plume)
            {
                item.Add(pts, StrokeKind.Detail);
                var rng = _renderRng.Fork(bi);
                // feathery seed head on the upper third
                var head = PolyOps.Resample(pts.Skip(pts.Count * 2 / 3).ToList(), 0.35);
                for (int i = 1; i < head.Count; i++)
                {
                    var t = (head[i] - head[i - 1]).Normalized();
                    double side = i % 2 == 0 ? 1 : -1;
                    double len = 0.9 * Math.Sin(Math.PI * i / head.Count) + 0.25;
                    item.Add([head[i], head[i] + (t.Perp * side * 0.8 - t * 0.6).Normalized() * len * rng.Range(0.7, 1.2)], StrokeKind.Detail);
                }
                items.Add(item);
                continue;
            }
            var (l, r) = PolyOps.Tube(pts, b.Width);
            var poly = new List<Vec2>(l);
            for (int i = r.Count - 1; i >= 0; i--) poly.Add(r[i]);
            item.Occluders.Add(new Polygon(poly));
            var outline = new List<Vec2>(l);
            for (int i = r.Count - 2; i >= 0; i--) outline.Add(r[i]);
            item.Add(outline, StrokeKind.Outline);
            if (ctx.Options.Shading && b.Width[0] > 0.3)
            {
                double sgn = (l[0] - pts[0]).Dot(ctx.TowardLight) > 0 ? -1 : 1;
                item.Add(pts.Take(pts.Count - 2).Select((p, i) => p + (l[i] - p) * (0.45 * sgn)).ToList(), StrokeKind.Hatch);
            }
            items.Add(item);
        }
    }

    /// <summary>Appends ground-plane shadow polygons for the grass tuft.</summary>
    /// <param name="light">World-space light travel direction.</param>
    /// <param name="ground">Destination ground-plane polygons.</param>
    public override void EmitShadows(Vec3 light, List<Polygon> ground)
    {
        foreach (var b in _blades)
        {
            for (int i = 1; i < b.Points.Count; i++)
            {
                var q = SegmentShadow(ToWorld(b.Points[i - 1]), ToWorld(b.Points[i]), b.Width[i - 1] * 1.2, b.Width[i] * 1.2, light);
                if (q is not null) ground.Add(q);
            }
        }
    }
}
