using ProceduralFlora.Geometry;

namespace ProceduralFlora.Elements;

/// <summary>One actual, growth-visible skeleton node in scene coordinates.</summary>
/// <param name="Id">Stable skeleton index.</param>
/// <param name="ParentId">Incoming node index, or -1 for a stem root.</param>
/// <param name="Position">Node position.</param>
/// <param name="Radius">Growth-adjusted woody radius.</param>
public sealed record SkeletonNode(int Id, int ParentId, Vec3 Position, double Radius);

public sealed partial class ColonizationPlant
{
    /// <summary>Returns the actual original skeleton, with growth and scene placement applied.</summary>
    /// <param name="growth">Growth fraction in 0..1.</param>
    /// <returns>Read-only snapshot of reached nodes, in stable parent-before-child order.</returns>
    public IReadOnlyList<SkeletonNode> GetSkeletonGeometry(double growth = 1)
    {
        ValidateGrowth(growth);
        return SkeletonAt(Grown(growth));
    }

    private static void ValidateGrowth(double growth)
    {
        if (!double.IsFinite(growth) || growth < 0 || growth > 1)
            throw new ArgumentOutOfRangeException(nameof(growth));
    }

    private IReadOnlyList<SkeletonNode> SkeletonAt(GrowthState state) => Array.AsReadOnly(
        Enumerable.Range(0, _p.Count).Where(i => Adj(_pathDist[i], state) <= state.Front)
            .Select(i => new SkeletonNode(i, _parent[i], G(_p[i], state), state.Radius[i] * state.Scale)).ToArray());

}
