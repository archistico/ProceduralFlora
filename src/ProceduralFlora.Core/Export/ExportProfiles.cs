using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Export;

/// <summary>Destination-specific rendering and serialization policy; Custom preserves the original workflow.</summary>
public enum ExportProfile
{
    /// <summary>Current view and user drawing settings without destination overrides.</summary>
    Custom,
    /// <summary>Reduced decorative detail, closed visible outlines and metre-based DXF.</summary>
    Cad,
    /// <summary>Unfilled linework without text, with pen-layer ordering in SVG.</summary>
    Plotter,
    /// <summary>Engraving hatching and solid shadow fills for visual illustration.</summary>
    Illustration,
    /// <summary>Adult elevation and plan with dimensions and an SVG page frame.</summary>
    ArchitecturalPlate,
}

/// <summary>ISO paper formats in landscape orientation before optional automatic rotation.</summary>
public enum ExportPaper
{
    /// <summary>Uses the paper size selected by the export profile.</summary>
    Default,
    /// <summary>ISO A4 sheet (210 by 297 mm).</summary>
    A4,
    /// <summary>ISO A3 sheet (297 by 420 mm).</summary>
    A3,
    /// <summary>ISO A2 sheet (420 by 594 mm).</summary>
    A2,
}

/// <summary>Resolved export configuration, independent of desktop controls and persistent presets.</summary>
/// <param name="Profile">Requested destination.</param>
/// <param name="Configuration">Effective generation, view and drawing snapshot.</param>
/// <param name="Svg">Page and SVG serialization settings.</param>
/// <param name="IncludeDxfTitle">Whether the DXF includes the descriptive title.</param>
public sealed record ExportPlan(ExportProfile Profile, PlateConfiguration Configuration, SvgOptions Svg, bool IncludeDxfTitle)
{
    /// <summary>Renders a fresh export-only scene from the resolved configuration.</summary>
    /// <param name="token">Cooperative cancellation token for generation and rendering.</param>
    /// <returns>Vector plate prepared for the selected destination.</returns>
    public Plate Render(CancellationToken token = default)
    {
        var scene = FloraFactory.Create(Configuration.Settings, token);
        var plate = SceneRenderer.Render(scene, Camera.For(Configuration.View, Configuration.Azimuth),
            Configuration.EffectiveOptions, cancellationToken: token);
        return PreparePlate(plate);
    }

    /// <summary>Removes text and annotation strokes for pen-only output without changing source geometry.</summary>
    /// <param name="plate">Rendered source plate.</param>
    /// <returns>Original plate for other profiles; a new stroke-only plate for Plotter.</returns>
    public Plate PreparePlate(Plate plate) => Profile == ExportProfile.Plotter
        ? new Plate(plate.Strokes.Where(s => s.Kind != StrokeKind.Annotation).ToList(),
            plate.Title, plate.Subtitle, plate.View, paperScale: plate.PaperScale, bounds: plate.Bounds)
        : plate;
}

/// <summary>Single source of profile defaults for the desktop and command-line export workflows.</summary>
public static class ExportProfiles
{
    /// <summary>Resolves destination, paper and print scale without mutating the source configuration.</summary>
    /// <param name="source">Generation, camera and appearance snapshot.</param>
    /// <param name="profile">Destination policy.</param>
    /// <param name="paper">Paper override; Default selects A3 for ArchitecturalPlate and A4 otherwise.</param>
    /// <param name="scaleDenominator">Positive denominator of the SVG print scale, or null for fit-to-page. DXF is always in metres.</param>
    /// <returns>Independent export plan with a cloned mutable generation settings object.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Unknown profile or paper, or nonpositive/nonfinite scale.</exception>
    public static ExportPlan Resolve(PlateConfiguration source, ExportProfile profile = ExportProfile.Custom,
        ExportPaper paper = ExportPaper.Default, double? scaleDenominator = null)
    {
        if (!Enum.IsDefined(profile)) throw new ArgumentOutOfRangeException(nameof(profile));
        if (!Enum.IsDefined(paper)) throw new ArgumentOutOfRangeException(nameof(paper));
        if (scaleDenominator is double denominator && (!double.IsFinite(denominator) || denominator <= 0))
            throw new ArgumentOutOfRangeException(nameof(scaleDenominator));
        var options = source.Options;
        DrawingStyles.Validate(options.DrawingStyle);
        if (!Enum.IsDefined(options.PlanStyle)) throw new ArgumentOutOfRangeException(nameof(source));
        DetailLevels.Validate(options.DetailLevel);
        var view = source.View;
        var svg = new SvgOptions();
        bool title = true;
        switch (profile)
        {
            case ExportProfile.Cad:
                options = options with { OutlineStyle = OutlineStyle.ClosedOutlines, Shading = false,
                    Shadows = false, ShadowFills = false, ShowGround = false, Dimensions = false, TextureDensity = 0 };
                svg = svg with { Paper = null, Ink = "#000000", ShowTitle = false, OptimizeForPlotter = false };
                title = false;
                break;
            case ExportProfile.Plotter:
                options = options with { OutlineStyle = OutlineStyle.ContinuousSilhouette, ShadowFills = false, Dimensions = false, ShowScaleFigure = false };
                svg = svg with { Paper = null, Ink = "#000000", ShowTitle = false, OptimizeForPlotter = true,
                    SortWithinLayers = true, UniformPenWidthMm = 0.25, IncludeFills = false };
                title = false;
                break;
            case ExportProfile.Illustration:
                options = options with { Hatch = HatchStyle.Engraving, Shading = true, ShadowFills = true };
                svg = svg with { OptimizeForPlotter = false };
                break;
            case ExportProfile.ArchitecturalPlate:
                view = ViewKind.Sheet;
                options = options with { Dimensions = true, ShowGround = true, OutlineStyle = OutlineStyle.ContinuousSilhouette,
                    Hatch = HatchStyle.Dashed, ShadowFills = false };
                svg = svg with { Paper = "#ffffff", Ink = "#000000", Frame = true, ShowScale = true, OptimizeForPlotter = false };
                break;
        }
        var effectivePaper = paper == ExportPaper.Default
            ? profile == ExportProfile.ArchitecturalPlate ? ExportPaper.A3 : ExportPaper.A4 : paper;
        var (width, height) = effectivePaper switch
        {
            ExportPaper.A4 => (297d, 210d),
            ExportPaper.A3 => (420d, 297d),
            ExportPaper.A2 => (594d, 420d),
            _ => throw new ArgumentOutOfRangeException(nameof(paper)),
        };
        return new ExportPlan(profile, new PlateConfiguration(source.Settings.Clone(), view, source.Azimuth, options),
            svg with { PageWidthMm = width, PageHeightMm = height, FixedScaleDenominator = scaleDenominator }, title);
    }
}
