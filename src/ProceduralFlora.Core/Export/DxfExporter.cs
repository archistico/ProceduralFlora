using System.Globalization;
using System.Text;
using ProceduralFlora.Rendering;
using ProceduralFlora.Processing;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Export;

/// <summary>
/// Writes an AutoCAD R12 ASCII DXF (the most widely readable flavour) at real scale, in metres.
/// One layer per stroke kind (FLORA_OUTLINE, FLORA_DETAIL, ...), Y axis pointing up.
/// </summary>
public static class DxfExporter
{
    /// <summary>Formats a coordinate using invariant culture and up to nine fractional digits.</summary>
    /// <param name="v">Coordinate in metres or other DXF numeric value.</param>
    /// <returns>Locale-independent number.</returns>
    private static string F(double v) => v.ToString("0.#########", CultureInfo.InvariantCulture);

    /// <summary>Converts text to one DXF group-value line; control characters cannot introduce new groups.</summary>
    /// <param name="value">Title, subtitle or annotation text.</param>
    /// <returns>Text with control characters replaced by spaces.</returns>
    private static string SingleLine(string value) => new(value.Select(c => char.IsControl(c) ? ' ' : c).ToArray());

    /// <summary>Encodes a single-line text group as ASCII, escaping BMP Unicode and literal percent pairs.</summary>
    /// <param name="value">Text after control-character sanitization.</param>
    /// <returns>ASCII DXF text; supplementary characters are replaced by question marks.</returns>
    private static string EncodeText(string value)
    {
        var text = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length;)
        {
            // Encode each percent of a run with the documented %%% literal-percent code.
            if (value[i] == '%' && (i + 1 < value.Length && value[i + 1] == '%' || i > 0 && value[i - 1] == '%'))
            {
                text.Append("%%%"); i++; continue;
            }
            if (char.IsSurrogatePair(value, i)) { text.Append('?'); i += 2; continue; }
            char c = value[i++];
            if (c is >= ' ' and <= '~') text.Append(c);
            else if (char.IsSurrogate(c)) text.Append('?');
            else text.Append("\\U+").Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
        }
        return text.ToString();
    }

    private static readonly Dictionary<StrokeKind, int> Colors = new()
    {
        [StrokeKind.Outline] = 7,
        [StrokeKind.Detail] = 8,
        [StrokeKind.Hatch] = 9,
        [StrokeKind.Shadow] = 252,
        [StrokeKind.Ground] = 7,
        [StrokeKind.Annotation] = 140,
        [StrokeKind.InternalOutline] = 7,
    };

    /// <summary>Maps a stroke kind to its DXF layer name.</summary>
    /// <param name="k">Semantic stroke kind.</param>
    /// <returns>Layer name with the FLORA_ prefix.</returns>
    public static string LayerName(StrokeKind k) => "FLORA_" + k.ToString().ToUpperInvariant();

    /// <summary>Serializes vector strokes as DXF R12 entities with real-scale metre coordinates.</summary>
    /// <param name="plate">Rendered plate in world units.</param>
    /// <param name="includeTitle">Whether to include the descriptive title text.</param>
    /// <returns>DXF text; no file is written by this method.</returns>
    /// <param name="cancellationToken">Optional cooperative cancellation token for entity serialization.</param>
    public static string Export(Plate plate, bool includeTitle = true, CancellationToken cancellationToken = default)
    {
        using var operation = WorkCancellation.Enter(cancellationToken);
        double k = 1.0 / Plate.UnitsPerMeter;
        var sb = new StringBuilder();
        void Pair(int code, string value) => sb.Append(code).Append('\n').Append(value).Append('\n');

        var b = plate.Bounds;
        Pair(0, "SECTION"); Pair(2, "HEADER");
        Pair(9, "$ACADVER"); Pair(1, "AC1009");
        Pair(9, "$DWGCODEPAGE"); Pair(3, "ANSI_1252");
        Pair(9, "$INSBASE"); Pair(10, "0.0"); Pair(20, "0.0"); Pair(30, "0.0");
        Pair(9, "$EXTMIN"); Pair(10, F(b.MinX * k)); Pair(20, F(-b.MaxY * k)); Pair(30, "0.0");
        Pair(9, "$EXTMAX"); Pair(10, F(b.MaxX * k)); Pair(20, F(-b.MinY * k)); Pair(30, "0.0");
        Pair(0, "ENDSEC");

        Pair(0, "SECTION"); Pair(2, "TABLES");
        Pair(0, "TABLE"); Pair(2, "LTYPE"); Pair(70, "1");
        Pair(0, "LTYPE"); Pair(2, "CONTINUOUS"); Pair(70, "0"); Pair(3, "Solid line"); Pair(72, "65"); Pair(73, "0"); Pair(40, "0.0");
        Pair(0, "ENDTAB");
        // Preserve the original DXF layer table when the optional architectural pen is not used.
        var kinds = Enum.GetValues<StrokeKind>().Where(kind => kind != StrokeKind.InternalOutline ||
            plate.Strokes.Any(s => s.Kind == StrokeKind.InternalOutline)).ToArray();
        Pair(0, "TABLE"); Pair(2, "LAYER"); Pair(70, (kinds.Length + 1).ToString(CultureInfo.InvariantCulture));
        foreach (var kind in kinds)
        {
            Pair(0, "LAYER"); Pair(2, LayerName(kind)); Pair(70, "0"); Pair(62, Colors[kind].ToString(CultureInfo.InvariantCulture)); Pair(6, "CONTINUOUS");
        }
        Pair(0, "LAYER"); Pair(2, "FLORA_TEXT"); Pair(70, "0"); Pair(62, "7"); Pair(6, "CONTINUOUS");
        Pair(0, "ENDTAB");
        Pair(0, "ENDSEC");

        Pair(0, "SECTION"); Pair(2, "ENTITIES");
        var figureContours = plate.Fills.Where(f => f.Kind == FillKind.ScaleFigure)
            .SelectMany(f => new[] { f.Shape }.Concat(f.Holes))
            .Select(ring => new Stroke(ring.ToClosedPolyline(), StrokeKind.Annotation));
        foreach (var s in plate.Strokes.Concat(figureContours))
        {
            WorkCancellation.Check();
            if (s.Points.Count < 2 || s.Points.All(p => p == s.Points[0])) continue;
            string layer = LayerName(s.Kind);
            if (s.Points.Count == 2)
            {
                Pair(0, "LINE"); Pair(8, layer);
                Pair(10, F(s.Points[0].X * k)); Pair(20, F(-s.Points[0].Y * k)); Pair(30, "0.0");
                Pair(11, F(s.Points[1].X * k)); Pair(21, F(-s.Points[1].Y * k)); Pair(31, "0.0");
                continue;
            }
            bool closed = s.IsClosed;
            int vertexCount = s.Points.Count;
            // DXF group 70 bit 1 supplies the closing edge; do not emit its
            // duplicate terminal vertex. Do not invent a closing edge for open paths.
            if (closed)
                while (vertexCount > 1 && s.Points[vertexCount - 1] == s.Points[0]) vertexCount--;
            Pair(0, "POLYLINE"); Pair(8, layer); Pair(66, "1"); Pair(10, "0.0"); Pair(20, "0.0"); Pair(30, "0.0"); Pair(70, closed ? "1" : "0");
            for (int i = 0; i < vertexCount; i++)
            {
                var p = s.Points[i];
                Pair(0, "VERTEX"); Pair(8, layer); Pair(10, F(p.X * k)); Pair(20, F(-p.Y * k)); Pair(30, "0.0");
            }
            Pair(0, "SEQEND"); Pair(8, layer);
        }
        foreach (var l in plate.Labels)
        {
            WorkCancellation.Check();
            double x = l.Position.X * k, y = -l.Position.Y * k;
            int justify = l.Anchor switch { TextAnchor.Start => 0, TextAnchor.End => 2, _ => 1 };
            Pair(0, "TEXT"); Pair(8, "FLORA_TEXT");
            Pair(10, F(x)); Pair(20, F(y)); Pair(30, "0.0");
            Pair(40, F(l.Size * k));
            Pair(1, EncodeText(SingleLine(l.Text)));
            if (Math.Abs(l.Rotation) > 1e-6) Pair(50, F(-l.Rotation));
            if (justify != 0)
            {
                Pair(72, justify.ToString(CultureInfo.InvariantCulture));
                Pair(11, F(x)); Pair(21, F(y)); Pair(31, "0.0");
            }
        }
        if (includeTitle && plate.Title.Length > 0)
        {
            double h = Math.Max(0.05, b.Width * k * 0.035);
            Pair(0, "TEXT"); Pair(8, "FLORA_TEXT");
            Pair(10, F(b.MinX * k)); Pair(20, F(-b.MaxY * k - h * 2.2)); Pair(30, "0.0");
            Pair(40, F(h)); Pair(1, EncodeText(SingleLine(plate.Title + (plate.Subtitle.Length > 0 ? " - " + plate.Subtitle : ""))));
        }
        Pair(0, "ENDSEC");
        Pair(0, "EOF");
        WorkCancellation.Check();
        return sb.ToString();
    }
}
