namespace ProceduralFlora.Rendering;

/// <summary>Visual interpretation of a generated scene, independent of its morphology and export destination.</summary>
public enum DrawingStyle
{
    /// <summary>Original botanical linework and tonal response; preserves the previous rendering contract.</summary>
    BotanicalDetailed = 0,
    /// <summary>Experimental depth study: stronger partial cast shadows and lighter classified internal boundaries.</summary>
    DepthStudy = 1,
    /// <summary>Architectural line drawing: spatially grouped foliage, sparse texture and no tonal hatching.</summary>
    ArchitecturalOutline = 2,
}

/// <summary>Shared drawing-style policies; these never regenerate or reposition botanical elements.</summary>
public static class DrawingStyles
{
    /// <summary>Validates that the requested style has an implemented policy.</summary>
    /// <param name="style">Style selected by the caller.</param>
    /// <exception cref="ArgumentOutOfRangeException">The style is not implemented.</exception>
    public static void Validate(DrawingStyle style)
    {
        if (!Enum.IsDefined(style)) throw new ArgumentOutOfRangeException(nameof(style));
    }

    /// <summary>Adjusts an already evaluated world-space shadow without inventing a shadow at a lit point.</summary>
    /// <param name="style">Selected drawing style.</param>
    /// <param name="shadow">Physical approximation from the caster index, between zero and one.</param>
    /// <returns>Unchanged botanical response, or a monotone contrast enhancement in the depth study.</returns>
    /// <remarks>The depth study adds 0.6*s*(1-s), at most 0.15. This is a tonal policy, not a new light transport model.
    /// Camera depth alone must not determine shadow strength.</remarks>
    public static double ShadowStrength(DrawingStyle style, double shadow) => style switch
    {
        DrawingStyle.BotanicalDetailed or DrawingStyle.ArchitecturalOutline => shadow,
        DrawingStyle.DepthStudy => shadow + 0.6 * shadow * (1 - shadow),
        _ => throw new ArgumentOutOfRangeException(nameof(style)),
    };

    /// <summary>Resolves style-specific appearance once per single view, leaving saved controls untouched.</summary>
    /// <param name="options">Requested drawing options before scene scaling.</param>
    /// <returns>Original options for existing styles, or an unshaded, sparse-texture outline configuration.</returns>
    /// <remarks>Outline uses continuous boundaries with no artistic lost edges. Ground, dimensions and Modulor remain independent.
    /// Destination profiles may still change page, pen and other non-overridden options.</remarks>
    public static RenderOptions ResolveAppearance(RenderOptions options)
    {
        Validate(options.DrawingStyle);
        return options.DrawingStyle == DrawingStyle.ArchitecturalOutline
            ? options with { Shading = false, Shadows = false, ShadowFills = false,
                OutlineStyle = OutlineStyle.ContinuousSilhouette, LostEdges = 0, HatchSpacing = 1.1, TextureDensity = options.TextureDensity * 0.45 }
            : options;
    }

    /// <summary>Assigns the lighter pen category to already classified visible internal foliage boundaries.</summary>
    /// <param name="style">Selected drawing style.</param>
    /// <param name="stroke">Visible stroke after clipping and cleanup; its vertices are never mutated.</param>
    /// <returns>The original stroke, or a new stroke with identical vertices and boundary role.</returns>
    /// <remarks>Unclassified structural outlines, silhouettes, texture, hatching and annotations retain their categories.</remarks>
    public static Stroke StyleStroke(DrawingStyle style, Stroke stroke) =>
        (style is DrawingStyle.DepthStudy or DrawingStyle.ArchitecturalOutline) && stroke.Kind == StrokeKind.Outline && stroke.Boundary == BoundaryRole.Internal
            ? new Stroke(stroke.Points, StrokeKind.InternalOutline, stroke.Boundary)
            : stroke;
}
