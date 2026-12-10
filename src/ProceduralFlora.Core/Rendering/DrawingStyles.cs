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
    /// <summary>Organic architectural sketch with selective hatching and world-space contact shading.</summary>
    OrganicSketch = 3,
    /// <summary>Architectural engraving with geometry-oriented hatch layers and spatial contact tone.</summary>
    ArchitecturalEngraving = 4,
    /// <summary>Graphic facets inside organic foliage boundaries with local tonal hatching.</summary>
    FacetedSketch = 5,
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
        DrawingStyle.BotanicalDetailed or DrawingStyle.ArchitecturalOutline or DrawingStyle.OrganicSketch or DrawingStyle.ArchitecturalEngraving or DrawingStyle.FacetedSketch => shadow,
        DrawingStyle.DepthStudy => shadow + 0.6 * shadow * (1 - shadow),
        _ => throw new ArgumentOutOfRangeException(nameof(style)),
    };

    /// <summary>Resolves style-specific appearance once per single view, leaving saved controls untouched.</summary>
    /// <param name="options">Requested drawing options before scene scaling.</param>
    /// <returns>Original options for the first two styles, or an adjusted architectural appearance.</returns>
    /// <remarks>The grouped architectural styles use continuous boundaries with no artistic lost edges. Ground, dimensions and Modulor remain independent.
    /// Destination profiles may still change page, pen and other non-overridden options.</remarks>
    public static RenderOptions ResolveAppearance(RenderOptions options)
    {
        Validate(options.DrawingStyle);
        return options.DrawingStyle switch
        {
            DrawingStyle.ArchitecturalOutline => options with { Shading = false, Shadows = false, ShadowFills = false,
                OutlineStyle = OutlineStyle.ContinuousSilhouette, LostEdges = 0, HatchSpacing = 1.1, TextureDensity = options.TextureDensity * 0.45 },
            DrawingStyle.OrganicSketch => options with { OutlineStyle = OutlineStyle.ContinuousSilhouette,
                LostEdges = 0, TextureDensity = options.TextureDensity * 0.75 },
            DrawingStyle.ArchitecturalEngraving or DrawingStyle.FacetedSketch => options with { Hatch = HatchStyle.Engraving,
                OutlineStyle = OutlineStyle.ContinuousSilhouette, LostEdges = 0 },
            _ => options,
        };
    }

    /// <summary>Whether the style groups nearby organic foliage without merging its occluders.</summary>
    /// <param name="style">Selected drawing style.</param>
    /// <returns>True for the two spatially grouped architectural styles.</returns>
    public static bool GroupsFoliage(DrawingStyle style) => style is DrawingStyle.ArchitecturalOutline or DrawingStyle.OrganicSketch;

    /// <summary>Whether the style uses world-space contact shading.</summary>
    /// <param name="style">Selected drawing style.</param>
    /// <returns>True for Organic Sketch, Architectural Engraving and Faceted Sketch.</returns>
    public static bool UsesContact(DrawingStyle style) => style is DrawingStyle.OrganicSketch or DrawingStyle.ArchitecturalEngraving or DrawingStyle.FacetedSketch;

    /// <summary>Combines lighting, directional shadow and proximity for the engraving style.</summary>
    /// <param name="diffuse">Lambert cosine in [0,1].</param>
    /// <param name="shadow">Directional shadow in [0,1].</param>
    /// <param name="contact">World-space contact proxy in [0,1].</param>
    /// <returns>Clamped darkness; no camera-distance term.</returns>
    public static double EngravingTone(double diffuse, double shadow, double contact) =>
        Math.Clamp(0.78 * (1 - diffuse) + 0.48 * shadow + 0.35 * contact, 0, 1);

    /// <summary>Combines surface orientation, directional shadow and local proximity into sketch tone.</summary>
    /// <param name="diffuse">Clamped Lambert cosine, zero to one.</param>
    /// <param name="shadow">Directional shadow strength, zero to one.</param>
    /// <param name="contact">World-space contact proxy, zero to one.</param>
    /// <returns>Darkness in [0,1]; no camera-depth term.</returns>
    public static double OrganicTone(double diffuse, double shadow, double contact) =>
        Math.Clamp(0.65 * (1 - diffuse) + 0.48 * shadow + 0.35 * contact, 0, 1);

    /// <summary>Reserves light paper and limits dense hatching without changing surface geometry.</summary>
    /// <param name="tone">Unmapped surface darkness in [0,1].</param>
    /// <returns>Zero through 0.35; smoothly increasing to one in the darkest regions.</returns>
    public static double OrganicHatchTone(double tone)
    {
        double t = Math.Clamp((tone - 0.35) / 0.65, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Assigns the lighter pen category to already classified visible internal foliage boundaries.</summary>
    /// <param name="style">Selected drawing style.</param>
    /// <param name="stroke">Visible stroke after clipping and cleanup; its vertices are never mutated.</param>
    /// <returns>The original stroke, or a new stroke with identical vertices and boundary role.</returns>
    /// <remarks>Unclassified structural outlines, silhouettes, texture, hatching and annotations retain their categories.</remarks>
    public static Stroke StyleStroke(DrawingStyle style, Stroke stroke) =>
        (style is DrawingStyle.DepthStudy or DrawingStyle.ArchitecturalOutline or DrawingStyle.OrganicSketch or DrawingStyle.ArchitecturalEngraving or DrawingStyle.FacetedSketch) && stroke.Kind == StrokeKind.Outline && stroke.Boundary == BoundaryRole.Internal
            ? new Stroke(stroke.Points, StrokeKind.InternalOutline, stroke.Boundary)
            : stroke;
}
