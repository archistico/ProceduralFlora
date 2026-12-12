using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ProceduralFlora.Geometry;
using ProceduralFlora.LegacyFormLab;
using ProceduralFlora.Rendering;

if (args.Length != 3 || !int.TryParse(args[1],out int repetitions) || repetitions is < 10 or > 10000)
    throw new ArgumentException("Expected: new-output-directory repetitions (10–10000) LE02-reference-json");
string output = Path.GetFullPath(args[0]);
if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Choose a new output directory.");
using var reference = JsonDocument.Parse(File.ReadAllText(args[2]));
var expected = reference.RootElement.GetProperty("Cases").EnumerateArray().ToDictionary(
    x => (x.GetProperty("Seed").GetString()!,x.GetProperty("Family").GetString()!,x.GetProperty("Frame").GetString()!,x.GetProperty("View").GetString()!),
    x => x.GetProperty("ContourSha256").GetString()!);
if (expected.Count != 54) throw new InvalidOperationException("Expected 54 original LE02 reference cases.");
Directory.CreateDirectory(output);
const int samples = 192;
var directions = Enumerable.Range(0,samples).Select(i => Vec2.FromAngle(2*Math.PI*i/samples)).ToArray();
var rows = new List<object>();
string[] names = ["LE02","Moderate","Broad"];
var html = new StringBuilder("<!doctype html><html lang='en'><meta charset='utf-8'><title>LE03 physical junction lab</title><style>body{font:15px system-ui;margin:32px;background:#fff;color:#222}table{border-collapse:collapse}td,th{border:1px solid #ccc;padding:8px;text-align:center}svg{width:180px;height:180px;display:block}small{display:block;color:#555}</style><h1>LE03 · physical junction O/I/T</h1><p>Same physical scale. O unchanged. Moderate and broad add one 3D ellipsoid to I/T. Dashed line: original LE02 contour. No graphical smoothing, foliage or lighting.</p>");
string F(double v) => v.ToString("0.######",CultureInfo.InvariantCulture);
string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
string Points(Vec2[] p) => string.Join(" ",p.Select(q => F(q.X)+","+F(q.Y)));
double Area(Vec2[] p) { double a=0; for(int j=0;j<p.Length;j++) a+=p[j].Cross(p[(j+1)%p.Length])*.5; return Math.Abs(a); }
// Monotone-chain hull; diagnostics only, never used to generate or fill a contour.
double HullArea(Vec2[] p)
{
    var sorted=p.OrderBy(q=>q.X).ThenBy(q=>q.Y).ToArray();
    var hull=new List<Vec2>();
    foreach(var q in sorted)
    {
        while(hull.Count>=2 && (hull[^1]-hull[^2]).Cross(q-hull[^1])<=0) hull.RemoveAt(hull.Count-1);
        hull.Add(q);
    }
    int lower=hull.Count;
    for(int j=sorted.Length-2;j>=0;j--)
    {
        var q=sorted[j];
        while(hull.Count>lower && (hull[^1]-hull[^2]).Cross(q-hull[^1])<=0) hull.RemoveAt(hull.Count-1);
        hull.Add(q);
    }
    hull.RemoveAt(hull.Count-1); return Area(hull.ToArray());
}
// Signed negative turns flag concave junctions; they are sampled, not differential curvature.
double MaxConcaveTurn(Vec2[] p)
{
    double worst=0;
    for(int j=0;j<p.Length;j++)
    {
        var a=p[j]-p[(j+p.Length-1)%p.Length]; var b=p[(j+1)%p.Length]-p[j];
        worst=Math.Max(worst,-Math.Atan2(a.Cross(b),a.Dot(b))*180/Math.PI);
    }
    return worst;
}
// Warm up all paths, not only T. Measurement order rotates within each case.
var warmCamera=Camera.For(ViewKind.Axonometric,31);
foreach(var family in new[]{"O","I","T"})
foreach(int level in Enumerable.Range(0,family=="O"?1:3))
{
    var warm=AnalyticForm.Create(family,false,"warmup").WithJunction(family,false,level);
    for(int i=0;i<10000;i++) _=warm.Project(warmCamera,directions);
}
int checks=0, containmentChecks=0, referenceMatches=0;
foreach(var seed in new[]{"Quercolia ventosa","variation","LE02-03"})
{
    html.Append("<h2>").Append(seed).Append("</h2><table><tr><th>Family / frame / view</th><th>LE02</th><th>Moderate</th><th>Broad</th></tr>");
    foreach(var family in new[]{"O","I","T"})
    foreach(bool horizontal in new[]{false,true})
    {
        var form=AnalyticForm.Create(family,horizontal,seed);
        var repeat=AnalyticForm.Create(family,horizontal,seed);
        string frame=horizontal?"Horizontal":"Vertical";
        int count=family=="O"?1:3;
        var forms=Enumerable.Range(0,count).Select(l=>form.WithJunction(family,horizontal,l)).ToArray();
        foreach(var view in new[]{ViewKind.Elevation,ViewKind.Plan,ViewKind.Axonometric})
        {
            var camera=Camera.For(view,view==ViewKind.Axonometric?31:0);
            var contours=forms.Select(f=>f.Project(camera,directions)).ToArray();
            string baseline=Points(contours[0]);
            bool referenceMatch=Hash(baseline)==expected[(seed,family,frame,view.ToString())];
            if(referenceMatch) referenceMatches++;
            double baseArea=Area(contours[0]);
            var times=new double[count,3]; double sink=0;
            for(int batch=0;batch<3;batch++)
            for(int offset=0;offset<count;offset++)
            {
                int level=(batch+offset)%count;
                long start=Stopwatch.GetTimestamp();
                for(int r=0;r<repetitions;r++) sink+=forms[level].Project(camera,directions)[r%samples].X;
                times[level,batch]=Stopwatch.GetElapsedTime(start).TotalMilliseconds*1000/repetitions;
            }
            GC.KeepAlive(sink);
            html.Append("<tr><th>").Append(family).Append(" / ").Append(frame).Append(" / ").Append(view).Append("</th>");
            for(int level=0;level<count;level++)
            {
                var f=forms[level]; var points=contours[level];
                if(!points.SequenceEqual(repeat.WithJunction(family,horizontal,level).Project(camera,directions))) throw new InvalidOperationException("Non-deterministic projection.");
                checks++;
                double error=0;
                for(int j=0;j<points.Length;j++)
                {
                    var p=points[j]; error=Math.Max(error,Math.Abs(f.RayMinimum(p,camera)-1));
                    if(!(p.Length>0 && p.Length<=f.Bound+1e-10 && p.Cross(points[(j+1)%points.Length])>0
                        && f.RayMinimum(p*.999,camera)<1 && f.RayMinimum(p*1.001,camera)>1))
                        throw new InvalidOperationException("Invalid boundary or radial topology.");
                    checks++;
                    if(level>0)
                    {
                        if(p.Length+1e-10<contours[level-1][j].Length) throw new InvalidOperationException("A physical junction removed original material.");
                        containmentChecks++;
                    }
                }
                if(!(error<1e-9)) throw new InvalidOperationException("Analytic projection disagrees with original 3D lobes.");
                double area=Area(points), ratio=area/baseArea;
                // A generous experimental budget, not a production acceptance threshold.
                if(!(ratio>=1-1e-10 && ratio<=1.25)) throw new InvalidOperationException("Junction area budget exceeded.");
                var t=new[]{times[level,0],times[level,1],times[level,2]}; Array.Sort(t);
                string coordinates=Points(points);
                string svg="<svg xmlns='http://www.w3.org/2000/svg' viewBox='-1.42 -1.42 2.84 2.84'><path d='M-1.34 0H1.34 M0 -1.34V1.34' stroke='#ddd' stroke-width='.008'/><polygon points='"+coordinates+"' fill='#e9eee5' stroke='#263329' stroke-width='.018'/>";
                if(level>0) svg+="<polygon points='"+baseline+"' fill='none' stroke='#9b7550' stroke-width='.009' stroke-dasharray='.035 .025'/>";
                svg+="</svg>";
                string name=$"{rows.Count+1:D3}-{family}-{frame}-{view}-{names[level]}.svg";
                File.WriteAllText(Path.Combine(output,name),svg,new UTF8Encoding(false));
                double hullRatio=area/HullArea(points), turn=MaxConcaveTurn(points);
                html.Append("<td>").Append(svg).Append("<small>").Append(F(t[1])).Append(" µs · area ").Append(F(100*ratio)).Append("% · area/hull ").Append(F(hullRatio)).Append(" · max concave turn ").Append(F(turn)).Append("°</small></td>");
                rows.Add(new {Seed=seed,Family=family,Frame=frame,View=view.ToString(),Profile=names[level],Lobes=f.Count,Points=points.Length,Area=area,AreaRatio=ratio,AreaHullRatio=hullRatio,MaxConcaveTurnDegrees=turn,ExtentBound=f.Bound,RayError=error,MedianUs=t[1],MinUs=t[0],MaxUs=t[2],BaseMatchesLE02=referenceMatch,ContourSha256=Hash(coordinates),Svg=name,SvgSha256=Hash(svg)});
            }
            if(count==1) html.Append("<td colspan='2'>O unchanged — control</td>");
            html.Append("</tr>");
        }
    }
    html.Append("</table>");
}
html.Append("<p>Analytic checks: ").Append(checks).Append("; containment checks: ").Append(containmentChecks).Append("; LE02 coordinate hash matches: ").Append(referenceMatches).Append("/54. A mismatch needs review; no production renderer was executed.</p></html>");
File.WriteAllText(Path.Combine(output,"index.html"),html.ToString(),new UTF8Encoding(false));
File.WriteAllText(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new{Checkpoint="LE03",Framework=RuntimeInformation.FrameworkDescription,Architecture=RuntimeInformation.ProcessArchitecture.ToString(),Repetitions=repetitions,Samples=samples,Checks=checks,ContainmentChecks=containmentChecks,LE02Matches=referenceMatches,Cases=rows},new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine($"LE03: {rows.Count} projections; {checks} analytic checks; {containmentChecks} containment checks; LE02 matches {referenceMatches}/54. Open {Path.Combine(output,"index.html")}");
if(referenceMatches!=54) Console.Error.WriteLine("LE02 coordinate hash mismatch: retain evidence and investigate platform or numerical differences.");
