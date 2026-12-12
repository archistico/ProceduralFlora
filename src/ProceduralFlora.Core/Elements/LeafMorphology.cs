using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Elements;

/// <summary>Longitudinal blade silhouette, restricted to single-valued width profiles.</summary>
public enum LeafShape
{
    /// <summary>Awl-shaped, narrow and tapering.</summary>
    Subulate,
    /// <summary>Narrow, nearly parallel sides.</summary>
    Linear,
    /// <summary>Widest below the middle, tapering towards the apex.</summary>
    Lanceolate,
    /// <summary>Widest above the middle, tapering towards the base.</summary>
    Oblanceolate,
    /// <summary>Rounded sides with central maximum width.</summary>
    Elliptic,
    /// <summary>Broad, nearly parallel sides.</summary>
    Oblong,
    /// <summary>Narrow base and expanded distal blade.</summary>
    Spatulate,
    /// <summary>Egg-shaped, broader towards the base.</summary>
    Ovate,
    /// <summary>Reversed egg shape.</summary>
    Obovate,
    /// <summary>Diamond-like outline.</summary>
    Rhomboid,
    /// <summary>Broad proximal triangular outline.</summary>
    Deltoid,
    /// <summary>Approximately circular silhouette when width equals length.</summary>
    Orbicular,
}

/// <summary>Geometric edge modulation; no rolled or deeply divided blade.</summary>
public enum LeafMargin
{
    /// <summary>Unmodulated margin.</summary>
    Entire,
    /// <summary>Outward-pointing teeth.</summary>
    Dentate,
    /// <summary>Fine outward-pointing teeth.</summary>
    Denticulate,
    /// <summary>Asymmetric teeth inclined towards the apex.</summary>
    Serrate,
    /// <summary>Fine asymmetric teeth.</summary>
    Serrulate,
    /// <summary>Rounded scallops.</summary>
    Crenate,
    /// <summary>Broad shallow sinuses.</summary>
    Sinuate,
    /// <summary>Broad connected lobes.</summary>
    Lobed,
    /// <summary>Shallow wave along the outline.</summary>
    Undulate,
}

/// <summary>Local distal termination of a width-profile blade.</summary>
public enum LeafTip
{
    /// <summary>Keep the shape profile.</summary>
    Natural,
    /// <summary>Extended taper.</summary>
    Acuminate,
    /// <summary>Straight taper.</summary>
    Acute,
    /// <summary>Smooth rounded termination.</summary>
    Rounded,
    /// <summary>Broad blunt taper.</summary>
    Obtuse,
    /// <summary>Flat distal cap.</summary>
    Truncate,
}

/// <summary>Local proximal termination; attachment remains on the median axis.</summary>
public enum LeafBase
{
    /// <summary>Keep the shape profile.</summary>
    Natural,
    /// <summary>Wedge-shaped base.</summary>
    Cuneate,
    /// <summary>Pointed base.</summary>
    Acute,
    /// <summary>Rounded base.</summary>
    Rounded,
    /// <summary>Flat proximal cap.</summary>
    Truncate,
    /// <summary>Gradual narrow taper.</summary>
    Attenuate,
}

/// <summary>Experimental single blade parameters in world units (ten units per metre).
/// Width is the full unmodulated maximum; petiole length is separate from blade length.</summary>
public sealed record LeafSpec
{
    /// <summary>Base silhouette family.</summary>
    public LeafShape Shape { get; init; } = LeafShape.Elliptic;
    /// <summary>Margin geometry.</summary>
    public LeafMargin Margin { get; init; } = LeafMargin.Entire;
    /// <summary>Optional local distal shape override.</summary>
    public LeafTip Tip { get; init; } = LeafTip.Natural;
    /// <summary>Optional local proximal shape override.</summary>
    public LeafBase Base { get; init; } = LeafBase.Natural;
    /// <summary>Adult blade length, 0.01 to 100 world units.</summary>
    public double Length { get; init; } = 1.5;
    /// <summary>Adult maximum full width, 0.005 to twice the blade length.</summary>
    public double Width { get; init; } = .75;
    /// <summary>Adult petiole length, zero for sessile attachment, up to one blade length.</summary>
    public double Petiole { get; init; } = .22;
    /// <summary>Side asymmetry, -0.25 to 0.25; positive widens the positive side.</summary>
    public double Asymmetry { get; init; }
    /// <summary>Normal tip displacement divided by length, -0.35 to 0.35.</summary>
    public double Bend { get; init; }
    /// <summary>Distal twist about the longitudinal axis in radians, -0.6 to 0.6.</summary>
    public double Twist { get; init; }
    /// <summary>Number of paired lateral veins, zero to sixteen.</summary>
    public int VeinPairs { get; init; } = 6;
}

/// <summary>Sampled blade ring (implicit closure), midrib, lateral veins and petiole in world coordinates.
/// Treat arrays as immutable. At zero maturity the ring and detail arrays are empty.</summary>
/// <param name="Attachment">Fixed stem attachment.</param>
/// <param name="BladeBase">Current base of the blade on the median axis.</param>
/// <param name="Ring">Ordered boundary without duplicate closing point.</param>
/// <param name="Midrib">Sampled median axis.</param>
/// <param name="Veins">Paired lateral vein curves.</param>
/// <param name="Petiole">Petiole segment, empty for sessile or unborn leaf.</param>
public sealed record LeafGeometry(Vec3 Attachment, Vec3 BladeBase, Vec3[] Ring,
    Vec3[] Midrib, Vec3[][] Veins, Vec3[] Petiole);

/// <summary>Reusable isolated 3D blade experiment. Does not replace existing plant generators.</summary>
public static class LeafMorphology
{
    private const int Steps = 192;

    /// <summary>Builds a blade in an orthonormal local frame; maturity scales length and width independently.</summary>
    /// <param name="spec">Validated adult shape parameters.</param>
    /// <param name="attachment">Fixed stem attachment in world coordinates.</param>
    /// <param name="forward">Nonzero longitudinal direction.</param>
    /// <param name="across">Nonparallel approximate transverse direction.</param>
    /// <param name="maturity">Local organ maturity in [0,1], not global plant age.</param>
    /// <returns>Sampled world-space geometry; no camera or random generator is involved.</returns>
    public static LeafGeometry Build(LeafSpec spec, Vec3 attachment, Vec3 forward, Vec3 across, double maturity = 1)
    {
        Validate(spec);
        if (!Finite(attachment) || !Finite(forward) || !Finite(across) ||
            !double.IsFinite(maturity) || maturity < 0 || maturity > 1 ||
            !double.IsFinite(forward.Length) || !double.IsFinite(across.Length))
            throw new ArgumentOutOfRangeException(nameof(maturity), "Invalid frame or local maturity.");
        var axis = forward.Normalized();
        var side = (across - axis * across.Dot(axis)).Normalized();
        if (axis.Length < .99 || side.Length < .99 || Math.Abs(axis.Dot(side)) > 1e-8)
            throw new ArgumentException("Leaf frame needs two nonparallel directions.");
        var normal = side.Cross(axis).Normalized();
        if (maturity == 0) return new LeafGeometry(attachment, attachment, [], [], [], []);
        double length = spec.Length * maturity, width = spec.Width * Math.Pow(maturity, 1.35);
        var basePoint = attachment + axis * (spec.Petiole * maturity);

        // The surface is longitudinally monotone in the local frame. Twist and bend are out of plane.
        Vec3 Point(double t, double lateral)
        {
            double a = spec.Twist * t;
            return basePoint + axis * (length * t) + normal * (spec.Bend * length * t * t) +
                (side * Math.Cos(a) + normal * Math.Sin(a)) * lateral;
        }
        double Edge(double t, int sign) => .5 * width * Profile(spec, t) * MarginFactor(spec.Margin, t) * (1 + sign * spec.Asymmetry);
        var ring = new List<Vec3>(2 * Steps + 2);
        for (int i = 0; i <= Steps; i++)
        {
            double t = (double)i / Steps;
            ring.Add(Point(t, Edge(t, 1)));
        }
        for (int i = Steps; i >= 0; i--)
        {
            double t = (double)i / Steps;
            double w = Edge(t, -1);
            if ((i == 0 || i == Steps) && w == 0) continue;
            ring.Add(Point(t, -w));
        }
        var midrib = Enumerable.Range(0, 49).Select(i => Point(i / 48d, 0)).ToArray();
        var veins = new List<Vec3[]>();
        for (int j = 0; j < spec.VeinPairs; j++)
        {
            double t0 = .12 + .64 * (j + 1) / (spec.VeinPairs + 1);
            foreach (int sign in new[] { -1, 1 })
                veins.Add(Enumerable.Range(0, 13).Select(i =>
                {
                    double u = i / 12d, t = t0 + .13 * u;
                    return Point(t, sign * Edge(t, sign) * .84 * u);
                }).ToArray());
        }
        Vec3[] petiole = spec.Petiole > 0 ? [attachment, basePoint] : [];
        return new LeafGeometry(attachment, basePoint, ring.ToArray(), midrib, veins.ToArray(), petiole);
    }

    /// <summary>Projects the isolated organ and clips its details to the projected boundary.
    /// Edge-on or collapsed boundaries are emitted as open axis lines. This is not a self-occlusion solver.</summary>
    /// <param name="leaf">World-space sampled geometry.</param>
    /// <param name="camera">Orthographic single-view camera.</param>
    /// <param name="level">Existing graphic detail policy.</param>
    /// <param name="title">Optional plate title.</param>
    /// <returns>Vector plate in the ordinary engine units, suitable for SVG and DXF.</returns>
    public static Plate Project(LeafGeometry leaf, Camera camera, DetailLevel level = DetailLevel.Illustrative, string title = "Leaf morphology")
    {
        DetailLevels.Validate(level);
        if (camera.Kind is not (ViewKind.Elevation or ViewKind.Plan or ViewKind.Axonometric))
            throw new ArgumentException("A single projection is required.", nameof(camera));
        var strokes = new List<Stroke>();
        if (leaf.Ring.Length >= 3)
        {
            var polygon = new Polygon(leaf.Ring.Select(camera.Project));
            if (Math.Abs(polygon.SignedArea()) > 1e-10)
            {
                strokes.Add(new Stroke(polygon.ToClosedPolyline(), StrokeKind.Outline, BoundaryRole.Silhouette));
                foreach (var line in new[] { leaf.Midrib }.Concat(leaf.Veins))
                    foreach (var part in Clip.Inside(line.Select(camera.Project).ToList(), polygon))
                        strokes.Add(new Stroke(part, StrokeKind.Detail));
            }
            else if (leaf.Midrib.Length >= 2)
                strokes.Add(new Stroke(leaf.Midrib.Select(camera.Project).ToList(), StrokeKind.Outline));
        }
        if (leaf.Petiole.Length >= 2)
            strokes.Add(new Stroke(leaf.Petiole.Select(camera.Project).ToList(), StrokeKind.Outline));
        return DetailLevels.Apply(new Plate(strokes, title, "Isolated blade experiment", camera.Kind), level);
    }

    /// <summary>Unmodulated full-width fraction with independently shaped terminal regions.</summary>
    private static double Profile(LeafSpec s, double t)
    {
        const double end = .2;
        double w = Natural(s.Shape, t);
        if (t <= end && s.Base != LeafBase.Natural)
        {
            double u = t / end;
            w = Natural(s.Shape, end) * (s.Base switch
            {
                LeafBase.Cuneate => u,
                LeafBase.Acute => Math.Pow(u, .8),
                LeafBase.Rounded => Math.Sqrt(u * (2 - u)),
                LeafBase.Truncate => 1,
                LeafBase.Attenuate => Math.Pow(u, 1.65),
                _ => u
            });
        }
        if (t >= 1 - end && s.Tip != LeafTip.Natural)
        {
            double u = (1 - t) / end;
            w = Natural(s.Shape, 1 - end) * (s.Tip switch
            {
                LeafTip.Acuminate => Math.Pow(u, 1.8),
                LeafTip.Acute => u,
                LeafTip.Rounded => Math.Sqrt(u * (2 - u)),
                LeafTip.Obtuse => Math.Pow(u, .72),
                LeafTip.Truncate => 1,
                _ => u
            });
        }
        return Math.Max(0, w);
    }

    /// <summary>Normalized positive width profile, zero at both natural endpoints.</summary>
    private static double Natural(LeafShape shape, double t)
    {
        if (t <= 0 || t >= 1) return 0;
        var (peak, lower, upper) = shape switch
        {
            LeafShape.Subulate => (.12, .55, 1.3),
            LeafShape.Linear => (.5, .15, .15),
            LeafShape.Lanceolate => (.34, .75, 1.25),
            LeafShape.Oblanceolate => (.68, 1.25, .75),
            LeafShape.Elliptic => (.5, .75, .75),
            LeafShape.Oblong => (.5, .32, .32),
            LeafShape.Spatulate => (.8, 2.2, .5),
            LeafShape.Ovate => (.34, .52, .9),
            LeafShape.Obovate => (.68, .9, .52),
            LeafShape.Rhomboid => (.5, 1d, 1d),
            LeafShape.Deltoid => (.22, 1d, 1d),
            LeafShape.Orbicular => (.5, .5, .5),
            _ => throw new ArgumentOutOfRangeException(nameof(shape))
        };
        double u = t <= peak ? t / peak : (1 - t) / (1 - peak);
        if (shape is LeafShape.Rhomboid or LeafShape.Deltoid) return u;
        return Math.Pow(Math.Sin(Math.PI * .5 * u), t <= peak ? lower : upper);
    }

    /// <summary>Bounded modulation of the width, with unmodified attachment and cap endpoints.</summary>
    private static double MarginFactor(LeafMargin margin, double t)
    {
        var (count, amplitude, peak, rounded) = margin switch
        {
            LeafMargin.Entire => (1, 0d, .5, true),
            LeafMargin.Dentate => (12, .16, .5, false),
            LeafMargin.Denticulate => (24, .085, .5, false),
            LeafMargin.Serrate => (12, .17, .77, false),
            LeafMargin.Serrulate => (24, .09, .77, false),
            LeafMargin.Crenate => (12, .15, .5, true),
            LeafMargin.Sinuate => (5, .24, .5, true),
            LeafMargin.Lobed => (4, .45, .5, true),
            LeafMargin.Undulate => (7, .09, .5, true),
            _ => throw new ArgumentOutOfRangeException(nameof(margin))
        };
        double phase = t * count - Math.Floor(t * count);
        double wave = rounded ? .5 - .5 * Math.Cos(2 * Math.PI * phase) :
            phase <= peak ? phase / peak : (1 - phase) / (1 - peak);
        double fade = Math.Min(1, Math.Min(t, 1 - t) * 12);
        return 1 - amplitude * fade * (1 - wave);
    }

    /// <summary>Rejects invalid numeric or enum input before sampling the leaf.</summary>
    private static void Validate(LeafSpec s)
    {
        ArgumentNullException.ThrowIfNull(s);
        static bool Range(double v, double min, double max) => double.IsFinite(v) && v >= min && v <= max;
        if (!Enum.IsDefined(s.Shape) || !Enum.IsDefined(s.Margin) || !Enum.IsDefined(s.Tip) || !Enum.IsDefined(s.Base) ||
            !Range(s.Length, .01, 100) || !Range(s.Width, .005, 2 * s.Length) || !Range(s.Petiole, 0, s.Length) ||
            !Range(s.Asymmetry, -.25, .25) || !Range(s.Bend, -.35, .35) || !Range(s.Twist, -.6, .6) ||
            s.VeinPairs is < 0 or > 16)
            throw new ArgumentOutOfRangeException(nameof(s), "Invalid leaf parameters.");
    }

    /// <summary>Checks all three world coordinates for finite values.</summary>
    private static bool Finite(Vec3 v) => double.IsFinite(v.X) && double.IsFinite(v.Y) && double.IsFinite(v.Z);
}
