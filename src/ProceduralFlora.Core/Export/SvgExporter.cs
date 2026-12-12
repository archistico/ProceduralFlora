using System.Globalization;
using System.Security;
using System.Text;
using System.Xml;
using ProceduralFlora.Rendering;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Export;

/// <summary>Physical page layout and pen settings for vector SVG output.</summary>
public sealed record SvgOptions
{
    /// <summary>Page width in millimetres before automatic orientation.</summary>
    public double PageWidthMm { get; init; } = 297;
    /// <summary>Page height in millimetres before automatic orientation.</summary>
    public double PageHeightMm { get; init; } = 210;
    /// <summary>Content margin in millimetres on every edge.</summary>
    public double MarginMm { get; init; } = 15;
    /// <summary>Reserves space for the title and subtitle when present.</summary>
    public bool ShowTitle { get; init; } = true;
    /// <summary>Turns the page to portrait for tall plates (a stacked sheet, a single conifer...).</summary>
    public bool AutoOrient { get; init; } = true;
    /// <summary>Draws a rectangular page frame inside the paper edge.</summary>
    public bool Frame { get; init; } = false;
    /// <summary>Reorders strokes to reduce pen-up travel on plotters.</summary>
    public bool OptimizeForPlotter { get; init; } = true;
    /// <summary>CSS colour used for strokes and labels.</summary>
    public string Ink { get; init; } = "#1c1b19";
    /// <summary>Background colour, or null for transparent paper.</summary>
    public string? Paper { get; init; } = "#f6f2e8";
    /// <summary>Neutral fill colour used for all optional solid shadow regions, including cast shadows.</summary>
    public string ShadowFill { get; init; } = "#b8b8b8";
    /// <summary>Fill colour of the optional architectural scale figure shown beside elevation views.</summary>
    public string ScaleFigureFill { get; init; } = "#000000";

    /// <summary>Optional positive denominator of a fixed physical print scale; null fits the drawing to the page.</summary>
    public double? FixedScaleDenominator { get; init; }
    /// <summary>Prints the calculated scale in the subtitle area, if the title is enabled.</summary>
    public bool ShowScale { get; init; }
    /// <summary>Whether to emit solid surface and shadow fills.</summary>
    public bool IncludeFills { get; init; } = true;
    /// <summary>Sorts independently within each emitted pen layer instead of across different pens.</summary>
    public bool SortWithinLayers { get; init; }
    /// <summary>Optional uniform physical pen width in millimetres for all stroke kinds.</summary>
    public double? UniformPenWidthMm { get; init; }

    /// <summary>Maps a stroke kind to its printed pen width.</summary>
    /// <param name="kind">Semantic stroke kind.</param>
    /// <returns>Width in millimetres.</returns>
    public static double PenWidthMm(StrokeKind kind) => kind switch
    {
        StrokeKind.Outline => 0.35,
        StrokeKind.InternalOutline => 0.28,
        StrokeKind.Ground => 0.4,
        StrokeKind.Detail => 0.25,
        StrokeKind.Hatch => 0.22,
        _ => 0.18,
    };
}

/// <summary>Writes a plate as a plotter-friendly SVG: one Inkscape layer per stroke kind, sizes in millimetres.</summary>
public static class SvgExporter
{
    /// <summary>Formats a physical SVG value in millimetres using invariant culture.</summary>
    /// <param name="v">Numeric value to format.</param>
    /// <returns>Decimal text with up to three fractional digits.</returns>
    private static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>Escapes XML text and attributes, replacing characters forbidden by XML 1.0.</summary>
    /// <param name="value">Unescaped text or attribute value.</param>
    /// <returns>XML-safe text, retaining valid supplementary Unicode characters.</returns>
    private static string XmlText(string value)
    {
        var clean = new StringBuilder(value.Length);
        foreach (var rune in value.EnumerateRunes())
        {
            if (rune.IsBmp && !XmlConvert.IsXmlChar((char)rune.Value)) clean.Append('\uFFFD');
            else clean.Append(rune.ToString());
        }
        return SecurityElement.Escape(clean.ToString())!;
    }

    /// <summary>Returns the minimum fixed print-scale denominator that fits the same bounds, margins, title and orientation as Export.</summary>
    /// <param name="plate">Rendered drawing.</param>
    /// <param name="options">Page settings; existing fixed scale does not affect the minimum.</param>
    /// <returns>Minimum positive denominator for fixed-scale export.</returns>
    public static double MinimumScaleDenominator(Plate plate, SvgOptions? options = null)
    {
        var layout = ResolveLayout(plate, (options ?? new SvgOptions()) with { FixedScaleDenominator = 1 });
        return layout.MinimumDenominator;
    }

    private static (SvgOptions Options, BBox Bounds, double AvailableWidth, double AvailableHeight, double FitScale, double TitleSpace, double MinimumDenominator)
        ResolveLayout(Plate plate, SvgOptions o)
    {
        var b = plate.Bounds;
        if (o.FixedScaleDenominator is not null && o.IncludeFills)
            foreach (var fill in plate.Fills) b = b.Union(fill.Shape.Bounds);
        if (!double.IsFinite(o.PageWidthMm) || !double.IsFinite(o.PageHeightMm) ||
            !double.IsFinite(o.MarginMm) || o.MarginMm < 0 || o.PageWidthMm <= 0 || o.PageHeightMm <= 0 ||
            (o.FixedScaleDenominator is double d && (!double.IsFinite(d) || d <= 0)) ||
            (o.UniformPenWidthMm is double pen && (!double.IsFinite(pen) || pen <= 0)))
            throw new ArgumentOutOfRangeException("options", "Invalid physical page, scale or pen width.");
        double titleSpace = o.ShowTitle && plate.Title.Length > 0 ? 12 : 0;
        double Fit(double w, double h) => Math.Min((w - 2 * o.MarginMm) / Math.Max(b.Width, 1e-6),
            (h - 2 * o.MarginMm - titleSpace) / Math.Max(b.Height, 1e-6));
        bool tall = b.Height > b.Width * 1.15, wide = o.PageWidthMm > o.PageHeightMm;
        // Preserve the original auto-orientation for fit-to-page exports. A fixed scale tries the better orientation.
        if (o.AutoOrient && (o.FixedScaleDenominator is null ? tall == wide :
            Fit(o.PageHeightMm, o.PageWidthMm) > Fit(o.PageWidthMm, o.PageHeightMm)))
            o = o with { PageWidthMm = o.PageHeightMm, PageHeightMm = o.PageWidthMm, AutoOrient = false };
        double availW = o.PageWidthMm - 2 * o.MarginMm;
        double availH = o.PageHeightMm - 2 * o.MarginMm - titleSpace;
        if (availW <= 0 || availH <= 0) throw new ArgumentOutOfRangeException("options", "Margins and title leave no drawable page.");
        double fitScale = Fit(o.PageWidthMm, o.PageHeightMm);
        return (o, b, availW, availH, fitScale, titleSpace, 1000 / (fitScale * Plate.UnitsPerMeter));
    }

    private static string ScaleError(SvgOptions o, double minimum)
    {
        var (w, h) = (Math.Max(o.PageWidthMm, o.PageHeightMm), Math.Min(o.PageWidthMm, o.PageHeightMm));
        string paper = (w, h) switch { (594, 420) => "A2", (420, 297) => "A3", (297, 210) => "A4", _ => $"{F(w)} x {F(h)} mm" };
        int standard = new[] {20, 25, 50, 100, 200, 250, 500, 1000}.FirstOrDefault(n => n >= minimum);
        string suggestion = standard > 0 ? $"Use --scale {standard} or a larger --paper." : "Use --scale fit, a larger denominator or a larger --paper.";
        return $"Scale 1:{F(o.FixedScaleDenominator!.Value)} does not fit {paper} (minimum 1:{F(Math.Ceiling(minimum))}). {suggestion}";
    }

    /// <summary>Serializes a plate as a layered SVG fitted to the configured paper size.</summary>
    /// <param name="plate">Rendered vector plate.</param>
    /// <param name="options">Optional page, pen and plotter settings; defaults are used if null.</param>
    /// <returns>SVG document text; no file is written by this method.</returns>
    /// <param name="cancellationToken">Optional cooperative cancellation token for serialization and sorting.</param>
    public static string Export(Plate plate, SvgOptions? options = null, CancellationToken cancellationToken = default)
    {
        using var operation = WorkCancellation.Enter(cancellationToken);
        var o = options ?? new SvgOptions();
        var layout = ResolveLayout(plate, o);
        o = layout.Options;
        var b = layout.Bounds;
        double availW = layout.AvailableWidth, availH = layout.AvailableHeight, fitScale = layout.FitScale;
        double titleSpace = layout.TitleSpace;
        double scale = o.FixedScaleDenominator is double fixedScale ? 1000 / (fixedScale * Plate.UnitsPerMeter) : fitScale;
        if (!double.IsFinite(scale) || scale <= 0 || scale > fitScale * (1 + 1e-10))
            throw new InvalidOperationException(o.FixedScaleDenominator is not null
                ? ScaleError(o, layout.MinimumDenominator) : "Drawing does not fit the paper.");
        double ox = o.MarginMm + (availW - b.Width * scale) / 2 - b.MinX * scale;
        double oy = o.MarginMm + (availH - b.Height * scale) / 2 - b.MinY * scale;

        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:inkscape=\"http://www.inkscape.org/namespaces/inkscape\" ");
        sb.AppendLine($"width=\"{F(o.PageWidthMm)}mm\" height=\"{F(o.PageHeightMm)}mm\" viewBox=\"0 0 {F(o.PageWidthMm)} {F(o.PageHeightMm)}\">");
        sb.AppendLine($"<!-- Procedural Flora | scale 1:{F(1000 / (scale * Plate.UnitsPerMeter))} -->");
        if (o.Paper is not null)
            sb.AppendLine($"<rect width=\"100%\" height=\"100%\" fill=\"{XmlText(o.Paper)}\"/>");

        if (o.IncludeFills && plate.Fills.Count > 0)
        {
            // painted in order (painter's algorithm): paper surfaces hide the fills of what is behind them; the entire fills layer stays below all stroke layers
            sb.AppendLine("<g inkscape:groupmode=\"layer\" inkscape:label=\"Fills\" id=\"fills\" stroke=\"none\">");
            foreach (var f in plate.Fills)
            {
                WorkCancellation.Check();
                string color = f.Kind switch
                {
                    FillKind.Surface => o.Paper ?? "#ffffff",
                    FillKind.Shade => o.ShadowFill,
                    FillKind.CastShadow => o.ShadowFill,
                    FillKind.ScaleFigure => o.ScaleFigureFill,
                    _ => o.ShadowFill,
                };
                sb.Append("<path fill=\"").Append(XmlText(color)).Append('"');
                if (f.Kind == FillKind.ScaleFigure) sb.Append(" fill-rule=\"evenodd\" data-kind=\"scale-figure\"");
                else if (f.Holes.Count > 0) sb.Append(" fill-rule=\"evenodd\"");
                sb.Append(" d=\"");
                foreach (var ring in new[] { f.Shape }.Concat(f.Holes))
                {
                    var pts = ring.Points;
                    for (int i = 0; i < pts.Length; i++)
                        sb.Append(i == 0 ? "M" : "L").Append(F(pts[i].X * scale + ox)).Append(',').Append(F(pts[i].Y * scale + oy));
                    sb.Append('Z');
                }
                sb.AppendLine("\"/>");
            }
            sb.AppendLine("</g>");
        }

        var strokes = o.OptimizeForPlotter && !o.SortWithinLayers ? StrokeSorter.Sort(plate.Strokes) : plate.Strokes;
        foreach (var kind in Enum.GetValues<StrokeKind>())
        {
            var layer = strokes.Where(s => s.Kind == kind).ToList();
            if (layer.Count == 0) continue;
            if (o.OptimizeForPlotter && o.SortWithinLayers) layer = StrokeSorter.Sort(layer);
            sb.AppendLine($"<g inkscape:groupmode=\"layer\" inkscape:label=\"{kind}\" id=\"{kind.ToString().ToLowerInvariant()}\" fill=\"none\" stroke=\"{XmlText(o.Ink)}\" stroke-width=\"{F(o.UniformPenWidthMm ?? SvgOptions.PenWidthMm(kind))}\" stroke-linecap=\"round\" stroke-linejoin=\"round\">");
            foreach (var s in layer)
            {
                WorkCancellation.Check();
                sb.Append("<polyline points=\"");
                for (int i = 0; i < s.Points.Count; i++)
                {
                    var p = s.Points[i];
                    if (i > 0) sb.Append(' ');
                    sb.Append(F(p.X * scale + ox)).Append(',').Append(F(p.Y * scale + oy));
                }
                sb.AppendLine("\"/>");
            }
            sb.AppendLine("</g>");
        }

        if (plate.Labels.Count > 0)
        {
            sb.AppendLine($"<g inkscape:groupmode=\"layer\" inkscape:label=\"Labels\" id=\"labels\" fill=\"{XmlText(o.Ink)}\" font-family=\"Georgia, 'Times New Roman', serif\">");
            foreach (var l in plate.Labels)
            {
                WorkCancellation.Check();
                double x = l.Position.X * scale + ox, y = l.Position.Y * scale + oy;
                string anchor = l.Anchor switch { TextAnchor.Start => "start", TextAnchor.End => "end", _ => "middle" };
                string rotate = Math.Abs(l.Rotation) > 1e-6 ? $" transform=\"rotate({F(l.Rotation)} {F(x)} {F(y)})\"" : "";
                string italic = l.Italic ? " font-style=\"italic\"" : "";
                sb.AppendLine($"<text x=\"{F(x)}\" y=\"{F(y)}\" font-size=\"{F(l.Size * scale / 0.7)}\" text-anchor=\"{anchor}\" letter-spacing=\"{F(l.Size * scale * 0.05)}\"{italic}{rotate}>{XmlText(l.Text)}</text>");
            }
            sb.AppendLine("</g>");
        }

        if (o.Frame)
            sb.AppendLine($"<rect x=\"{F(o.MarginMm / 2)}\" y=\"{F(o.MarginMm / 2)}\" width=\"{F(o.PageWidthMm - o.MarginMm)}\" height=\"{F(o.PageHeightMm - o.MarginMm)}\" fill=\"none\" stroke=\"{XmlText(o.Ink)}\" stroke-width=\"0.35\"/>");

        if (titleSpace > 0)
        {
            double ty = o.PageHeightMm - o.MarginMm - 2;
            sb.AppendLine($"<g inkscape:groupmode=\"layer\" inkscape:label=\"Text\" fill=\"{XmlText(o.Ink)}\" font-family=\"Georgia, 'Times New Roman', serif\" text-anchor=\"middle\">");
            sb.AppendLine($"<text x=\"{F(o.PageWidthMm / 2)}\" y=\"{F(ty - 4.5)}\" font-size=\"5\" font-style=\"italic\">{XmlText(plate.Title)}</text>");
            string subtitle = plate.Subtitle.ToUpperInvariant();
            if (o.ShowScale) subtitle += (subtitle.Length == 0 ? "" : " | ") + "1:" + F(1000 / (scale * Plate.UnitsPerMeter));
            if (subtitle.Length > 0)
                sb.AppendLine($"<text x=\"{F(o.PageWidthMm / 2)}\" y=\"{F(ty + 1)}\" font-size=\"2.6\" letter-spacing=\"0.4\">{XmlText(subtitle)}</text>");
            sb.AppendLine("</g>");
        }
        sb.AppendLine("</svg>");
        WorkCancellation.Check();
        return sb.ToString();
    }
}
