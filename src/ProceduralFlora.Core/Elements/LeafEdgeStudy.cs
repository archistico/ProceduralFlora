using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Elements;

/// <summary>Special blade geometries that do not fit all combinations of the R34 width-profile contract.</summary>
public enum LeafEdgeKind
{
    /// <summary>Irregular, torn-looking incisions.</summary>
    Lacerate,
    /// <summary>Deep bilateral incisions retaining a continuous median strip.</summary>
    Pinnatifid,
    /// <summary>Deep lobes radiating from a common basal region, not separate leaflets.</summary>
    Palmatifid,
    /// <summary>Transversely rolled-back margin.</summary>
    Revolute,
    /// <summary>Shallow distal notch.</summary>
    Emarginate,
    /// <summary>Broad two-lobed distal cap with a deeper notch.</summary>
    Obcordate,
    /// <summary>Rounded shoulder transitioning into a distinct point.</summary>
    Cuspidate,
    /// <summary>Short abrupt distal point.</summary>
    Mucronate,
    /// <summary>Unequal proximal termination on either side of the midrib.</summary>
    Oblique,
}

/// <summary>Isolated special specimen dimensions, in world units.</summary>
public sealed record LeafEdgeSpec
{
    /// <summary>Special geometric study.</summary>
    public LeafEdgeKind Kind { get; init; }
    /// <summary>Adult nominal attachment-to-apex blade length.</summary>
    public double Length { get; init; } = 1.4;
    /// <summary>Adult nominal full blade width.</summary>
    public double Width { get; init; } = .9;
    /// <summary>Adult petiole length.</summary>
    public double Petiole { get; init; } = .20;
}

/// <summary>Blade and optional sampled transverse sections of the rolled surface.</summary>
/// <param name="Blade">Actual boundary, median axis, veins and petiole.</param>
/// <param name="Sections">Material cross sections for the revolute diagnostic, otherwise empty.</param>
/// <param name="FoldRails">Two longitudinal lines at the start of the rolled margin, otherwise empty.</param>
public sealed record LeafEdgeGeometry(LeafGeometry Blade, Vec3[][] Sections, Vec3[][] FoldRails);

/// <summary>Special leaves for the isolated laboratory; no changes to R34 profiles or production plants.</summary>
public static class LeafEdgeStudy
{
    private const int Steps = 192;

    /// <summary>Builds a connected lamina, with dimensions scaled around a fixed attachment.</summary>
    /// <param name="spec">Special leaf geometry and dimensions in world units.</param>
    /// <param name="attachment">Fixed attachment in world coordinates.</param>
    /// <param name="forward">Nonzero longitudinal direction.</param>
    /// <param name="across">Transverse reference not parallel to the longitudinal direction.</param>
    /// <param name="maturity">Development fraction in [0,1].</param>
    /// <returns>Sampled leaf geometry with optional folded or rolled material sections.</returns>
    public static LeafEdgeGeometry Build(LeafEdgeSpec spec, Vec3 attachment, Vec3 forward, Vec3 across, double maturity = 1)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (!Enum.IsDefined(spec.Kind) || !ComplexLeafMorphology.InRange(spec.Length,.01,100) ||
            !ComplexLeafMorphology.InRange(spec.Width,.005,2*spec.Length) ||
            !ComplexLeafMorphology.InRange(spec.Petiole,0,spec.Length) || !ComplexLeafMorphology.InRange(maturity,0,1))
            throw new ArgumentOutOfRangeException(nameof(spec));
        var (h,s,n)=LeafFrame.Create(attachment,forward,across);
        if (maturity==0) return new(new(attachment,attachment,[],[],[],[]),[],[]);
        double l=spec.Length*maturity, w=.5*spec.Width*Math.Pow(maturity,1.35);
        var b=attachment+h*(spec.Petiole*maturity);
        Vec3[] petiole=spec.Petiole>0 ? [attachment,b] : [];
        Vec3 Flat(double x,double t) => b+s*(w*x)+h*(l*t);
        var veins=new List<Vec3[]>();
        if(spec.Kind==LeafEdgeKind.Palmatifid)
        {
            // Angularly ordered radial boundary: lobes remain joined at a common blade base.
            Vec3 Fan(double u,double f)
            {
                double a=(2*u-1)*1.35;
                double r=Math.Pow(Math.Max(0,Math.Sin(Math.PI*u)),.4)*(.25+.75*Math.Pow(.5+.5*Math.Cos(10*Math.PI*(u-.5)),.65));
                return Flat(f*r*Math.Sin(a)/Math.Sin(1.35),f*r*Math.Cos(a));
            }
            var ring=new[] {b}.Concat(Enumerable.Range(1,Steps-1).Select(i=>Fan(i/(double)Steps,1))).ToArray();
            foreach(double u in new[] {.1,.3,.7,.9}) veins.Add([b,Fan(u,.86)]);
            return new(new(attachment,b,ring,[b,Fan(.5,1)],veins.ToArray(),petiole),[],[]);
        }
        bool tip=spec.Kind is LeafEdgeKind.Emarginate or LeafEdgeKind.Obcordate or LeafEdgeKind.Cuspidate or LeafEdgeKind.Mucronate;
        double WidthAt(double t,int sign)
        {
            double p=t<=0||t>=1 ? 0 : Math.Pow(Math.Sin(Math.PI*t),.75);
            double fade=Math.Min(1,Math.Min(t,1-t)*12);
            if(spec.Kind==LeafEdgeKind.Pinnatifid)
                p*=1-.78*fade*Math.Pow(.5+.5*Math.Cos(10*Math.PI*t),1.25);
            else if(spec.Kind==LeafEdgeKind.Lacerate)
            {
                // Nonperiodic ordered knots; each side has its own tear depths and phases.
                double[] knots=sign>0 ? [1,.98,.30,.91,.72,.24,1,.48,.96,.58,.90,1] :
                    [1,.75,.22,.85,.53,1,.32,.93,.69,.38,.95,1];
                double v=t*(knots.Length-1);
                int i=Math.Min(knots.Length-2,(int)v);
                p*=1-fade*(1-(knots[i]+(knots[i+1]-knots[i])*(v-i)));
            }
            return p;
        }
        Vec3 Point(double t,double f,int sign)
        {
            double half=WidthAt(t,sign)*w, x=half*f;
            if(spec.Kind==LeafEdgeKind.Oblique && t<.5)
                t+=sign*.10*f*Math.Sin(2*Math.PI*t);
            if(spec.Kind==LeafEdgeKind.Revolute && f>.72 && half>0)
            {
                // Preserve transverse material arc length on the outer 28%, roll towards the underside.
                double radius=.28*half/(.65*Math.PI), a=(x-.72*half)/radius;
                return b+h*(l*t)+s*(sign*(.72*half+radius*Math.Sin(a)))-n*(radius*(1-Math.Cos(a)));
            }
            return b+h*(l*t)+s*(sign*x);
        }
        double axisEnd=1;
        Vec3[] outline;
        if(tip)
        {
            // x decreases monotonically through the cap while t may reverse to create a notch.
            double k=WidthAt(.8,1);
            var half=Enumerable.Range(0,Steps+1).Select(i=>new Vec2(WidthAt(.8*i/Steps,1),.8*i/Steps)).ToList();
            void Curve(Vec2 c1,Vec2 c2,Vec2 end)
            {
                var start=half[^1];
                for(int i=1;i<=32;i++)
                {
                    double t=i/32d,u=1-t;
                    half.Add(start*(u*u*u)+c1*(3*u*u*t)+c2*(3*u*t*t)+end*(t*t*t));
                }
            }
            if(spec.Kind is LeafEdgeKind.Emarginate or LeafEdgeKind.Obcordate)
            {
                axisEnd=spec.Kind==LeafEdgeKind.Obcordate?.875:.955;
                Curve(new(k*.98,.92),new(k*.78,1),new(k*.52,1));
                Curve(new(k*.26,1),new(k*.09,axisEnd+.015),new(0,axisEnd));
            }
            else
            {
                double shoulder=spec.Kind==LeafEdgeKind.Cuspidate?.90:.966;
                double neck=spec.Kind==LeafEdgeKind.Cuspidate?.15:.06;
                Curve(new(k*.92,shoulder),new(k*.40,shoulder-.025),new(k*neck,shoulder));
                Curve(new(k*neck*.45,shoulder+.01),new(k*neck*.35,.99),new(0,1));
            }
            outline=half.Select(p=>Flat(p.X,p.Y)).Concat(half.Skip(1).SkipLast(1).Reverse().Select(p=>Flat(-p.X,p.Y))).ToArray();
        }
        else
        {
            outline=Enumerable.Range(0,Steps+1).Select(i=>Point(i/(double)Steps,1,1))
                .Concat(Enumerable.Range(1,Steps-1).Reverse().Select(i=>Point(i/(double)Steps,1,-1))).ToArray();
        }
        for(int j=0;j<6;j++)
        {
            double t0=.12+j*.095;
            foreach(int sign in new[] {-1,1})
                veins.Add(Enumerable.Range(0,17).Select(i=>Point(t0+.10*i/16d,.84*i/16d,sign)).ToArray());
        }
        var blade=new LeafGeometry(attachment,b,outline,Enumerable.Range(0,49).Select(i=>Flat(0,axisEnd*i/48d)).ToArray(),veins.ToArray(),petiole);
        if(spec.Kind!=LeafEdgeKind.Revolute) return new(blade,[],[]);
        var sections=Enumerable.Range(1,9).Select(j=>Enumerable.Range(0,49).Select(i=>
        {
            double f=2*i/48d-1;
            return Point(j/10d,Math.Abs(f),f<0?-1:1);
        }).ToArray()).ToArray();
        var rails=new[] {-1,1}.Select(sign=>Enumerable.Range(0,Steps+1).Select(i=>Point(i/(double)Steps,.72,sign)).ToArray()).ToArray();
        return new(blade,sections,rails);
    }

    /// <summary>Projects flat studies normally; rolled studies deliberately expose a material wireframe, not exact hidden-line rendering.</summary>
    /// <param name="geometry">Previously constructed world-space organ or assembly.</param>
    /// <param name="camera">Single elevation, plan or axonometric view.</param>
    /// <param name="level">Requested vector detail level.</param>
    /// <param name="title">Plate title.</param>
    /// <returns>Projected diagnostic vector plate.</returns>
    public static Plate Project(LeafEdgeGeometry geometry,Camera camera,DetailLevel level=DetailLevel.Illustrative,string title="Special leaf")
    {
        if(geometry.Sections.Length==0) return LeafMorphology.Project(geometry.Blade,camera,level,title);
        DetailLevels.Validate(level);
        if(camera.Kind is not (ViewKind.Elevation or ViewKind.Plan or ViewKind.Axonometric)) throw new ArgumentException("Single view required.",nameof(camera));
        var strokes=new List<Stroke>();
        void Add(IEnumerable<Vec3> p,StrokeKind kind)
        {
            var line=p.Select(camera.Project).ToList();
            if(PolyOps.Length(line)>1e-10) strokes.Add(new Stroke(line,kind));
        }
        Add(geometry.Blade.Ring.Append(geometry.Blade.Ring[0]),StrokeKind.Outline);
        Add(geometry.Blade.Petiole,StrokeKind.Outline);
        Add(geometry.Blade.Midrib,StrokeKind.Detail);
        foreach(var line in geometry.FoldRails.Concat(geometry.Sections)) Add(line,StrokeKind.Detail);
        return DetailLevels.Apply(new Plate(strokes,title,"Rolled margin material wireframe (no hidden-line removal)",camera.Kind),level);
    }
}
