using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Elements;

/// <summary>Compound architectures illustrated in the UF/IFAS reference.</summary>
public enum CompoundLeafKind
{
    /// <summary>Three leaflets on one supporting axis.</summary>
    Trifoliate,
    /// <summary>Paired leaflets without a terminal leaflet.</summary>
    EvenPinnate,
    /// <summary>Paired leaflets plus a terminal leaflet.</summary>
    OddPinnate,
    /// <summary>Secondary axes bearing paired pinnules.</summary>
    Bipinnate,
    /// <summary>Narrow finger-like leaflets from a shared hub.</summary>
    Digitate,
    /// <summary>Broader leaflets from a shared hub.</summary>
    Palmate,
}

/// <summary>Arrangement of separate leaves along a stem, not compound leaf topology.</summary>
public enum LeafArrangement
{
    /// <summary>Two leaves per node.</summary>
    Opposite,
    /// <summary>Alternating sides at successive nodes.</summary>
    Alternate,
    /// <summary>Successive nodes with golden-angle azimuth.</summary>
    AlternateSpiral,
    /// <summary>Three leaves per node.</summary>
    Whorled,
    /// <summary>Leaves radiating from a common basal region.</summary>
    Rosette,
}

/// <summary>A supporting axis with actual sampled nodes and parent index (-1 for root).</summary>
/// <param name="Parent">Index of the parent axis; root is -1.</param>
/// <param name="Points">Ordered world-space nodes, including all organ attachment positions.</param>
public sealed record LeafAxis(int Parent, Vec3[] Points);

/// <summary>A separate lamina with its supporting axis reference.</summary>
/// <param name="Axis">Index into the assembly axes.</param>
/// <param name="Geometry">Actual leaflet or leaf geometry.</param>
public sealed record AttachedLeaf(int Axis, LeafGeometry Geometry);

/// <summary>Hierarchical leaf or stem study in world coordinates.</summary>
/// <param name="Axes">Supporting rachides or stem.</param>
/// <param name="Leaves">Independent attached laminae.</param>
public sealed record LeafAssembly(LeafAxis[] Axes, AttachedLeaf[] Leaves);

/// <summary>Reusable compound leaf and stem arrangement laboratory; independent from plant generation.</summary>
public static class CompoundLeafMorphology
{
    /// <summary>Builds a compound leaf with fixed attachment, scaled rachis and distinct leaflets.
    /// Pair count is two through four; it controls pennate and bipinnate layouts.</summary>
    /// <param name="kind">Compound leaf layout.</param>
    /// <param name="attachment">Fixed attachment in world coordinates.</param>
    /// <param name="forward">Nonzero longitudinal direction.</param>
    /// <param name="across">Transverse reference not parallel to the longitudinal direction.</param>
    /// <param name="length">Mature nominal length in world units (0.5 through 20).</param>
    /// <param name="pairs">Pair count from two through four.</param>
    /// <param name="maturity">Development fraction in [0,1].</param>
    /// <returns>Hierarchical axes and attached leaflets; empty at zero maturity.</returns>
    public static LeafAssembly Build(CompoundLeafKind kind, Vec3 attachment, Vec3 forward, Vec3 across,
        double length = 1.65, int pairs = 3, double maturity = 1)
    {
        if (!Enum.IsDefined(kind) || pairs is < 2 or > 4 || !ComplexLeafMorphology.InRange(length,.5,20) ||
            !ComplexLeafMorphology.InRange(maturity,0,1)) throw new ArgumentOutOfRangeException(nameof(kind));
        var (h,s,_) = LeafFrame.Create(attachment,forward,across);
        if (maturity == 0) return new([],[]);
        var axes = new List<LeafAxis>();
        var leaves = new List<AttachedLeaf>();
        double l = length * maturity;
        bool radial = kind is CompoundLeafKind.Palmate or CompoundLeafKind.Digitate or CompoundLeafKind.Trifoliate;
        // Each attachment is an actual point of the parent polyline.
        Vec3[] main = radial ? [attachment, attachment + h*(.30*l)] :
            new[] { attachment }.Concat(Enumerable.Range(0,pairs).Select(i => attachment + h*(l*(.25 + .48*i/(pairs-1d)))))
                .Concat(kind != CompoundLeafKind.OddPinnate ? Array.Empty<Vec3>() : new[] { attachment+h*(.83*l) }).ToArray();
        axes.Add(new(-1,main));
        void Leaf(int parent, Vec3 p, Vec3 d, Vec3 transverse, double relativeLength, double ratio, LeafShape shape = LeafShape.Lanceolate)
        {
            double size = length * relativeLength;
            var spec = new LeafSpec { Shape = shape, Length = size, Width = size*ratio, Petiole = size*.08, VeinPairs = 3 };
            leaves.Add(new(parent,LeafMorphology.Build(spec,p,d,transverse,maturity)));
        }
        if (radial)
        {
            int count = kind == CompoundLeafKind.Trifoliate ? 3 : 5;
            for (int i=0;i<count;i++)
            {
                double f = 2d*i/(count-1)-1, a = f*(kind == CompoundLeafKind.Trifoliate ? 1.03 : 1.26);
                var d = h*Math.Cos(a)+s*Math.Sin(a);
                var side = s*Math.Cos(a)-h*Math.Sin(a);
                Leaf(0,main[^1],d,side,.60-.17*Math.Abs(f),kind == CompoundLeafKind.Digitate ? .17 : .34,
                    kind == CompoundLeafKind.Digitate ? LeafShape.Linear : LeafShape.Lanceolate);
            }
        }
        else
        {
            for (int i=0;i<pairs;i++)
            {
                double taper = 1-.40*i/(pairs-1d);
                foreach (int sign in new[] {-1,1})
                {
                    var d=(h*.42+s*(sign*.91)).Normalized();
                    var side=(s*.42-h*(sign*.91)).Normalized();
                    var p=main[i+1];
                    if (kind != CompoundLeafKind.Bipinnate)
                    {
                        Leaf(0,p,d,side,.30*taper,.38,LeafShape.Elliptic);
                        continue;
                    }
                    double pinna=.38*l*taper;
                    Vec3[] nodes=[p,p+d*(pinna*.25),p+d*(pinna*.62),p+d*pinna];
                    int parent=axes.Count;
                    axes.Add(new(0,nodes));
                    for (int j=1;j<=2;j++)
                        foreach (int sub in new[] {-1,1})
                        {
                            var subDir=(d*.60+side*(sub*.80)).Normalized();
                            var subSide=(side*.60-d*(sub*.80)).Normalized();
                            Leaf(parent,nodes[j],subDir,subSide,.125*taper*(j==1?1:.8),.35,LeafShape.Elliptic);
                        }
                    Leaf(parent,nodes[^1],d,side,.085*taper,.35);
                }
            }
            if (kind == CompoundLeafKind.OddPinnate)
                Leaf(0,main[^1],h,s,.16,.45,LeafShape.Elliptic);
        }
        return new(axes.ToArray(),leaves.ToArray());
    }

    /// <summary>Builds a small stem with separate leaves at actual nodes. Rosette has a shared basal node.</summary>
    /// <param name="arrangement">Leaf arrangement on the stem.</param>
    /// <param name="attachment">Fixed attachment in world coordinates.</param>
    /// <param name="forward">Nonzero longitudinal direction.</param>
    /// <param name="across">Transverse reference not parallel to the longitudinal direction.</param>
    /// <param name="maturity">Development fraction in [0,1].</param>
    /// <returns>Stem and attached leaves; empty at zero maturity.</returns>
    public static LeafAssembly Arrange(LeafArrangement arrangement, Vec3 attachment, Vec3 forward, Vec3 across, double maturity = 1)
    {
        if (!Enum.IsDefined(arrangement) || !ComplexLeafMorphology.InRange(maturity,0,1))
            throw new ArgumentOutOfRangeException(nameof(arrangement));
        var (h,s,n)=LeafFrame.Create(attachment,forward,across);
        if (maturity == 0) return new([],[]);
        bool rosette=arrangement==LeafArrangement.Rosette;
        Vec3[] nodes=rosette ? [attachment, attachment+h*(.12*maturity)] : Enumerable.Range(0,6).Select(i=>attachment+h*(i*.27*maturity)).ToArray();
        var leaves=new List<AttachedLeaf>();
        int count=rosette?8:4;
        int perNode=arrangement switch { LeafArrangement.Opposite=>2, LeafArrangement.Whorled=>3,_=>1 };
        for(int i=0;i<count;i++)
            for(int j=0;j<perNode;j++)
            {
                double a=(arrangement switch {LeafArrangement.Alternate=>i*Math.PI, LeafArrangement.Opposite=>0,
                    LeafArrangement.Whorled=>i*Math.PI/3, _=>i*2.399963229728653})+j*2*Math.PI/perNode;
                var radial=s*Math.Cos(a)+n*Math.Sin(a);
                var side=s*(-Math.Sin(a))+n*Math.Cos(a);
                var direction=(radial+h*(rosette ? .18 : .40)).Normalized();
                var p=rosette?nodes[0]:nodes[i+1];
                double size=rosette ? .72 : .50-.045*i;
                leaves.Add(new(0, LeafMorphology.Build(new LeafSpec {Length=size,Width=size*.40,Petiole=size*.12,Shape=LeafShape.Ovate,VeinPairs=3},p,direction,side,maturity)));
            }
        return new([new(-1,nodes)],leaves.ToArray());
    }

    /// <summary>Projects axes and blades using ordinary scalar-depth vector composition, then applies LOD.
    /// This is not exact inter-leaf or self-occlusion; coplanar ties use stable emission order.</summary>
    /// <param name="assembly">Previously constructed world-space organ or assembly.</param>
    /// <param name="camera">Single elevation, plan or axonometric view.</param>
    /// <param name="level">Requested vector detail level.</param>
    /// <param name="title">Plate title.</param>
    /// <returns>Projected diagnostic vector plate.</returns>
    public static Plate Project(LeafAssembly assembly, Camera camera, DetailLevel level = DetailLevel.Illustrative, string title = "Leaf assembly")
    {
        DetailLevels.Validate(level);
        if (camera.Kind is not (ViewKind.Elevation or ViewKind.Plan or ViewKind.Axonometric))
            throw new ArgumentException("A single projection is required.",nameof(camera));
        var items=new List<DepthItem>();
        foreach(var axis in assembly.Axes)
            for(int i=1;i<axis.Points.Length;i++)
            {
                var a=axis.Points[i-1]; var b=axis.Points[i];
                var line=new List<Vec2>{camera.Project(a),camera.Project(b)};
                if(PolyOps.Length(line)<=1e-10) continue;
                var item=new DepthItem(camera.Depth((a+b)*.5));
                item.Add(line,StrokeKind.Outline);
                items.Add(item);
            }
        foreach(var leaf in assembly.Leaves)
        {
            var g=leaf.Geometry;
            if(g.Ring.Length<3) continue;
            var item=new DepthItem(g.Ring.Average(camera.Depth));
            var plate=LeafMorphology.Project(g,camera);
            item.Strokes.AddRange(plate.Strokes);
            foreach(var ring in plate.Strokes.Where(x=>x.IsClosed && x.Kind==StrokeKind.Outline))
                item.Occluders.Add(new Polygon(ring.Points.Take(ring.Points.Count-1)));
            items.Add(item);
        }
        var drawing=new Drawing();
        drawing.Compose(items);
        return DetailLevels.Apply(new Plate(drawing.Strokes,title,"Isolated leaf topology experiment",camera.Kind),level);
    }
}
