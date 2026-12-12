using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Elements;

/// <summary>Non-monotone planar outlines and a true circular-section blade.</summary>
public enum ComplexLeafShape
{
    /// <summary>Basal lobes pointing outwards.</summary>
    Hastate,
    /// <summary>Basal lobes pointing backwards.</summary>
    Sagittate,
    /// <summary>Kidney-shaped blade with a basal sinus.</summary>
    Reniform,
    /// <summary>Heart-shaped base with rounded basal lobes.</summary>
    Cordate,
    /// <summary>Disc-like blade with an interior petiole attachment.</summary>
    Peltate,
    /// <summary>Tapering blade with circular cross sections.</summary>
    Terete,
}

/// <summary>Isolated complex blade geometry. Dimensions are world units; width is nominal full width.</summary>
public sealed record ComplexLeafSpec
{
    /// <summary>Outline or volumetric geometry family.</summary>
    public ComplexLeafShape Shape { get; init; } = ComplexLeafShape.Cordate;
    /// <summary>Distance from blade attachment to distal end.</summary>
    public double Length { get; init; } = 1.2;
    /// <summary>Nominal transverse extent; diameter for Terete.</summary>
    public double Width { get; init; } = .9;
    /// <summary>Length of the supporting petiole.</summary>
    public double Petiole { get; init; } = .32;
}

/// <summary>One planar blade or a sequence of circular sections, never both.</summary>
/// <param name="Blade">Planar leaf, or median axis and petiole for a terete leaf.</param>
/// <param name="Sections">Circular sections in world coordinates; empty for planar leaves.</param>
public sealed record ComplexLeafGeometry(LeafGeometry Blade, Vec3[][] Sections);

/// <summary>Parametric complex silhouettes using mirrored cubic curves in a local material frame.</summary>
public static class ComplexLeafMorphology
{
    /// <summary>Generates the blade and its veins; maturity changes dimensions around a fixed attachment.</summary>
    /// <param name="spec">Shape and dimensions in world units.</param>
    /// <param name="attachment">Fixed attachment in world coordinates.</param>
    /// <param name="forward">Nonzero longitudinal direction.</param>
    /// <param name="across">Transverse reference not parallel to the longitudinal direction.</param>
    /// <param name="maturity">Development fraction in [0,1].</param>
    /// <returns>Planar blade or sampled circular-section organ; zero maturity has no developed blade.</returns>
    public static ComplexLeafGeometry Build(ComplexLeafSpec spec, Vec3 attachment, Vec3 forward, Vec3 across, double maturity = 1)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (!Enum.IsDefined(spec.Shape) || !InRange(spec.Length, .01, 100) ||
            !InRange(spec.Width, .005, 2 * spec.Length) || !InRange(spec.Petiole, 0, spec.Length) || !InRange(maturity, 0, 1))
            throw new ArgumentOutOfRangeException(nameof(spec));
        var (h, s, n) = LeafFrame.Create(attachment, forward, across);
        if (maturity == 0) return new(new(attachment, attachment, [], [], [], []), []);
        double l = spec.Length * maturity, w = spec.Width * Math.Pow(maturity, 1.35);
        // A peltate petiole approaches the lamina from behind, rather than along the blade surface.
        var b = attachment + (spec.Shape == ComplexLeafShape.Peltate ? n : h) * (spec.Petiole * maturity);
        Vec3[] petiole = spec.Petiole > 0 ? [attachment, b] : [];
        Vec3 Point(Vec2 p) => b + s * (p.X * w) + h * (p.Y * l);
        Vec3[] axis = [b, b + h * l];
        if (spec.Shape == ComplexLeafShape.Terete)
        {
            var sections = new Vec3[25][];
            for (int i = 0; i < sections.Length; i++)
            {
                double t = i / 24d, r = .5 * w * Math.Pow(1 - t, .7);
                sections[i] = r == 0 ? [b + h * l] : Enumerable.Range(0, 48).Select(j =>
                {
                    double a = 2 * Math.PI * j / 48;
                    return b + h * (l * t) + (s * Math.Cos(a) + n * Math.Sin(a)) * r;
                }).ToArray();
            }
            return new(new(attachment, b, [], axis, [], petiole), sections);
        }
        List<Vec2> half = [new(0, spec.Shape == ComplexLeafShape.Peltate ? -.42 : 0)];
        void Curve(Vec2 c1, Vec2 c2, Vec2 end)
        {
            Vec2 start = half[^1];
            for (int i = 1; i <= 32; i++)
            {
                double t = i / 32d, u = 1 - t;
                half.Add(start * (u*u*u) + c1 * (3*u*u*t) + c2 * (3*u*t*t) + end * (t*t*t));
            }
        }
        switch (spec.Shape)
        {
            case ComplexLeafShape.Hastate:
                Curve(new(.12,-.08), new(.32,-.14), new(.5,-.05));
                Curve(new(.45,.22), new(.20,.26), new(.18,.48));
                Curve(new(.15,.72), new(.08,.90), new(0,1));
                break;
            case ComplexLeafShape.Sagittate:
                Curve(new(.10,-.04), new(.23,-.27), new(.34,-.42));
                Curve(new(.40,-.12), new(.24,.22), new(.17,.48));
                Curve(new(.13,.74), new(.055,.91), new(0,1));
                break;
            case ComplexLeafShape.Reniform:
                Curve(new(.13,-.32), new(.49,-.23), new(.5,.30));
                Curve(new(.49,.78), new(.23,1), new(0,1));
                break;
            case ComplexLeafShape.Cordate:
                Curve(new(.16,-.28), new(.47,-.30), new(.5,.15));
                Curve(new(.49,.53), new(.19,.83), new(0,1));
                break;
            case ComplexLeafShape.Peltate:
                Curve(new(.30,-.42), new(.50,-.13), new(.50,.29));
                Curve(new(.50,.72), new(.30,1), new(0,1));
                break;
        }
        var outline = half.Concat(half.Skip(1).SkipLast(1).Reverse().Select(p => new Vec2(-p.X,p.Y))).ToArray();
        var veins = new List<Vec3[]>();
        // Radial veins remain separate from the outline; the normal projector clips their visible portions.
        foreach (int side in new[] { -1, 1 })
            for (int j = 1; j <= 5; j++)
            {
                Vec2 p = half[j * (half.Count - 1) / 6];
                var end = new Vec2(side * .87 * p.X, .87 * p.Y);
                veins.Add(Enumerable.Range(0, 13).Select(i =>
                {
                    double t = i / 12d;
                    return Point(new Vec2(end.X * t, end.Y * t * (.8 + .2*t)));
                }).ToArray());
            }
        return new(new(attachment, b, outline.Select(Point).ToArray(), axis, veins.ToArray(), petiole), []);
    }

    /// <summary>Projects the planar blade or convex sampled terete surface; no raster buffer is used.</summary>
    /// <param name="geometry">Previously constructed world-space organ or assembly.</param>
    /// <param name="camera">Single elevation, plan or axonometric view.</param>
    /// <param name="level">Requested vector detail level.</param>
    /// <param name="title">Plate title.</param>
    /// <returns>Projected diagnostic vector plate.</returns>
    public static Plate Project(ComplexLeafGeometry geometry, Camera camera, DetailLevel level = DetailLevel.Illustrative, string title = "Complex leaf")
    {
        DetailLevels.Validate(level);
        if (camera.Kind is not (ViewKind.Elevation or ViewKind.Plan or ViewKind.Axonometric))
            throw new ArgumentException("A single projection is required.", nameof(camera));
        if (geometry.Sections.Length == 0)
        {
            var leaf = geometry.Blade;
            // A petiole behind or coplanar with the blade is clipped; a front-facing stalk is retained.
            var plate = LeafMorphology.Project(leaf with { Petiole = [] }, camera, DetailLevel.Illustrative, title);
            AddPetiole(plate.Strokes, leaf.Petiole, camera, plate.Strokes.FirstOrDefault(x => x.IsClosed));
            return DetailLevels.Apply(new Plate(plate.Strokes, title, "Complex blade experiment", camera.Kind), level);
        }
        var hull = PolyOps.ConvexHull(geometry.Sections.SelectMany(x => x).Select(camera.Project));
        var strokes = new List<Stroke>();
        if (hull.Count >= 3)
        {
            var polygon = new Polygon(hull);
            if (Math.Abs(polygon.SignedArea()) > 1e-10)
                strokes.Add(new Stroke(polygon.ToClosedPolyline(), StrokeKind.Outline, BoundaryRole.Silhouette));
        }
        AddPetiole(strokes, geometry.Blade.Petiole, camera, strokes.FirstOrDefault());
        return DetailLevels.Apply(new Plate(strokes, title, "Circular-section blade experiment", camera.Kind), level);
    }

    /// <summary>Clips the projected stalk behind the blade while retaining a stalk closer to the viewer.</summary>
    private static void AddPetiole(List<Stroke> strokes, Vec3[] petiole, Camera camera, Stroke? boundary)
    {
        if (petiole.Length < 2) return;
        var line = petiole.Select(camera.Project).ToList();
        if (PolyOps.Length(line) <= 1e-10) return;
        if (boundary is null || camera.Depth(petiole[0]) > camera.Depth(petiole[^1]) + 1e-10) strokes.Add(new Stroke(line, StrokeKind.Outline));
        else foreach (var part in Clip.Outside(line, new Polygon(boundary.Points.Take(boundary.Points.Count-1))))
            strokes.Add(new Stroke(part, StrokeKind.Outline));
    }

    /// <summary>Inclusive finite numeric range check.</summary>
    /// <param name="x">Candidate value.</param>
    /// <param name="min">Inclusive lower bound.</param>
    /// <param name="max">Inclusive upper bound.</param>
    /// <returns>True for a finite value within the inclusive interval.</returns>
    internal static bool InRange(double x, double min, double max) => double.IsFinite(x) && x >= min && x <= max;
}

/// <summary>Shared validation and orthonormal frame for isolated organ experiments.</summary>
internal static class LeafFrame
{
    /// <summary>Constructs an orthonormal frame without moving the fixed attachment.</summary>
    /// <param name="attachment">Fixed finite attachment, checked but not translated.</param>
    /// <param name="forward">Longitudinal reference.</param>
    /// <param name="across">Transverse reference, not parallel to forward.</param>
    /// <returns>Longitudinal and transverse unit axes with their S cross H normal.</returns>
    /// <exception cref="ArgumentException">Nonfinite or degenerate reference frame.</exception>
    internal static (Vec3 H, Vec3 S, Vec3 N) Create(Vec3 attachment, Vec3 forward, Vec3 across)
    {
        static bool Finite(Vec3 p) => double.IsFinite(p.X) && double.IsFinite(p.Y) && double.IsFinite(p.Z) && double.IsFinite(p.Length);
        if (!Finite(attachment) || !Finite(forward) || !Finite(across)) throw new ArgumentException("Invalid frame.");
        var h = forward.Normalized();
        var s = (across - h * across.Dot(h)).Normalized();
        if (h.Length < .99 || s.Length < .99 || Math.Abs(h.Dot(s)) > 1e-8) throw new ArgumentException("Degenerate frame.");
        return (h,s,s.Cross(h).Normalized());
    }
}
