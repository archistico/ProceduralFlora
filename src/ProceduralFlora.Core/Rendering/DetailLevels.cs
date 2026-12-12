using ProceduralFlora.Processing;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Rendering;

/// <summary>Manual graphic detail level, independent of drawing and plan styles.</summary>
public enum DetailLevel
{
    /// <summary>Structural outlines and exterior boundaries, without tonal or surface marks.</summary>
    Symbolic = 0,
    /// <summary>All visible boundaries, with sparse detail and half of the tonal strokes.</summary>
    Architectural = 1,
    /// <summary>All visible boundaries, half of the surface marks and three quarters of tonal strokes.</summary>
    Detailed = 2,
    /// <summary>Unmodified style output; the default and R24 compatibility mode.</summary>
    Illustrative = 3,
}

/// <summary>Reduces visible vector linework only after the scene has resolved hidden lines and annotations.</summary>
public static class DetailLevels
{
    /// <summary>Rejects unknown detail levels before rendering or export.</summary>
    /// <param name="level">Requested manual detail level.</param>
    public static void Validate(DetailLevel level)
    {
        if (!Enum.IsDefined(level)) throw new ArgumentOutOfRangeException(nameof(level));
    }

    /// <summary>Produces a deterministic subset of an already visible plate, retaining the original reference frame.</summary>
    /// <param name="plate">Complete plate, including its original frame and labels.</param>
    /// <param name="level">Requested detail level.</param>
    /// <param name="protectedStrokes">Optional diagrammatic overlays, retained by reference even if classified as details.</param>
    /// <returns>Original plate for Illustrative, otherwise a new plate with unchanged coordinates and annotations.</returns>
    /// <remarks>No re-projection, re-clipping, simplification or random sampling occurs. The ordinal masks are nested.
    /// Counts are approximate percentages of visible strokes, not of physical ink length. Symbolic omits classified
    /// interior boundaries, cast shadows and tonal fills. Empty reductions fall back to the original linework.</remarks>
    public static Plate Apply(Plate plate, DetailLevel level, IReadOnlyCollection<Stroke>? protectedStrokes = null)
    {
        Validate(level);
        if (level == DetailLevel.Illustrative) return plate;
        var keep = protectedStrokes is null ? new HashSet<Stroke>() : new HashSet<Stroke>(protectedStrokes);
        var strokes = new List<Stroke>();
        int detail = 0, hatch = 0;
        foreach (var stroke in plate.Strokes)
        {
            WorkCancellation.Check();
            if (keep.Contains(stroke) || stroke.Boundary == BoundaryRole.Silhouette)
            {
                strokes.Add(stroke);
                continue;
            }
            bool include;
            if (level == DetailLevel.Symbolic)
                include = stroke.Boundary != BoundaryRole.Internal && (stroke.Kind is StrokeKind.Outline or StrokeKind.Ground or StrokeKind.Annotation);
            else if (stroke.Boundary != BoundaryRole.None)
                include = true;
            else if (stroke.Kind == StrokeKind.Detail)
                include = KeepOrdinal(detail++, level == DetailLevel.Architectural ? 1 : 2);
            else if (stroke.Kind == StrokeKind.Hatch)
                include = KeepOrdinal(hatch++, level == DetailLevel.Architectural ? 2 : 3);
            else
                include = true;
            if (include) strokes.Add(stroke);
        }
        if (strokes.Count == 0 && plate.Strokes.Count != 0) strokes.AddRange(plate.Strokes);
        var fills = level == DetailLevel.Symbolic
            ? plate.Fills.Where(f => f.Kind == FillKind.ScaleFigure).ToList()
            : new List<Fill>(plate.Fills);
        return new Plate(strokes, plate.Title, plate.Subtitle, plate.View, new List<PlateLabel>(plate.Labels), plate.PaperScale, plate.Bounds)
            { Fills = fills };
    }

    /// <summary>Nested selection masks spread retained marks across each group of four.</summary>
    /// <param name="ordinal">Zero-based ordinal within a semantic stroke category.</param>
    /// <param name="quarters">Number of retained positions per four marks, from one to three.</param>
    /// <returns>Whether to keep this complete stroke.</returns>
    private static bool KeepOrdinal(int ordinal, int quarters) => (ordinal & 3) switch
    {
        0 => true,
        2 => quarters >= 2,
        1 => quarters >= 3,
        _ => false,
    };
}
