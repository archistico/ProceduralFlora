using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;

namespace ProceduralFlora.Rendering;

/// <summary>Projected material with even-odd ring membership. A hole is empty, but its edge belongs to the foreground.</summary>
public sealed class MaterialRegion
{
    /// <summary>Constructs a region from projected rings. Rings with fewer than three vertices are ignored.</summary>
    /// <param name="rings">Valid, nonintersecting polygon rings in the same projected coordinate system; do not mutate their vertices.</param>
    /// <remarks>The constructor does not validate nesting or self-intersections. Bounds are cached.</remarks>
    public MaterialRegion(IEnumerable<Polygon> rings)
    {
        Rings = Array.AsReadOnly(rings.Where(p => p.Count >= 3).ToArray());
        Bounds = Rings.Aggregate(BBox.Empty, (b,p) => b.Union(p.Bounds));
    }
    /// <summary>All exterior and interior rings; do not change their vertices.</summary>
    public IReadOnlyList<Polygon> Rings { get; }
    /// <summary>Union of the ring bounds.</summary>
    public BBox Bounds { get; }
    /// <summary>Material membership including the boundary of each ring.</summary>
    /// <param name="point">Point in drawing coordinates.</param>
    /// <returns>True in material or within the boundary tolerance of any ring, including hole rims.</returns>
    public bool Contains(Vec2 point)
    {
        if (Bounds.IsEmpty || !Bounds.Inflate(BoundaryGeometry.Epsilon).Contains(point)) return false;
        bool inside = false;
        foreach (var ring in Rings)
        {
            if (!ring.Bounds.Inflate(BoundaryGeometry.Epsilon).Contains(point)) continue;
            if (BoundaryGeometry.TryBoundaryDirection(ring,point,out _)) return true;
            if (ring.Contains(point)) inside = !inside;
        }
        return inside;
    }
    /// <summary>Clips a polyline against all rings together, never filling an interior void.</summary>
    /// <param name="line">Polyline in drawing coordinates, with explicit closure if required.</param>
    /// <param name="keepMaterial">True retains material intervals including boundary; false retains outside intervals and holes.</param>
    /// <returns>Fragments in traversal order, with adjacent retained intervals joined.</returns>
    public List<List<Vec2>> ClipLine(IReadOnlyList<Vec2> line, bool keepMaterial)
    {
        var result = new List<List<Vec2>>();
        if (line.Count < 2) return result;
        if (Bounds.IsEmpty || !BoundaryGeometry.Intersects(Bounds,BBox.From(line))) return keepMaterial ? result : [line.ToList()];
        var cuts = new List<double>(); List<Vec2>? current = null;
        for (int i=1;i<line.Count;i++)
        {
            if ((i&31)==0) WorkCancellation.Check();
            var a=line[i-1]; var b=line[i];
            if (BoundaryGeometry.Near(a,b)) continue;
            cuts.Clear(); var bounds=BoundaryGeometry.Bounds(a,b);
            foreach(var ring in Rings)
                if (BoundaryGeometry.Intersects(bounds,ring.Bounds)) BoundaryGeometry.AddCuts(a,b,ring,cuts);
            foreach (var (p,q) in BoundaryGeometry.Intervals(a,b,cuts))
            {
                if (Contains(Vec2.Lerp(p,q,.5))!=keepMaterial) {current=null;continue;}
                if(current is null||!BoundaryGeometry.Near(current[^1],p)){current=[p];result.Add(current);}
                current.Add(q);
            }
        }
        if(line[0]==line[^1]&&result.Count>1&&BoundaryGeometry.Near(result[^1][^1],result[0][0]))
        {result[^1].AddRange(result[0].Skip(1));result.RemoveAt(0);}
        return result;
    }
    /// <summary>Creates paper masks for each exterior with its immediate holes, including nested islands.</summary>
    /// <returns>Deferred sequence of surface masks with immediate hole rings; nested material islands get their own masks.</returns>
    public IEnumerable<Fill> SurfaceFills()
    {
        var parents = new int[Rings.Count]; Array.Fill(parents,-1);
        var areas=Rings.Select(p=>Math.Abs(p.SignedArea())).ToArray();
        for(int i=0;i<Rings.Count;i++)
            for(int j=0;j<Rings.Count;j++)
                if(areas[j]>areas[i]&&Rings[j].Contains(Rings[i].Points[0])&&
                    (parents[i]<0||areas[j]<areas[parents[i]])) parents[i]=j;
        int Level(int i){int n=0;while(parents[i]>=0){i=parents[i];n++;}return n;}
        for(int i=0;i<Rings.Count;i++)
            if((Level(i)&1)==0) yield return new Fill(Rings[i],FillKind.Surface)
                {Holes=Rings.Where((_,j)=>parents[j]==i).ToArray()};
    }
}
