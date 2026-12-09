using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;

namespace ProceduralFlora.Rendering;

/// <summary>World-space spherical proximity proxy for one organic foliage mass, not its exact solid.</summary>
/// <param name="Center">Grown world centre in drawing units.</param>
/// <param name="Radius">Positive characteristic radius in drawing units, independent of camera.</param>
public readonly record struct FoliageVolume(Vec3 Center, double Radius)
{
    /// <summary>Tests whether two comparably sized masses are close enough for a shared graphic group.</summary>
    /// <param name="other">Second world-space mass proxy.</param>
    /// <returns>True when the pair passes size and three-dimensional proximity criteria.</returns>
    public bool CanGroup(FoliageVolume other) => Radius > 0 && other.Radius > 0 &&
        double.IsFinite(Radius) && double.IsFinite(other.Radius) &&
        Math.Min(Radius, other.Radius) >= 0.45 * Math.Max(Radius, other.Radius) &&
        Center.DistanceTo(other.Center) <= 0.82 * (Radius + other.Radius);

    /// <summary>Greedily groups compatible volumes in stable source order using complete-link membership.</summary>
    /// <param name="volumes">Masses in generator order; null entries do not participate.</param>
    /// <returns>Group indices in input order; -1 for a nonparticipating mass.</returns>
    /// <remarks>Every member must be compatible with every other member. This prevents a chain of nearby
    /// masses from merging an entire crown; no camera depth, position or geometry is averaged.</remarks>
    public static int[] Group(IReadOnlyList<FoliageVolume?> volumes)
    {
        var result = Enumerable.Repeat(-1, volumes.Count).ToArray();
        var groups = new List<List<FoliageVolume>>();
        for (int i = 0; i < volumes.Count; i++)
        {
            WorkCancellation.Check();
            if (volumes[i] is not { } volume) continue;
            int group = groups.FindIndex(g => g.All(volume.CanGroup));
            if (group < 0)
            {
                group = groups.Count;
                groups.Add([]);
            }
            groups[group].Add(volume);
            result[i] = group;
        }
        return result;
    }
}
