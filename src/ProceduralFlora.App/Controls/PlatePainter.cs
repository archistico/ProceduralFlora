using System.Globalization;
using Avalonia;
using Avalonia.Media;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.App.Controls;

/// <summary>
/// Draws a <see cref="Plate"/> on any Avalonia <see cref="DrawingContext"/>.
/// Shared by the on-screen canvas, the gallery thumbnails and the PNG export.
/// </summary>
public static class PlatePainter
{
    /// <summary>Background brush shared by preview, thumbnails and PNG output.</summary>
    public static readonly IBrush Paper = new SolidColorBrush(Color.Parse("#F6F2E8"));
    /// <summary>Primary stroke and label brush.</summary>
    public static readonly IBrush Ink = new SolidColorBrush(Color.Parse("#1C1B19"));
    private static readonly IBrush InkSoft = new SolidColorBrush(Color.Parse("#6B665C"));
    /// <summary>Neutral grey brush used for all solid shadow fills, both local shading and cast shadows.</summary>
    private static readonly IBrush ShadowFill = new SolidColorBrush(Color.Parse("#B8B8B8"));

    /// <summary>Maps a semantic fill kind to the shared paper or neutral-shadow brush.</summary>
    /// <param name="kind">Fill category.</param>
    /// <returns>Shared brush for that category.</returns>
    private static IBrush FillBrush(FillKind kind) => kind switch
    {
        FillKind.Surface => Paper,
        FillKind.Shade => ShadowFill,
        FillKind.ScaleFigure => Brushes.Black,
        _ => ShadowFill,
    };

    /// <summary>Line weights in device-independent pixels at zoom 1.</summary>
    /// <param name="kind">Semantic stroke kind.</param>
    /// <returns>Pen width used for drawing.</returns>
    public static double PenPixels(StrokeKind kind) => kind switch
    {
        StrokeKind.Outline => 1.15,
        StrokeKind.InternalOutline => 0.92,
        StrokeKind.Ground => 1.3,
        StrokeKind.Detail => 0.85,
        StrokeKind.Hatch => 0.66,
        _ => 0.6,
    };

    /// <summary>Pre-built geometries (one per stroke kind) for fast repaints while zooming or panning.</summary>
    public sealed class GeometryCache
    {
        /// <summary>Builds line and fill geometries from a completed plate for subsequent repainting.</summary>
        /// <param name="plate">Published source plate; its strokes and fills must remain unchanged.</param>
        public GeometryCache(Plate plate)
        {
            Plate = plate;
            foreach (var kind in Enum.GetValues<StrokeKind>())
                Geometries[kind] = Build(plate.Strokes.Where(s => s.Kind == kind));
            Fills = BuildFills(plate.Fills);
        }

        /// <summary>Source plate identity used to decide whether cached geometry is reusable.</summary>
        public Plate Plate { get; }
        /// <summary>Cached line geometry grouped by semantic pen kind.</summary>
        public Dictionary<StrokeKind, StreamGeometry> Geometries { get; } = [];
        /// <summary>Fills in painting order; simple consecutive fills of the same kind may share a geometry. Masks with holes and scale figures remain separate.</summary>
        public List<(FillKind Kind, StreamGeometry Geometry)> Fills { get; }
    }

    /// <summary>Batches consecutive fills of equal kind while preserving their painting order.</summary>
    /// <param name="fills">Ordered polygon fills from the rendered plate.</param>
    /// <returns>Geometry runs in painter order.</returns>
    private static List<(FillKind, StreamGeometry)> BuildFills(List<Fill> fills)
    {
        var runs = new List<(FillKind, StreamGeometry)>();
        int i = 0;
        while (i < fills.Count)
        {
            var kind = fills[i].Kind;
            bool single = kind == FillKind.ScaleFigure || fills[i].Holes.Count > 0;
            int start = i;
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.SetFillRule(single ? FillRule.EvenOdd : FillRule.NonZero);
                for (; i < fills.Count && fills[i].Kind == kind && (i == start || fills[i].Holes.Count == 0); i++)
                {
                    foreach (var ring in new[] { fills[i].Shape }.Concat(fills[i].Holes))
                    {
                        var pts = ring.Points;
                        if (pts.Length < 3) continue;
                        ctx.BeginFigure(new Point(pts[0].X, pts[0].Y), true);
                        // NonZero batches represent a union of same-colour simple fills.
                        // Opposite winding would subtract overlapping material. EvenOdd masks stay independent.
                        bool reverse = !single && ring.SignedArea() < 0;
                        for (int k = 1; k < pts.Length; k++)
                        {
                            var p = pts[reverse ? pts.Length-k : k];
                            ctx.LineTo(new Point(p.X, p.Y));
                        }
                        ctx.EndFigure(true);
                    }
                    if (single) { i++; break; }
                }
            }
            runs.Add((kind, g));
        }
        return runs;
    }

    /// <summary>Creates open stream figures for the supplied stroke paths without bridging separate strokes.</summary>
    /// <param name="strokes">Screen-space polylines.</param>
    /// <returns>Combined line geometry in plate units.</returns>
    private static StreamGeometry Build(IEnumerable<Stroke> strokes)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            foreach (var s in strokes)
            {
                var pts = s.Points;
                if (pts.Count < 2) continue;
                ctx.BeginFigure(new Point(pts[0].X, pts[0].Y), false);
                for (int i = 1; i < pts.Count; i++) ctx.LineTo(new Point(pts[i].X, pts[i].Y));
                ctx.EndFigure(false);
            }
        }
        return g;
    }

    /// <summary>Transform from plate coordinates to the target rectangle (fit, then user zoom/pan).</summary>
    /// <param name="plate">Vector plate to fit.</param>
    /// <param name="content">Available content rectangle.</param>
    /// <param name="zoom">Zoom factor.</param>
    /// <param name="pan">Canvas translation offset.</param>
    /// <returns>Matrix for rendering the plate.</returns>
    public static Matrix ComputeTransform(Plate plate, Rect content, double zoom, Vector pan)
    {
        var b = plate.Bounds;
        double w = Math.Max(b.Width, 1e-6), h = Math.Max(b.Height, 1e-6);
        double s = Math.Min(content.Width / w, content.Height / h);
        double ox = content.X + (content.Width - w * s) / 2 - b.MinX * s;
        double oy = content.Y + (content.Height - h * s) / 2 - b.MinY * s;
        var fit = Matrix.CreateScale(s, s) * Matrix.CreateTranslation(ox, oy);
        var c = content.Center;
        var user = Matrix.CreateTranslation(-c.X, -c.Y) * Matrix.CreateScale(zoom, zoom) * Matrix.CreateTranslation(c.X + pan.X, c.Y + pan.Y);
        return fit * user;
    }

    /// <summary>Reserves the title area when enabled and returns the drawable content rectangle.</summary>
    /// <param name="area">Full canvas area.</param>
    /// <param name="showTitle">Whether the title area is reserved.</param>
    /// <returns>Available drawing rectangle.</returns>
    public static Rect ContentRect(Rect area, bool showTitle)
    {
        double margin = Math.Max(8, Math.Min(area.Width, area.Height) * 0.05);
        double title = showTitle ? Math.Clamp(area.Height * 0.09, 28, 64) : 0;
        return new Rect(area.X + margin, area.Y + margin, Math.Max(1, area.Width - 2 * margin), Math.Max(1, area.Height - 2 * margin - title));
    }

    /// <param name="progress">0..1: fraction of strokes drawn (plotter animation).</param>
    /// <param name="penScale">Multiplier of line weights (useful for high resolution exports).</param>
    /// <summary>Paints the paper, optional fills, visible stroke progress and labels on the Avalonia surface.</summary>
    /// <param name="ctx">Drawing context.</param>
    /// <param name="area">Canvas area.</param>
    /// <param name="plate">Plate to paint, or null for an empty canvas.</param>
    /// <param name="showTitle">Whether to draw the title.</param>
    /// <param name="zoom">Zoom factor.</param>
    /// <param name="pan">Canvas pan offset.</param>
    /// <param name="cache">Optional prebuilt geometry cache.</param>
    public static void Paint(DrawingContext ctx, Rect area, Plate? plate, double progress, bool showTitle,
                             double zoom, Vector pan, GeometryCache? cache, double penScale = 1)
    {
        ctx.FillRectangle(Paper, area);
        if (plate is null || plate.Strokes.Count == 0) return;

        var content = ContentRect(area, showTitle);
        var m = ComputeTransform(plate, content, zoom, pan);
        double scale = m.M11;
        if (scale <= 0) return;

        using (ctx.PushClip(area))
        using (ctx.PushTransform(m))
        {
            if (progress >= 1 && plate.Fills.Count > 0)
            {
                // painter's algorithm: paper surfaces hide the fills behind them, strokes come on top
                var fills = cache is not null && ReferenceEquals(cache.Plate, plate) ? cache.Fills : BuildFills(plate.Fills);
                foreach (var (kind, geometry) in fills) ctx.DrawGeometry(FillBrush(kind), null, geometry);
            }
            if (progress >= 1 && cache is not null && ReferenceEquals(cache.Plate, plate))
            {
                foreach (var (kind, geometry) in cache.Geometries)
                    ctx.DrawGeometry(null, MakePen(kind, scale, penScale), geometry);
            }
            else
            {
                int count = (int)Math.Round(Math.Clamp(progress, 0, 1) * plate.Strokes.Count);
                var partial = plate.Strokes.Take(count).ToList();
                foreach (var kind in Enum.GetValues<StrokeKind>())
                    ctx.DrawGeometry(null, MakePen(kind, scale, penScale), Build(partial.Where(s => s.Kind == kind)));
            }
        }

        // plate labels (dimensions, captions): drawn in screen space so that text stays crisp
        foreach (var l in plate.Labels)
        {
            var pt = new Point(l.Position.X, l.Position.Y).Transform(m);
            double fontSize = l.Size * scale / 0.7;
            if (fontSize < 3) continue;
            var ft = new FormattedText(l.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Georgia, Times New Roman, serif"), l.Italic ? FontStyle.Italic : FontStyle.Normal), fontSize, Ink);
            double dx = l.Anchor switch { TextAnchor.Start => 0, TextAnchor.End => -ft.Width, _ => -ft.Width / 2 };
            var rotation = Matrix.CreateTranslation(-pt.X, -pt.Y) * Matrix.CreateRotation(l.Rotation * Math.PI / 180) * Matrix.CreateTranslation(pt.X, pt.Y);
            using (ctx.PushTransform(rotation))
                ctx.DrawText(ft, new Point(pt.X + dx, pt.Y - ft.Baseline));
        }

        if (showTitle && plate.Title.Length > 0)
        {
            double size = Math.Clamp(area.Height * 0.026, 11, 26) * Math.Max(1, penScale * 0.8);
            var title = new FormattedText(plate.Title, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Georgia, Times New Roman, serif"), FontStyle.Italic), size, Ink);
            var sub = new FormattedText(plate.Subtitle.ToUpperInvariant(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Georgia, Times New Roman, serif")), size * 0.5, InkSoft);
            double y = content.Bottom + (area.Bottom - content.Bottom) * 0.15;
            ctx.DrawText(title, new Point(area.X + (area.Width - title.Width) / 2, y));
            ctx.DrawText(sub, new Point(area.X + (area.Width - sub.Width) / 2, y + title.Height + 2));
        }
    }

    /// <summary>Creates a rounded pen with line weight compensated for the active drawing transform.</summary>
    /// <param name="kind">Semantic stroke category.</param>
    /// <param name="scale">Positive drawing transform scale.</param>
    /// <param name="penScale">Additional pen-width multiplier.</param>
    /// <returns>Ink pen with round line caps and joins.</returns>
    private static Pen MakePen(StrokeKind kind, double scale, double penScale) =>
        new(Ink, PenPixels(kind) * penScale / scale, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
}
