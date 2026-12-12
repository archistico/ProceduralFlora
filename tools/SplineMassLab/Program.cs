using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ProceduralFlora.CurvedMassLab;
using ProceduralFlora.SplineMassLab;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

if(args.Length!=1) throw new ArgumentException("Expected: new-output-directory");
string output=Path.GetFullPath(args[0]);
if(Directory.Exists(output)||File.Exists(output)) throw new IOException("Choose a new output directory.");
Directory.CreateDirectory(output);
string F(double v)=>v.ToString("0.######",CultureInfo.InvariantCulture);
void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
string Hash(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();
const double a=SplineMass.A,b=SplineMass.B,c=SplineMass.C;
var control=new SplineMass(0,0,0,true,0,0);
var cases=new[]{(Name:"V30",Description:"Arco verticale moderato",Bend:3.0,Skew:.65,Orientation:0.0),
    (Name:"V47",Description:"Arco verticale marcato",Bend:4.7,Skew:.5,Orientation:0.0),
    (Name:"H35",Description:"Arco prevalentemente in pianta",Bend:3.5,Skew:.9,Orientation:Math.PI*.42)};
var cameras=new[]{(Name:"Elevation",Camera:Camera.For(ViewKind.Elevation)),(Name:"Plan",Camera:Camera.For(ViewKind.Plan)),
    (Name:"Axonometric",Camera:Camera.For(ViewKind.Axonometric,31)),(Name:"EndOn",Camera:Camera.For(ViewKind.Elevation,90))};
string[] ids=["S0","D","S1","S2","S3"];
string[] labels=["S0 - Controllo diritto","D - Sezioni parallele","S1 - Frame tangente","S2 - Taper","S3 - Profilo non periodico"];
const string opening="<svg xmlns='http://www.w3.org/2000/svg' width='136mm' height='112mm' viewBox='-17 -14 34 28'>";
var html=new StringBuilder("<!doctype html><html lang='it'><meta charset='utf-8'><title>LE11D2 - Spline mass lab</title><style>body{font:15px system-ui;margin:24px;color:#222;background:#fff}table{border-collapse:collapse;width:100%;table-layout:fixed}td,th{border:1px solid #ccc;padding:5px;text-align:center}th:first-child{width:100px}svg{display:block;width:100%;height:auto}.axis,.rings{display:none}#axis:checked~main .axis,#rings:checked~main .rings{display:inline}small{display:block;color:#444}h2{margin-top:32px}</style><h1>LE11D2 - Sezioni lungo una spline 3D</h1><p>D e S1 hanno lo stesso asse e le stesse sezioni nominali. In S1 le sezioni sono perpendicolari alla tangente. S2 aggiunge asimmetria, S3 variazioni locali dello spessore. Stessa scala 1:25 nei singoli SVG, nessuna illuminazione o texture.</p><input type='checkbox' id='axis'><label for='axis'> Asse</label> <input type='checkbox' id='rings'><label for='rings'> Sezioni diagnostiche (anche nascoste)</label><main>");
var rows=new List<object>(); var shapes=new List<object>(); var controlHashes=new Dictionary<string,string>();
int frameChecks=0,normalChecks=0,separationChecks=0,projectionChecks=0,controlChecks=0;
foreach(var specimen in cases)
{
    var s1=control with{Bend=specimen.Bend,Skew=specimen.Skew,Orientation=specimen.Orientation};
    var s2=s1 with{Taper=.22};
    SplineMass[] masses=[control,s1 with{TangentFrame=false},s1,s2,s2 with{Modulation=.15}];
    html.Append($"<h2>{specimen.Name} - {specimen.Description}</h2><table><thead><tr><th>Vista</th>");
    foreach(var label in labels)html.Append($"<th>{label}</th>");html.Append("</tr></thead><tbody>");
    for(int i=0;i<masses.Length;i++)
    {
        var m=masses[i]; string id=ids[i];
        double margin=m.SeparationMargin(); Require(margin>0,$"Insufficient separation margin {specimen.Name}/{id}");separationChecks++;
        double minNormal=1,minScale=double.PositiveInfinity,maxCurvature=0;
        for(int j=0;j<=128;j++)
        {
            double t=-1+2.0*j/128;var (tangent,u,v)=m.Frame(t);var (su,sv)=m.Scale(t);
            Require(Math.Abs(tangent.Length-1)<1e-10 && Math.Abs(u.Length-1)<1e-10 && Math.Abs(v.Length-1)<1e-10 && Math.Abs(tangent.Dot(u))<1e-10 && Math.Abs(tangent.Dot(v))<1e-10 && Math.Abs(u.Dot(v))<1e-10 && (tangent.Cross(u)-v).Length<1e-10,"Invalid frame.");
            if(m.TangentFrame) Require((tangent-m.Velocity(t).Normalized()).Length<1e-10,"Frame not tangent.");
            Require(su>0&&sv>0,"Nonpositive radius scale.");frameChecks++;
            minScale=Math.Min(minScale,Math.Min(su,sv));
            maxCurvature=Math.Max(maxCurvature,m.Velocity(t).Cross(m.Acceleration(t)).Length/Math.Pow(m.Velocity(t).Length,3));
            if(j==0||j==128)continue;
            double phi=Math.Acos(t); const double eps=1e-5;
            for(int k=0;k<16;k++)
            {
                double theta=2*Math.PI*k/16;
                var dp=(m.Surface(phi+eps,theta)-m.Surface(phi-eps,theta))/(2*eps);
                var dq=(m.Surface(phi,theta+eps)-m.Surface(phi,theta-eps))/(2*eps);
                var normal=dp.Cross(dq);var radial=(m.Surface(phi,theta)-m.Axis(t)).Normalized();
                Require(double.IsFinite(normal.Length)&&normal.Length>1e-8,"Degenerate normal.");
                double outward=normal.Normalized().Dot(radial);Require(outward>0,"Inward or folded normal.");
                minNormal=Math.Min(minNormal,outward);normalChecks++;
            }
        }
        double volume=m.Volume(), reference=4*Math.PI*a*b*c/3;
        Require(double.IsFinite(volume)&&volume>0,"Invalid volume.");
        if(i<=1)Require(Math.Abs(volume/reference-1)<1e-6,"S0/D volume reference failed.");
        Require(m.Velocity(0).Length>=a,"Invalid centerline speed.");
        shapes.Add(new{Case=specimen.Name,Variant=id,Parameters=m,SeparationMargin=margin,MinSampledScale=minScale,MinSampledOutwardDot=minNormal,MaxSampledCurvaturePerM=maxCurvature*10,VolumeM3=volume/1000,RelativeVolume=volume/reference});
    }
    foreach(var view in cameras)
    {
        html.Append($"<tr><th>{view.Name}</th>");
        for(int i=0;i<masses.Length;i++)
        {
            var m=masses[i];string id=ids[i];
            var coarse=Projection.Build(m.Axis,m.Surface,view.Camera,64,32,192);
            var fine=Projection.Build(m.Axis,m.Surface,view.Camera,128,64,384);
            double change=Math.Abs(fine.Area-coarse.Area)/fine.Area;
            Require(change<.015,$"Projection convergence failed {specimen.Name}/{id}/{view.Name}: {change}");
            double? analyticError=null;
            if(i==0){analyticError=Math.Abs(fine.Area/Projection.EllipsoidArea(new CurvedMass(a,b,c,0,0,0,0,0),view.Camera)-1);Require(analyticError.Value<.01,"S0 analytic area reference failed.");controlChecks++;}
            Require(fine.Contour.All(p=>Math.Abs(p.X)<17&&Math.Abs(p.Y)<14),"Common frame exceeded.");
            string Points(IEnumerable<Vec2> ps)=>string.Join(" ",ps.Select(p=>F(p.X)+","+F(p.Y)));
            string path=$"<polygon points='{Points(fine.Contour)}' fill='white' stroke='#222' stroke-width='0.065' stroke-linejoin='round'/>";
            string axis=Points(Enumerable.Range(0,97).Select(j=>view.Camera.Project(m.Axis(-1+2.0*j/96))));
            var rings=new StringBuilder();
            for(int j=1;j<=7;j++)
            {
                double phi=Math.Acos(-1+2.0*j/8);
                string points=Points(Enumerable.Range(0,48).Select(k=>view.Camera.Project(m.Surface(phi,2*Math.PI*k/48))));
                rings.Append($"<polygon class='rings' points='{points}' fill='none' stroke='#78936d' stroke-width='.045' opacity='.65'/>");
            }
            string svg=opening+path+"</svg>\n",name=$"{specimen.Name}-{id}-{view.Name}.svg",hash=Hash(svg);
            File.WriteAllText(Path.Combine(output,name),svg,new UTF8Encoding(false));
            if(i==0){if(controlHashes.TryGetValue(view.Name,out var old))Require(old==hash,"S0 changed across cases.");else controlHashes.Add(view.Name,hash);}
            html.Append($"<td>{opening}{path}{rings}<polyline class='axis' points='{axis}' fill='none' stroke='#b55d3b' stroke-width='.075' stroke-dasharray='.28 .20'/></svg><a href='{name}'>SVG</a><small>Area {F(fine.Area/100)} m²</small></td>");
            rows.Add(new{Case=specimen.Name,Variant=id,View=view.Name,File=name,Sha256=hash,AreaM2=fine.Area/100,WidthM=fine.Width/10,HeightM=fine.Height/10,RelativeAreaChange=change,AnalyticAreaError=analyticError});projectionChecks++;
        }
        html.Append("</tr>");
    }
    html.Append("</tbody></table>");
}
html.Append("<p>Le sezioni diagnostiche mostrano anche le linee nascoste. S3 non fonde lobi distinti; modula una superficie singola. S1 non conserva esattamente il volume D, poiche segue la lunghezza reale dell'asse. Nessun campione appartiene alla chioma produttiva.</p></main></html>");
File.WriteAllText(Path.Combine(output,"index.html"),html.ToString(),new UTF8Encoding(false));
var report=new{Status="Complete",Release="LE11D2",PaperScale=25,Projections=projectionChecks,FrameChecks=frameChecks,NormalChecks=normalChecks,SeparationChecks=separationChecks,ControlChecks=controlChecks,Shapes=shapes,Views=rows};
File.WriteAllText(Path.Combine(output,"report.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true})+"\n",new UTF8Encoding(false));
var manifest=Directory.GetFiles(output).OrderBy(p=>Path.GetFileName(p),StringComparer.Ordinal).Select(p=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant()+"  "+Path.GetFileName(p));
File.WriteAllLines(Path.Combine(output,"MANIFEST.sha256"),manifest,new UTF8Encoding(false));
Console.WriteLine($"LE11D2 complete: {projectionChecks} SVG; {frameChecks} frame, {normalChecks} normal, {separationChecks} separation, {controlChecks} analytic area checks.");
