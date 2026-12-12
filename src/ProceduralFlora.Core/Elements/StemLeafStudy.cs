using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Elements;

/// <summary>Stem-dependent leaf base and attachment experiments.</summary>
public enum StemLeafKind
{
    /// <summary>Open basal collar partially embracing the stem.</summary>
    Clasping,
    /// <summary>Long open sheath surrounding most of the stem circumference.</summary>
    Sheath,
    /// <summary>Connected blade surrounding a real stem opening.</summary>
    Perfoliate,
}

/// <summary>Sampled open collar or annular surface with a real cylindrical supporting stem.</summary>
/// <param name="Kind">Attachment study type.</param>
/// <param name="StemBase">Lower circular stem section, implicit closure.</param>
/// <param name="StemTop">Upper circular stem section, implicit closure.</param>
/// <param name="InnerEdge">First material boundary: lower collar or inner annular hole.</param>
/// <param name="OuterEdge">Second material boundary: upper collar or outer annular edge.</param>
/// <param name="Blade">Separate distal lamina attached to the upper collar; null for an annulus.</param>
/// <param name="Panels">Ordered quadrilateral material patches spanning corresponding edges.</param>
public sealed record StemLeafGeometry(StemLeafKind Kind,Vec3[] StemBase,Vec3[] StemTop,Vec3[] InnerEdge,Vec3[] OuterEdge,
    LeafGeometry? Blade,Vec3[][] Panels);

/// <summary>Diagnostic 3D stem attachments, not a production plant renderer.</summary>
public static class StemLeafStudy
{
    /// <summary>Samples the stem and a collar or annular leaf at a common node. All dimensions are world units.</summary>
    /// <param name="kind">Stem attachment geometry.</param>
    /// <param name="node">Common attachment node in world coordinates.</param>
    /// <param name="forward">Nonzero longitudinal direction of the stem.</param>
    /// <param name="across">Transverse reference direction.</param>
    /// <param name="stemRadius">Stem radius in world units, from 0.025 through 0.14.</param>
    /// <returns>Sampled stem boundaries, material panels and optional distal blade.</returns>
    public static StemLeafGeometry Build(StemLeafKind kind,Vec3 node,Vec3 forward,Vec3 across,double stemRadius=.09)
    {
        if(!Enum.IsDefined(kind)||!ComplexLeafMorphology.InRange(stemRadius,.025,.14)) throw new ArgumentOutOfRangeException(nameof(kind));
        var(h,s,n)=LeafFrame.Create(node,forward,across);
        Vec3 Radial(double a,double r)=> (s*Math.Cos(a)+n*Math.Sin(a))*r;
        Vec3[] Stem(double y)=>Enumerable.Range(0,64).Select(i=>node+h*y+Radial(2*Math.PI*i/64,stemRadius)).ToArray();
        bool annular=kind==StemLeafKind.Perfoliate;
        double span=kind switch {StemLeafKind.Clasping=>2.1,StemLeafKind.Sheath=>2.85,_=>Math.PI};
        double radius=stemRadius+.012;
        var inner=new Vec3[annular?64:65];
        var outer=new Vec3[inner.Length];
        for(int i=0;i<inner.Length;i++)
        {
            double a=annular?2*Math.PI*i/inner.Length:span*(2*i/64d-1);
            if(annular)
            {
                // The lamina has an actual hole; the stem never intersects the material panels.
                inner[i]=node+Radial(a,radius);
                outer[i]=node+Radial(a,.43+.13*Math.Cos(a));
            }
            else
            {
                double f=Math.Abs(a)/span;
                double top=-.07*f*f;
                double bottom=kind==StemLeafKind.Sheath?-.43:-.13-.05*f;
                inner[i]=node+Radial(a,radius)+h*bottom;
                outer[i]=node+Radial(a,radius)+h*top;
            }
        }
        LeafGeometry? blade=null;
        if(!annular)
        {
            var direction=(s*.82+h*.57).Normalized();
            // Actual upper collar vertex shared with the distal lamina.
            blade=LeafMorphology.Build(new LeafSpec {Shape=LeafShape.Lanceolate,Length=1.05,Width=.38,Petiole=0,VeinPairs=5},outer[32],direction,n);
        }
        int count=annular?inner.Length:inner.Length-1;
        var panels=Enumerable.Range(0,count).Select(i=>new[]{inner[i],inner[(i+1)%inner.Length],outer[(i+1)%inner.Length],outer[i]}).ToArray();
        return new(kind,Stem(-.55),Stem(.55),inner,outer,blade,panels);
    }

    /// <summary>Projects the actual boundaries and selected panel edges as a transparent diagnostic drawing.
    /// No exact hidden-surface removal or stem/leaf fusion is asserted.</summary>
    /// <param name="geometry">Previously constructed world-space organ or assembly.</param>
    /// <param name="camera">Single elevation, plan or axonometric view.</param>
    /// <param name="level">Requested vector detail level.</param>
    /// <param name="title">Plate title.</param>
    /// <returns>Projected diagnostic vector plate.</returns>
    public static Plate Project(StemLeafGeometry geometry,Camera camera,DetailLevel level=DetailLevel.Illustrative,string title="Stem attachment study")
    {
        DetailLevels.Validate(level);
        if(camera.Kind is not (ViewKind.Elevation or ViewKind.Plan or ViewKind.Axonometric)) throw new ArgumentException("Single view required.",nameof(camera));
        var strokes=new List<Stroke>();
        void Add(IEnumerable<Vec3> p,StrokeKind kind)
        {
            var line=p.Select(camera.Project).ToList();
            if(PolyOps.Length(line)>1e-10) strokes.Add(new Stroke(line,kind));
        }
        var hull=PolyOps.ConvexHull(geometry.StemBase.Concat(geometry.StemTop).Select(camera.Project));
        if(hull.Count>=3) strokes.Add(new Stroke(new Polygon(hull).ToClosedPolyline(),StrokeKind.Outline));
        bool closed=geometry.Kind==StemLeafKind.Perfoliate;
        Add(closed?geometry.InnerEdge.Append(geometry.InnerEdge[0]):geometry.InnerEdge,StrokeKind.Outline);
        Add(closed?geometry.OuterEdge.Append(geometry.OuterEdge[0]):geometry.OuterEdge,StrokeKind.Outline);
        if(!closed)
        {
            Add([geometry.InnerEdge[0],geometry.OuterEdge[0]],StrokeKind.Outline);
            Add([geometry.InnerEdge[^1],geometry.OuterEdge[^1]],StrokeKind.Outline);
        }
        for(int i=0;i<geometry.InnerEdge.Length;i+=8) Add([geometry.InnerEdge[i],geometry.OuterEdge[i]],StrokeKind.Detail);
        if(geometry.Blade is { } blade) strokes.AddRange(LeafMorphology.Project(blade,camera).Strokes);
        return DetailLevels.Apply(new Plate(strokes,title,"Stem attachment material wireframe (no hidden-line removal)",camera.Kind),level);
    }
}
