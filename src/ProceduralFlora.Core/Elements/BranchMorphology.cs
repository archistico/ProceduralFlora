using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Processing;

namespace ProceduralFlora.Elements;

/// <summary>Node indices of a single woody axis, with shared first node for a lateral branch.</summary>
/// <param name="Nodes">Indices in root-to-tip order; each non-root node belongs to exactly one axis as an interior or terminal node.</param>
/// <param name="Parent">Index of the already processed parent axis, or -1 for a root.</param>
public sealed record BranchAxis(IReadOnlyList<int> Nodes, int Parent);

/// <summary>
/// Experimental, topology-preserving angular deformation of a colonization skeleton.
/// Inspired by the three orientation components in Hoetzlein (2022), not a reproduction of his growth model.
/// </summary>
public static class BranchMorphology
{
    /// <summary>Integrates locally perturbed 3D segment directions along each connected axis.</summary>
    /// <param name="source">Original node coordinates in local world units.</param>
    /// <param name="axes">Parent-before-child ordered axes covering all nodes; lateral axes share their attachment node.</param>
    /// <param name="rng">Deterministic stream, forked per axis without consuming its parent.</param>
    /// <param name="maxDisplacement">Maximum Euclidean displacement of any node, in world units.</param>
    /// <returns>New positions with unchanged node indices, roots and shared attachments.</returns>
    /// <remarks>Arc-length phases, independent dominant bend, angular deviation and harmonic components.
    /// A global displacement blend and ground guard bound the deformation; final segment lengths are approximate.</remarks>
    public static Vec3[] Deform(IReadOnlyList<Vec3> source, IReadOnlyList<BranchAxis> axes, Rng rng, double maxDisplacement)
    {
        if (!double.IsFinite(maxDisplacement) || maxDisplacement < 0)
            throw new ArgumentOutOfRangeException(nameof(maxDisplacement));
        var result = source.ToArray();
        if (maxDisplacement == 0 || source.Count == 0) return result;
        var assigned = new bool[source.Count];
        var owner = Enumerable.Repeat(-1, source.Count).ToArray();
        var order = new int[axes.Count];
        for (int ci = 0; ci < axes.Count; ci++)
        {
            WorkCancellation.Check();
            var axis = axes[ci];
            var nodes = axis.Nodes;
            if (nodes.Count == 0 || axis.Parent < -1 || axis.Parent >= ci || nodes.Any(n => n < 0 || n >= source.Count))
                throw new ArgumentException("Invalid branch axis.", nameof(axes));
            int root = nodes[0];
            if (axis.Parent < 0)
            {
                if (assigned[root]) throw new ArgumentException("Repeated root.", nameof(axes));
                assigned[root] = true; owner[root] = ci;
            }
            else if (!assigned[root] || owner[root] != axis.Parent)
                throw new ArgumentException("Missing parent attachment.", nameof(axes));
            int level = order[ci] = axis.Parent < 0 ? 0 : order[axis.Parent] + 1;
            double length = 0;
            for (int i = 1; i < nodes.Count; i++) length += source[nodes[i]].DistanceTo(source[nodes[i-1]]);
            var stream = rng.Fork(ci);
            var reference = stream.OnUnitSphere();
            double sign = stream.Chance(.5) ? 1 : -1;
            double phase = stream.Range(0, Math.PI * 2);
            double wanderPhase = stream.Next();
            double attenuation = Math.Min(1, (nodes.Count - 1) / 5.0);
            double cycles = Math.Min(1.5 + Math.Min(level, 4) * .35, Math.Max(.25, (nodes.Count - 1) / 5.0));
            double distance = 0;
            for (int i = 1; i < nodes.Count; i++)
            {
                WorkCancellation.Check();
                int a = nodes[i-1], b = nodes[i];
                if (assigned[b]) throw new ArgumentException("Repeated branch node.", nameof(axes));
                assigned[b] = true; owner[b] = ci;
                var edge = source[b] - source[a];
                double step = edge.Length;
                if (step < 1e-12 || length < 1e-12)
                {
                    result[b] = result[a] + edge;
                    continue;
                }
                double t = (distance + step * .5) / length;
                distance += step;
                var tangent = edge / step;
                var normal = reference - tangent * reference.Dot(tangent);
                if (normal.LengthSquared < 1e-8)
                    normal = tangent.Cross(Math.Abs(tangent.Y) < .9 ? Vec3.UnitY : new Vec3(1,0,0));
                normal = normal.Normalized();
                var binormal = tangent.Cross(normal).Normalized();
                double envelope = Math.Sin(Math.PI * t) * attenuation;
                double bend = sign * (level == 0 ? .14 : .23) * Math.Sin(Math.PI * t);
                double u = t * cycles + wanderPhase;
                double triangle = 1 - 4 * Math.Abs(u - Math.Floor(u) - .5);
                double angular = (level == 0 ? .065 : .12) * triangle;
                double harmonic = (level == 0 ? .045 : .095) * Math.Sin(2 * Math.PI * cycles * t + phase);
                var offset = (normal * (bend + harmonic) + binormal * angular) * envelope;
                double angle = offset.Length;
                var direction = angle < 1e-12 ? tangent : tangent * Math.Cos(angle) + offset / angle * Math.Sin(angle);
                result[b] = result[a] + direction * step;
            }
        }
        if (assigned.Any(v => !v)) throw new ArgumentException("Axes do not cover the skeleton.", nameof(axes));
        double largest = 0;
        for (int i = 0; i < source.Count; i++) largest = Math.Max(largest, source[i].DistanceTo(result[i]));
        double blend = largest > maxDisplacement ? maxDisplacement / largest : 1;
        for (int i = 0; i < source.Count; i++)
        {
            var p = Vec3.Lerp(source[i], result[i], blend);
            // Do not introduce a below-ground node or worsen a pre-existing negative ordinate.
            result[i] = p with { Y = Math.Max(Math.Min(0, source[i].Y), p.Y) };
        }
        return result;
    }
}
