using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;

namespace ProceduralFlora.Rendering;

/// <summary>Independent graphic convention for the plan portion of a plate.</summary>
public enum PlanStyle
{
    /// <summary>Use the selected drawing style unchanged.</summary>
    Inherit = 0,
    /// <summary>Visible crown silhouette and exposed structural outlines.</summary>
    CrownOutline = 1,
    /// <summary>Crown outline with projected structural branch axes.</summary>
    CrownAndBranches = 2,
    /// <summary>Projected structural branch axes without the crown for supported woody plants.</summary>
    BranchSkeleton = 3,
    /// <summary>Visible crown outline with clipped short stipple marks.</summary>
    Stippled = 4,
    /// <summary>Visible crown outline with original botanical surface details.</summary>
    BotanicalTexture = 5,
}

/// <summary>Plan-only rendering policy. Symbols are derived from the generated scene, never from a generic circular envelope.</summary>
public static class PlanSymbols
{
    /// <summary>Resolves an independent plan convention without changing saved preferences or non-plan views.</summary>
    /// <param name="options">Requested appearance.</param>
    /// <param name="view">Single-view projection.</param>
    /// <returns>Effective appearance; independent symbols suppress tonal shading and retain continuous boundaries.</returns>
    public static RenderOptions Resolve(RenderOptions options, ViewKind view)
    {
        if (!Enum.IsDefined(options.PlanStyle)) throw new ArgumentOutOfRangeException(nameof(options));
        DrawingStyles.Validate(options.DrawingStyle);
        if (options.PlanStyle == PlanStyle.Inherit) return DrawingStyles.ResolveAppearance(options);
        if (view != ViewKind.Plan) return DrawingStyles.ResolveAppearance(options with { PlanStyle = PlanStyle.Inherit });
        return options with { DrawingStyle = DrawingStyle.BotanicalDetailed, OutlineStyle = OutlineStyle.ContinuousSilhouette,
            LostEdges = 0, Shading = false, Shadows = false, ShadowFills = false,
            TextureDensity = options.PlanStyle == PlanStyle.BotanicalTexture ? options.TextureDensity : 0 };
    }

    /// <summary>Returns true for conventions displaying real branch axes as a diagrammatic overlay.</summary>
    /// <param name="style">Selected plan convention.</param>
    /// <returns>Whether a structural overlay is requested.</returns>
    public static bool ShowsBranches(PlanStyle style) => style is PlanStyle.CrownAndBranches or PlanStyle.BranchSkeleton;

    /// <summary>Retains the external foliage boundary and exposed structural outlines, optionally retaining detail marks.</summary>
    /// <param name="item">Resolved depth item; its occluders are not modified.</param>
    /// <param name="style">Independent plan convention.</param>
    public static void Filter(DepthItem item, PlanStyle style)
    {
        item.Strokes.RemoveAll(s => s.Boundary == BoundaryRole.Internal ||
            (s.Kind != StrokeKind.Outline && !(style == PlanStyle.BotanicalTexture && s.Kind == StrokeKind.Detail)));
    }

    /// <summary>Builds a bounded, deterministic array of fine pen strokes clipped to an actual foliage polygon.</summary>
    /// <param name="polygon">Original projected foliage boundary.</param>
    /// <param name="paperScale">Scene-relative paper scale.</param>
    /// <param name="density">Requested texture density; zero disables marks.</param>
    /// <returns>Short open pen strokes, not raster pixels or filled circles.</returns>
    public static List<Stroke> Stipples(Polygon polygon, double paperScale, double density)
    {
        var result = new List<Stroke>();
        var b = polygon.Bounds;
        if (polygon.Count < 3 || b.IsEmpty || b.Width <= 0 || b.Height <= 0 || density <= 0 || paperScale <= 0) return result;
        double step = Math.Max(1.7 * paperScale / Math.Sqrt(Math.Min(density, 2)), Math.Max(b.Width, b.Height) / 16);
        int nx = Math.Clamp((int)Math.Ceiling(b.Width / step), 1, 16);
        int ny = Math.Clamp((int)Math.Ceiling(b.Height / step), 1, 16);
        double len = 0.18 * paperScale;
        for (int y = 0; y < ny; y++)
        for (int x = 0; x < nx; x++)
        {
            WorkCancellation.Check();
            double dx = 0.5 + 0.22 * Math.Sin(x * 13.7 + y * 7.3);
            double dy = 0.5 + 0.22 * Math.Cos(x * 5.1 + y * 11.9);
            var p = new Vec2(b.MinX + (x + dx) * b.Width / nx, b.MinY + (y + dy) * b.Height / ny);
            if (!polygon.Contains(p)) continue;
            foreach (var line in Clip.Inside([p - new Vec2(len / 2, 0), p + new Vec2(len / 2, 0)], polygon))
                result.Add(new Stroke(line, StrokeKind.Detail));
        }
        return result;
    }
}
