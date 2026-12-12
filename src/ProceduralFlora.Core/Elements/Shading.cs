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
    /// <param name="ctx">Effective view and lighting context.</param>
    /// <param name="axis">Nonempty projected centreline samples.</param>
    /// <param name="left">Projected left edge with one corresponding point per axis sample.</param>
    /// <param name="radius">Corresponding radii in world units.</param>
    /// <param name="world">Nonempty world-space centreline for shadow queries.</param>
    /// <param name="element">Caster owner to exclude from self-shadow queries.</param>
    /// <param name="owner">Sub-element identifier.</param>
    /// <param name="shadowWeight">Multiplier of the cast-shadow contribution.</param>
    /// <param name="bias">Additive darkness adjustment before clamping.</param>
    /// <returns>Function mapping a projected point to darkness in [0,1].</returns>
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
    /// hatching) and, when enabled, solid fills of its darkest zones. Architectural Engraving uses a local projected
    /// axis instead. <paramref name="angle"/> is only used by the legacy engraving mode (or with <paramref name="keepAngle"/>, e.g. bark lines along a trunk): otherwise the dashed
    /// style keeps the single plate-wide direction of the STANDARD drawings.
    /// </summary>
    /// <param name="ctx">Current camera, lighting and appearance.</param>
    /// <param name="item">Depth item receiving hatch strokes and optional fills.</param>
    /// <param name="poly">Region to clip.</param>
    /// <param name="tone">Darkness evaluator in projected coordinates.</param>
    /// <param name="spacingFactor">Multiplier of effective hatch spacing.</param>
    /// <param name="angle">Legacy engraving orientation override.</param>
    /// <param name="seed">Deterministic dash seed.</param>
    /// <param name="fillBias">Offset to the solid fill threshold.</param>
    /// <param name="keepAngle">Whether dashed hatching honors the supplied angle.</param>
    /// <param name="engravingAngle">Optional projected structural axis for Architectural Engraving; otherwise use polygon principal axis.</param>
    /// <param name="facetSurface">Whether this region is a foliage mass or spray eligible for graphical facets.</param>
    public static void Hatch(RenderContext ctx, DepthItem item, Polygon poly, Func<Vec2, double> tone,
                             double spacingFactor = 1, double? angle = null, uint seed = 1, double fillBias = 0,
                             bool keepAngle = false, double? engravingAngle = null, bool facetSurface = false)
    {
        var o = ctx.Options;
        if (poly.Count < 3 || !o.Shading) return;
        double spacing = o.HatchSpacing * spacingFactor;
        bool organic = o.DrawingStyle == DrawingStyle.OrganicSketch;
        if (organic) spacing *= 1.15;
        if (o.DrawingStyle == DrawingStyle.FacetedSketch && facetSurface)
        {
            double axis = engravingAngle ?? EngravingHatch.PrincipalAngle(poly, o.HatchAngle);
            var facets = FacetedHatch.Build(poly, tone, spacing, axis);
            if (facets.Count > 0)
            {
                foreach (var facet in facets)
                    item.AddRange(FacetedHatch.Lines(poly, facet, spacing), StrokeKind.Hatch);
                item.AddRange(FacetedHatch.Seams(poly, facets, spacing), StrokeKind.InternalOutline);
                // Preserve continuous shadow fills underneath the graphic facets.
                if (o.ShadowFills)
                    item.Fills.AddRange(Hatching.Regions(new Hatching.ToneField(poly, tone, spacing), Math.Clamp(o.FillThreshold + fillBias, 0.3, 0.99)));
                return;
            }
        }
        var field = new Hatching.ToneField(poly, organic ? p => DrawingStyles.OrganicHatchTone(tone(p)) : tone, spacing);
        if (o.DrawingStyle is DrawingStyle.ArchitecturalEngraving or DrawingStyle.FacetedSketch)
        {
            double local = engravingAngle ?? EngravingHatch.PrincipalAngle(poly, o.HatchAngle);
            item.AddRange(EngravingHatch.Lines(field, spacing, local), StrokeKind.Hatch);
        }
        else if (o.Hatch == HatchStyle.Dashed)
            item.AddRange(Hatching.Dashed(field, spacing * 0.9, keepAngle && angle is { } a ? a : o.HatchAngle, seed), StrokeKind.Hatch);
        else
            item.AddRange(Hatching.Tone(field, spacing, angle ?? o.HatchAngle), StrokeKind.Hatch);
        if (o.ShadowFills)
            item.Fills.AddRange(Hatching.Regions(field, Math.Clamp(o.FillThreshold + fillBias, 0.3, 0.99)));
    }

    /// <summary>Closed polygon of a tube (left side, then right side reversed).</summary>
    /// <param name="left">Left edge in axis traversal order.</param>
    /// <param name="right">Right edge in the same traversal order.</param>
    /// <returns>Implicitly closed polygon joining the two sides.</returns>
    public static Polygon TubePolygon(List<Vec2> left, List<Vec2> right)
    {
        var pts = new List<Vec2>(left);
        for (int i = right.Count - 1; i >= 0; i--) pts.Add(right[i]);
        return new Polygon(pts);
    }
}
