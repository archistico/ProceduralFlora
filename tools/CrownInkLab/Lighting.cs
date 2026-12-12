using System.Globalization;
using System.Text;
using ProceduralFlora.Geometry;
using ProceduralFlora.OrganicMassLab;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.CrownLightLab;

/// <summary>Diagnostic front-surface sampling of the unchanged O2 field. Positive field is inside.</summary>
internal sealed class Lighting
{
    internal const int Cells=96;
    internal const int RaySteps=192;
    internal const int Bands=7;
    internal static readonly Vec3 WorldLight=new Vec3(-.55,1,.45).Normalized();
    internal readonly record struct Sample(bool Hit,double Direct,double Wrap,double Residual,double Facing,double Depth);
    internal Sample[] Samples { get; }
    internal int Hits { get; }
    internal double MaxResidual { get; }
    internal double MinFacing { get; }

    private static double Field(Lobe[] lobes,Vec3 p)=>Specimens.SmoothMax(
        Specimens.SmoothMax(lobes[0].Field(p),lobes[1].Field(p),Projection.Blends[2]),lobes[2].Field(p),Projection.Blends[2]);

    /// <summary>Ray march from the viewer, bisect the first sampled entry, then differentiate the field.</summary>
    internal Lighting(Lobe[] lobes,Camera local,int yaw)
    {
        double a=yaw*Math.PI/180, c=Math.Cos(a),s=Math.Sin(a);
        var light=new Vec3(c*WorldLight.X-s*WorldLight.Z,WorldLight.Y,s*WorldLight.X+c*WorldLight.Z);
        const double half=Projection.Half,step=2*half/Cells,depthStep=2*half/RaySteps,eps=.002;
        Samples=new Sample[Cells*Cells];int hits=0;double maxResidual=0,minFacing=1;
        for(int j=0;j<Cells;j++)for(int i=0;i<Cells;i++)
        {
            var basePoint=local.Right*(-half+(i+.5)*step)-local.Up*(-half+(j+.5)*step);
            double outside=half;
            if(Field(lobes,basePoint+local.Toward*outside)>=0)throw new InvalidOperationException("Front bound clipped.");
            for(int k=1;k<=RaySteps;k++)
            {
                double inside=half-k*depthStep;
                if(Field(lobes,basePoint+local.Toward*inside)<0){outside=inside;continue;}
                for(int b=0;b<20;b++)
                {
                    double mid=(inside+outside)*.5;
                    if(Field(lobes,basePoint+local.Toward*mid)>=0)inside=mid;else outside=mid;
                }
                var p=basePoint+local.Toward*((inside+outside)*.5);
                double residual=Math.Abs(Field(lobes,p));
                var ex=new Vec3(eps,0,0);var ey=new Vec3(0,eps,0);var ez=new Vec3(0,0,eps);
                var normal=new Vec3(Field(lobes,p-ex)-Field(lobes,p+ex),Field(lobes,p-ey)-Field(lobes,p+ey),Field(lobes,p-ez)-Field(lobes,p+ez)).Normalized();
                double facing=normal.Dot(local.Toward),dot=normal.Dot(light);
                if(!double.IsFinite(residual+facing+dot)||residual>1e-5||Math.Abs(normal.Dot(normal)-1)>1e-8||facing<-.03)
                    throw new InvalidOperationException($"Invalid front normal/root: {residual}, {facing}");
                Samples[j*Cells+i]=new(true,Math.Clamp(dot,0,1),Math.Clamp((dot+.6)/1.6,0,1),residual,facing,(inside+outside)*.5);
                hits++;maxResidual=Math.Max(maxResidual,residual);minFacing=Math.Min(minFacing,facing);break;
            }
        }
        if(hits==0)throw new InvalidOperationException("Empty lighting map.");
        Hits=hits;MaxResidual=maxResidual;MinFacing=minFacing;
    }

    internal static int Gray(double value)=> (int)Math.Round(104+140*Math.Clamp(value,0,1));
    internal static string Color(int gray)=>$"#{gray:x2}{gray:x2}{gray:x2}";
    private static string F(double d)=>d.ToString("0.######",CultureInfo.InvariantCulture);

    /// <summary>Emit vector tone strips grouped by band. The calling SVG clips them to the shared O2 outline.</summary>
    internal string Paths(bool wrap)
    {
        var paths=Enumerable.Range(0,Bands).Select(_=>new StringBuilder()).ToArray();
        int Level(Sample s)=>!s.Hit?-1:Math.Clamp((int)Math.Round((wrap?s.Wrap:s.Direct)*(Bands-1)),0,Bands-1);
        double step=2*Projection.Half/Cells;
        for(int j=0;j<Cells;j++)
        {
            int i=0;
            while(i<Cells)
            {
                int level=Level(Samples[j*Cells+i]),end=i+1;
                while(end<Cells&&Level(Samples[j*Cells+end])==level)end++;
                if(level>=0)
                {
                    double x=-Projection.Half+i*step,y=-Projection.Half+j*step,w=(end-i)*step;
                    paths[level].Append($"M{F(x)} {F(y)}h{F(w)}v{F(step)}h-{F(w)}Z ");
                }
                i=end;
            }
        }
        return string.Concat(paths.Select((p,i)=>p.Length==0?"":$"<path d='{p}' fill='{Color(Gray((double)i/(Bands-1)))}'/>"));
    }
}
