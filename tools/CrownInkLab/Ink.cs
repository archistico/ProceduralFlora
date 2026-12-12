using System.Globalization;
using System.Text;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.CrownLightLab;
using ProceduralFlora.OrganicMassLab;

namespace ProceduralFlora.CrownInkLab;

/// <summary>One projected support with even-odd containment, including holes.</summary>
internal sealed class Support
{
    internal Vec2[][] Loops { get; }
    internal double MinX { get; }
    internal double MaxX { get; }
    internal double MinY { get; }
    internal double MaxY { get; }
    internal string Path { get; }
    internal Support(Vec2[][] loops)
    {
        Loops=loops;
        var all=loops.SelectMany(l=>l).ToArray();
        if(all.Length==0)throw new InvalidOperationException("Empty support.");
        MinX=all.Min(p=>p.X);MaxX=all.Max(p=>p.X);MinY=all.Min(p=>p.Y);MaxY=all.Max(p=>p.Y);
        Path=string.Join(" ",loops.Select(l=>Ink.Polyline(l)+" Z"));
    }
    internal bool Contains(Vec2 p)
    {
        if(p.X<MinX||p.X>MaxX||p.Y<MinY||p.Y>MaxY)return false;
        bool inside=false;
        foreach(var loop in Loops)for(int i=0,j=loop.Length-1;i<loop.Length;j=i++)
        {
            var a=loop[i];var b=loop[j];
            if((a.Y>p.Y)!=(b.Y>p.Y)&&p.X<(b.X-a.X)*(p.Y-a.Y)/(b.Y-a.Y)+a.X)inside=!inside;
        }
        return inside;
    }
}

/// <summary>Read-only projection and the LE11E local tone for one O2 instance.</summary>
internal sealed record Instance(Support Shape,Vec2 Center,double Scale,double CenterDepth,double Macro,Lighting Light)
{
    internal Lighting.Sample SampleAt(Vec2 p)
    {
        var q=(p-Center)/Scale;
        double step=2*Projection.Half/Lighting.Cells;
        int x=(int)Math.Floor((q.X+Projection.Half)/step),y=(int)Math.Floor((q.Y+Projection.Half)/step);
        return x<0||y<0||x>=Lighting.Cells||y>=Lighting.Cells?default:Light.Samples[y*Lighting.Cells+x];
    }
    internal double Tone(Lighting.Sample s)=>.45*s.Wrap+.55*Macro;
}

/// <summary>Factorial graphic experiment; no geometric changes and no extra botanical organs.</summary>
internal static class Ink
{
    internal sealed record EdgeResult(string Path,double Total,double Covered,double Omitted);
    internal sealed record TextureResult(string Detail,string Hatch,int Details,int Hatches);
    internal sealed record DepthResult(int Overlaps,int Disagreements,int SignificantDisagreements,double MaxGap);
    internal static string F(double d)=>d.ToString("0.######",CultureInfo.InvariantCulture);
    internal static string Polyline(IEnumerable<Vec2> points)=>"M"+string.Join(" L",points.Select(p=>$"{F(p.X)} {F(p.Y)}"));

    /// <summary>Interrupt only short contour spans sampled inside another projected support.
    /// Exposed spans always stay inked; classification is sampled, not an exact polygon union.</summary>
    internal static EdgeResult SelectEdges(Support own,Support[] others,string seed)
    {
        double total=0,covered=0,omitted=0;
        var rng=Rng.FromString(seed);var path=new StringBuilder();
        foreach(var loop in own.Loops)
        {
            bool continuing=false;
            // Vary intervals along arclength, not by polygon vertex index.
            double remaining=rng.Range(.8,2.4);bool quiet=rng.Chance(.55);
            for(int j=0;j<loop.Length;j++)
            {
                var a=loop[j];var b=loop[(j+1)%loop.Length];var length=(b-a).Length;
                if(length<=1e-10)continue;
                int pieces=(int)Math.Ceiling(length/.45);
                for(int k=0;k<pieces;k++)
                {
                    var start=a+(b-a)*((double)k/pieces);var end=a+(b-a)*((double)(k+1)/pieces);
                    var mid=(start+end)*.5;double len=(end-start).Length;
                    if(remaining<=0){remaining=rng.Range(.8,2.4);quiet=rng.Chance(.55);}
                    remaining-=len;total+=len;
                    bool overlap=others.Any(o=>o.Contains(start)&&o.Contains(mid)&&o.Contains(end));
                    if(overlap)covered+=len;
                    if(overlap&&quiet){omitted+=len;continuing=false;continue;}
                    if(!continuing)path.Append($"M{F(start.X)} {F(start.Y)} ");
                    path.Append($"L{F(end.X)} {F(end.Y)} ");continuing=true;
                }
            }
        }
        if(omitted>covered+1e-8||covered>total+1e-8)throw new InvalidOperationException("Edge length accounting failed.");
        return new(path.ToString(),total,covered,omitted);
    }

    /// <summary>Legacy arc marks in mid-tones and separate short engraving-like strokes in shadows.
    /// Both streams are independent; SVG clipping is applied by the caller.</summary>
    internal static TextureResult Texture(Instance m,Vec2 towardLight,string seed)
    {
        var details=new StringBuilder();var hatch=new StringBuilder();int nd=0,nh=0;
        var rng=Rng.FromString(seed).Fork("detail");var shape=m.Shape;
        const double detailStep=2.65,hatchStep=1.55;
        for(double y=shape.MinY+detailStep*.5;y<shape.MaxY;y+=detailStep)
        for(double x=shape.MinX+detailStep*.5;x<shape.MaxX;x+=detailStep)
        {
            var q=new Vec2(x+rng.Range(-.44,.44)*detailStep,y+rng.Range(-.44,.44)*detailStep);
            if(!shape.Contains(q))continue;
            var sample=m.SampleAt(q);if(!sample.Hit)continue;
            double dark=1-m.Tone(sample);
            // Legacy-inspired mid-tone bias and low-frequency grouping, no simulated additional leaves.
            double patch=.75+.25*Math.Sin(q.X*.19+q.Y*.23+Rng.Hash(seed)%31);
            double probability=.85*patch*(.08+.9*Math.Sin(Math.PI*Math.Min(1,dark*1.1)));
            if(!rng.Chance(probability))continue;
            var mark=Shapes.Mark(LeafMark.Arc,q,2.25*rng.Range(.74,1.18),towardLight,rng);
            if(mark is null||mark.Count<2)continue;
            details.Append(Polyline(mark)).Append(' ');nd++;
        }
        rng=Rng.FromString(seed).Fork("hatch");
        for(double y=shape.MinY+hatchStep*.5;y<shape.MaxY;y+=hatchStep)
        for(double x=shape.MinX+hatchStep*.5;x<shape.MaxX;x+=hatchStep)
        {
            var q=new Vec2(x+rng.Range(-.40,.40)*hatchStep,y+rng.Range(-.40,.40)*hatchStep);
            if(!shape.Contains(q))continue;
            var sample=m.SampleAt(q);if(!sample.Hit)continue;
            double dark=1-m.Tone(sample);
            if(!rng.Chance(Math.Clamp((dark-.43)*1.5,0,.8)))continue;
            var d=Vec2.FromAngle(-Math.PI/4+rng.Range(-.12,.12),rng.Range(.45,1.15));
            hatch.Append(Polyline(new[]{q-d,q+d})).Append(' ');nh++;
        }
        return new(details.ToString(),hatch.ToString(),nd,nh);
    }

    /// <summary>Measure sampled disagreement between whole-mass painter order and front-depth estimates.
    /// Does not change the drawing order; the light map uses nearest cell lookup.</summary>
    internal static DepthResult DepthAudit(Instance[] masses)
    {
        int overlaps=0,different=0,significant=0;double maxGap=0;
        const double step=2;
        for(double y=masses.Min(m=>m.Shape.MinY)+step*.5;y<masses.Max(m=>m.Shape.MaxY);y+=step)
        for(double x=masses.Min(m=>m.Shape.MinX)+step*.5;x<masses.Max(m=>m.Shape.MaxX);x+=step)
        {
            var q=new Vec2(x,y);int hits=0,front=-1,painter=-1;
            double frontDepth=double.NegativeInfinity,painterDepth=double.NegativeInfinity;
            for(int i=0;i<masses.Length;i++)
            {
                var m=masses[i];if(!m.Shape.Contains(q))continue;
                var s=m.SampleAt(q);if(!s.Hit)continue;
                double d=m.CenterDepth+s.Depth*m.Scale;hits++;
                if(d>=frontDepth){frontDepth=d;front=i;}
                if(painter<0||m.CenterDepth>=masses[painter].CenterDepth){painter=i;painterDepth=d;}
            }
            if(hits<2)continue;
            overlaps++;
            if(front==painter)continue;
            different++;double gap=frontDepth-painterDepth;maxGap=Math.Max(maxGap,gap);
            if(gap>.5)significant++;
        }
        return new(overlaps,different,significant,maxGap);
    }

    /// <summary>Small deterministic contour/holes check, executed by the lab before tree generation.</summary>
    internal static void SelfCheck()
    {
        Vec2[] Square(double x,double y,double size)=>[new(x,y),new(x+size,y),new(x+size,y+size),new(x,y+size)];
        var square=new Support([Square(0,0,10)]);var hole=new Support([Square(0,0,10),Square(3,3,4)]);
        if(!hole.Contains(new(1,1))||hole.Contains(new(5,5))||hole.Contains(new(11,1)))throw new InvalidOperationException("Even-odd containment failed.");
        var none=SelectEdges(square,[],"self-check");
        if(Math.Abs(none.Total-40)>1e-8||none.Covered!=0||none.Omitted!=0)throw new InvalidOperationException("Exposed contour changed.");
        var cover=new Support([Square(-2,-2,14)]);
        var a=SelectEdges(square,[cover],"self-check");var b=SelectEdges(square,[cover],"self-check");
        if(a!=b||Math.Abs(a.Covered-40)>1e-8||a.Omitted<=0||a.Omitted>=a.Total)throw new InvalidOperationException("Covered contour check failed.");
        var partial=SelectEdges(square,[new Support([Square(5,-2,14)])],"self-check");
        if(partial.Omitted<=0||partial.Omitted>=partial.Covered||partial.Covered>=20)throw new InvalidOperationException("Partial coverage check failed.");
        var opening=new Support([Square(-2,-2,14),Square(-1,-1,12)]);
        var inHole=SelectEdges(square,[opening],"self-check");
        if(inHole.Covered!=0||inHole.Omitted!=0)throw new InvalidOperationException("Contour inside a hole was suppressed.");
    }
}
