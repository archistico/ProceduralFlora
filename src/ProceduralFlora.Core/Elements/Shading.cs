using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Elements;

/// <summary>Tone functions shared by the elements (0 = white paper, 1 = darkest hatching).</summary>
internal static class Shading
{
    /// <summary>
    /// Tone of a tube (trunk, limb): the surface normal is rebuilt from the lateral position across the tube,
    /// lit by Lambert's law and darkened by the shadows cast by the rest of the scene.
    /// </summary>
    public static Func<Vec2, double> Cylinder(RenderContext ctx, IReadOnlyList<Vec2> axis, IReadOnlyList<Vec2> left,
        IReadOnlyList<double> radius, IReadOnlyList<Vec3> world, object element, int owner,
        double shadowWeight = 0.45, double bias = -0.12)
    {
        var toLight = ctx.ToLight;
        var toward = ctx.Camera.Toward;
        return p =>
        {
            int i = PolyOps.NearestIndex(axis, p);
            double r = Math.Max(radius[i], 1e-9);
            var nrm = (left[i] - axis[i]) / r;
            double s = Math.Clamp((p - axis[i]).Dot(nrm) / r, -1, 1);
            var normal = ctx.Unproject(nrm) * s + toward * Math.Sqrt(1 - s * s);
            double diffuse = Math.Max(0, normal.Dot(toLight));
            double shadow = ctx.ShadowAt(world[Math.Min(i, world.Count - 1)], element, owner);
            return Math.Clamp(0.85 * (1 - diffuse) + shadowWeight * shadow + bias, 0, 1);
        };
    }

    /// <summary>
    /// Shades a polygon in the current style: tonal hatching (dashed single direction, or engraving cross
    /// hatching) and, when enabled, solid fills of its darkest zones. <paramref name="angle"/> is only used by the
    /// engraving style (or with <paramref name="keepAngle"/>, e.g. bark lines along a trunk): otherwise the dashed
    /// style keeps the single plate-wide direction of the STANDARD drawings.
    /// </summary>
    public static void Hatch(RenderContext ctx, DepthItem item, Polygon poly, Func<Vec2, double> tone,
                             double spacingFactor = 1, double? angle = null, uint seed = 1, double fillBias = 0,
                             bool keepAngle = false)
    {
        var o = ctx.Options;
        if (poly.Count < 3 || !o.Shading) return;
        double spacing = o.HatchSpacing * spacingFactor;
        var field = new Hatching.ToneField(poly, tone, spacing);
        if (o.Hatch == HatchStyle.Dashed)
            item.AddRange(Hatching.Dashed(field, spacing * 0.9, keepAngle && angle is { } a ? a : o.HatchAngle, seed), StrokeKind.Hatch);
        else
            item.AddRange(Hatching.Tone(field, spacing, angle ?? o.HatchAngle), StrokeKind.Hatch);
        if (o.ShadowFills)
            item.Fills.AddRange(Hatching.Regions(field, Math.Clamp(o.FillThreshold + fillBias, 0.3, 0.99)));
    }

    /// <summary>Closed polygon of a tube (left side, then right side reversed).</summary>
    public static Polygon TubePolygon(List<Vec2> left, List<Vec2> right)
    {
        var pts = new List<Vec2>(left);
        for (int i = right.Count - 1; i >= 0; i--) pts.Add(right[i]);
        return new Polygon(pts);
    }
}
