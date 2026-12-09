using System.Globalization;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Scene;

/// <summary>
/// Architectural annotations: dimension lines with oblique ticks, graphic scale bar and north arrow.
/// All sizes are proportional to the paper scale so that they print at the same size whatever the scene.
/// </summary>
public static class Annotations
{
    /// <summary>Formats a drawing-unit distance as a metric annotation.</summary>
    /// <param name="units">Distance in drawing units.</param>
    /// <returns>Invariant-culture metres rounded to one decimal place with unit suffix.</returns>
    private static string Metres(double units) => (units / Plate.UnitsPerMeter).ToString("0.0", CultureInfo.InvariantCulture) + " m";

    /// <summary>Creates an annotation stroke from the supplied vertices.</summary>
    /// <param name="pts">Ordered drawing-space vertices.</param>
    /// <returns>Annotation stroke with a new point list.</returns>
    private static Stroke S(params Vec2[] pts) => new([.. pts], StrokeKind.Annotation);


    /// <summary>Adds an oblique dimension tick centred at the supplied position.</summary>
    /// <param name="strokes">Destination stroke list.</param>
    /// <param name="p">Tick centre in drawing units.</param>
    /// <param name="size">Half extent along each coordinate axis in drawing units.</param>
    private static void Tick(List<Stroke> strokes, Vec2 p, double size) =>
        strokes.Add(S(p + new Vec2(-size, size), p + new Vec2(size, -size)));

    /// <summary>Dimension line between a and b, extension lines towards the object, ticks and centred text.</summary>
    /// <param name="strokes">Destination annotation strokes.</param>
    /// <param name="labels">Destination text labels.</param>
    /// <param name="a">First dimension endpoint in drawing coordinates.</param>
    /// <param name="b">Second dimension endpoint in drawing coordinates.</param>
    /// <param name="towardObject">Direction from the dimension line toward the measured object.</param>
    /// <param name="p">Relative paper scale factor.</param>
    /// <param name="text">Optional label override; null formats the measured length in metres.</param>
    public static void Dimension(List<Stroke> strokes, List<PlateLabel> labels, Vec2 a, Vec2 b, Vec2 towardObject, double p, string? text = null)
    {
        double tick = 0.9 * p;
        strokes.Add(S(a, b));
        var ext = towardObject.Normalized();
        foreach (var q in new[] { a, b })
        {
            strokes.Add(S(q - ext * (1.2 * p), q + ext * (2.5 * p)));
            Tick(strokes, q, tick);
        }
        var d = b - a;
        double angle = Math.Atan2(d.Y, d.X) * 180 / Math.PI;
        // keep the text readable: horizontal, or vertical reading bottom-up
        if (angle > 90 || angle <= -90) angle += 180;
        if (Math.Abs(Math.Abs(angle) - 90) < 1) angle = -90;
        var normal = (-ext) * (1.0 * p);
        labels.Add(new PlateLabel(Vec2.Lerp(a, b, 0.5) + normal, text ?? Metres(d.Length), 1.9 * p, TextAnchor.Middle, angle));
    }

    /// <summary>Builds height, crown-spread and graphic-scale annotations for an elevation.</summary>
    /// <param name="content">Projected plant bounds; the ground is assumed to lie at Y = 0.</param>
    /// <param name="p">Relative scene-derived paper scale factor used for offsets and annotation sizes.</param>
    /// <returns>New lists of annotation strokes and text labels.</returns>
    public static (List<Stroke>, List<PlateLabel>) Elevation(BBox content, double p)
    {
        var strokes = new List<Stroke>();
        var labels = new List<PlateLabel>();
        // overall height, on the left
        double x = content.MinX - 9 * p;
        Dimension(strokes, labels, new Vec2(x, 0), new Vec2(x, content.MinY), new Vec2(1, 0), p);
        // crown spread, above
        double y = content.MinY - 7 * p;
        Dimension(strokes, labels, new Vec2(content.MinX, y), new Vec2(content.MaxX, y), new Vec2(0, 1), p);
        var (bar, barLabels) = ScaleBar(new Vec2(content.MinX, 10 * p), content.Width, p);
        strokes.AddRange(bar);
        labels.AddRange(barLabels);
        return (strokes, labels);
    }

    /// <summary>Builds plan dimensions, north arrow and graphic scale bar outside the content.</summary>
    /// <param name="content">What is measured (the plants).</param>
    /// <param name="clear">What the annotations must stay clear of (plants and cast shadows).</param>
    /// <param name="p">Relative paper scale factor.</param>
    /// <param name="azimuthDeg">Plan camera azimuth in degrees.</param>
    /// <returns>New annotation strokes and text labels.</returns>
    public static (List<Stroke>, List<PlateLabel>) Plan(BBox content, BBox clear, double p, double azimuthDeg)
    {
        var strokes = new List<Stroke>();
        var labels = new List<PlateLabel>();
        double y = clear.MinY - 7 * p;
        Dimension(strokes, labels, new Vec2(content.MinX, y), new Vec2(content.MaxX, y), new Vec2(0, 1), p);
        double x = clear.MinX - 7 * p;
        Dimension(strokes, labels, new Vec2(x, content.MaxY), new Vec2(x, content.MinY), new Vec2(1, 0), p);
        content = clear;

        // north arrow: world north is -Z
        var north = Camera.For(ViewKind.Plan, azimuthDeg).ProjectDirection(new Vec3(0, 0, -1)).Normalized();
        double r = 3 * p;
        var c = new Vec2(content.MaxX + 9 * p, content.MinY + 2 * p);
        var circle = PolyOps.Circle(c, r, 32);
        circle.Add(circle[0]);
        strokes.Add(new Stroke(circle, StrokeKind.Annotation));
        var tip = c + north * (r * 1.5);
        var tail = c - north * r;
        strokes.Add(S(tail, tip));
        var side = north.Perp * (0.55 * p);
        strokes.Add(S(tip - north * (1.6 * p) + side, tip, tip - north * (1.6 * p) - side));
        labels.Add(new PlateLabel(tip + north * (1.2 * p) + new Vec2(0, 0.8 * p), "N", 2.0 * p));

        var (bar, barLabels) = ScaleBar(new Vec2(content.MinX, content.MaxY + 7 * p), content.Width, p);
        strokes.AddRange(bar);
        labels.AddRange(barLabels);
        return (strokes, labels);
    }

    /// <summary>Graphic scale: alternating hatched segments with the length in metres.</summary>
    /// <param name="origin">Left end of the bar in drawing coordinates.</param>
    /// <param name="available">Reference content width in drawing units; the target bar length is 32 percent of this width.</param>
    /// <param name="p">Relative paper scale factor for tick, hatch and label sizes.</param>
    /// <returns>Bar outline, subdivisions, hatching and endpoint labels.</returns>
    public static (List<Stroke>, List<PlateLabel>) ScaleBar(Vec2 origin, double available, double p)
    {
        var strokes = new List<Stroke>();
        var labels = new List<PlateLabel>();
        double metres = available * 0.32 / Plate.UnitsPerMeter;
        double[] nice = [0.5, 1, 2, 5, 10, 20, 50, 100];
        double m = nice[0];
        foreach (double v in nice) if (v <= metres) m = v;
        double length = m * Plate.UnitsPerMeter;
        int segments = m is >= 2 and <= 5 ? (int)m : 4;
        double seg = length / segments;
        double h = 0.9 * p;
        var o = origin;
        strokes.Add(S(o, o + new Vec2(length, 0), o + new Vec2(length, h), o + new Vec2(0, h), o));
        for (int i = 1; i < segments; i++) strokes.Add(S(o + new Vec2(i * seg, 0), o + new Vec2(i * seg, h)));
        for (int i = 0; i < segments; i += 2)
            for (int k = 1; k <= 3; k++)
            {
                double yy = h * k / 4;
                strokes.Add(S(o + new Vec2(i * seg, yy), o + new Vec2((i + 1) * seg, yy)));
            }
        double ty = o.Y + h + 2.4 * p;
        labels.Add(new PlateLabel(new Vec2(o.X, ty), "0", 1.6 * p));
        labels.Add(new PlateLabel(new Vec2(o.X + length, ty), m.ToString("0.#", CultureInfo.InvariantCulture) + " m", 1.6 * p));
        return (strokes, labels);
    }
}
