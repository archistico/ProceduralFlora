using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.OrganicMassLab;

/// <summary>Sampled orthographic projection of implicit volumes. No convex hull or interval filling.
/// Marching triangles retains multiple contours and holes at the chosen resolution.</summary>
internal static class Projection
{
    internal const double Half=18;
    internal static readonly double[] Blends=[0,0,.65,1.3];
    internal sealed record Result(Vec2[][] Loops,double Area);
    private readonly record struct Edge(int A,int B)
    {
        internal static Edge Between(int a,int b)=>a<b?new(a,b):new(b,a);
    }

    /// <summary>Evaluate the same world field for four variants on orthographic rays.</summary>
    internal static Result[] Build(Lobe[] lobes,Camera camera,int n)
    {
        int side=n+1; double step=2*Half/n;
        double[][] fields=Enumerable.Range(0,4).Select(_=>new double[side*side]).ToArray();
        for(int j=0;j<=n;j++)for(int i=0;i<=n;i++)
        {
            var p=camera.Right*(-Half+i*step)-camera.Up*(-Half+j*step)-camera.Toward*Half;
            double a0=-1e9,a1=-1e9,a2=-1e9,a3=-1e9;
            for(int k=0;k<=n;k++)
            {
                var q=p+camera.Toward*(k*step);
                double f=lobes[0].Field(q),g=lobes[1].Field(q),h=lobes[2].Field(q);
                a0=Math.Max(a0,f); a1=Math.Max(a1,Math.Max(f,Math.Max(g,h)));
                a2=Math.Max(a2,Specimens.SmoothMax(Specimens.SmoothMax(f,g,Blends[2]),h,Blends[2]));
                a3=Math.Max(a3,Specimens.SmoothMax(Specimens.SmoothMax(f,g,Blends[3]),h,Blends[3]));
            }
            int index=j*side+i;
            fields[0][index]=a0;fields[1][index]=a1;fields[2][index]=a2;fields[3][index]=a3;
        }
        return fields.Select(f=>Trace(f,n)).ToArray();
    }

    /// <summary>Extract contour segments from a triangulated scalar grid and join exact shared edge keys.</summary>
    private static Result Trace(double[] field,int n)
    {
        int side=n+1;double step=2*Half/n;
        var points=new Dictionary<Edge,Vec2>();var graph=new Dictionary<Edge,List<Edge>>();
        double area=0;
        Vec2 Point(int id)=>new(-Half+(id%side)*step,-Half+(id/side)*step);
        // Avoid a vertex exactly on the level, consistently on all adjacent triangles.
        for(int i=0;i<field.Length;i++)if(field[i]==0)field[i]=1e-12;
        for(int i=0;i<=n;i++)if(field[i]>=0||field[n*side+i]>=0||field[i*side]>=0||field[i*side+n]>=0)
            throw new InvalidOperationException("Projection clipped by frame.");
        Edge Crossing(int a,int b)
        {
            var e=Edge.Between(a,b);
            if(!points.ContainsKey(e))points.Add(e,Point(a)+(Point(b)-Point(a))*(field[a]/(field[a]-field[b])));
            return e;
        }
        void Join(Edge a,Edge b)
        {
            if(!graph.TryGetValue(a,out var x))graph.Add(a,x=[]);
            if(!graph.TryGetValue(b,out var y))graph.Add(b,y=[]);
            x.Add(b);y.Add(a);
        }
        void Triangle(int a,int b,int c)
        {
            int[] ids=[a,b,c];var pos=ids.Where(i=>field[i]>0).ToArray();
            if(pos.Length==0)return;
            double full=step*step*.5;
            if(pos.Length==3){area+=full;return;}
            var neg=ids.Where(i=>field[i]<0).ToArray();
            int lone=pos.Length==1?pos[0]:neg[0];var other=pos.Length==1?neg:pos;
            var e1=Crossing(lone,other[0]);var e2=Crossing(lone,other[1]);Join(e1,e2);
            double fraction=field[lone]/(field[lone]-field[other[0]])*field[lone]/(field[lone]-field[other[1]]);
            area+=full*(pos.Length==1?fraction:1-fraction);
        }
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)
        {
            int a=j*side+i,b=a+1,c=a+side,d=c+1;Triangle(a,b,d);Triangle(a,d,c);
        }
        if(graph.Count==0||graph.Values.Any(v=>v.Count!=2))throw new InvalidOperationException("Open or degenerate contour.");
        var seen=new HashSet<Edge>();var loops=new List<Vec2[]>();
        foreach(var start in graph.Keys)
        {
            if(seen.Contains(start))continue;
            var loop=new List<Vec2>();Edge current=start,previous=default;
            do
            {
                if(!seen.Add(current))throw new InvalidOperationException("Contour revisited before closure.");
                loop.Add(points[current]);var next=graph[current];var selected=next[0]==previous?next[1]:next[0];previous=current;current=selected;
            }while(current!=start);
            if(loop.Count<3)throw new InvalidOperationException("Degenerate contour loop.");
            loops.Add(loop.ToArray());
        }
        if(!double.IsFinite(area)||area<=0)throw new InvalidOperationException("Invalid projected area.");
        return new(loops.ToArray(),area);
    }
}
