using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ProceduralFlora.CurvedMassLab;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

if (args.Length != 1) throw new ArgumentException("Expected: new-output-directory");
string output = Path.GetFullPath(args[0]);
if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Choose a new output directory.");
Directory.CreateDirectory(output);
string F(double v) => v.ToString("0.######",CultureInfo.InvariantCulture);
void Require(bool condition,string message) { if (!condition) throw new InvalidOperationException(message); }
const double a=10,b=5.5,c=4.5;
const double paperScale=25;
var control = new CurvedMass(a,b,c,0,0,0,0,0);
var cases = new[] { (Name:"V30",Description:"Curvatura verticale moderata",Y:3.0,Z:1.0),
    (Name:"V50",Description:"Curvatura verticale marcata",Y:5.0,Z:5.0/3),
    (Name:"H30",Description:"Curvatura prevalentemente in pianta",Y:1.0,Z:3.0) };
var cameras = new[] { (Name:"Elevation",Camera:Camera.For(ViewKind.Elevation)),
    (Name:"Plan",Camera:Camera.For(ViewKind.Plan)),
    (Name:"Axonometric",Camera:Camera.For(ViewKind.Axonometric,31)),
    (Name:"EndOn",Camera:Camera.For(ViewKind.Elevation,90)) };
string[] names=["G0 - Controllo", "G1 - Curvatura", "G2 - Curvatura + taper", "G3 - Modulazione lobata"];
var rows = new List<object>();
var shapes = new List<object>();
var html = new StringBuilder("<!doctype html><html lang='it'><meta charset='utf-8'><title>LE11D1 - Curved mass lab</title><style>body{font:15px system-ui;margin:24px;color:#222;background:#fff}table{border-collapse:collapse;width:100%;table-layout:fixed}td,th{border:1px solid #ccc;padding:5px;text-align:center}th:first-child{width:105px}svg{display:block;width:100%;height:auto}.axis{display:none}#axis:checked~main .axis{display:inline}small{display:block;color:#444}h2{margin-top:32px}</style><h1>LE11D1 - Laboratorio geometrico</h1><p>Forme reali 3D, contorni vettoriali campionati. Nessuna luce, tratteggio o texture. Stesse dimensioni iniziali e stessa scala 1:25 nei singoli SVG (la pagina adatta le colonne in modo uniforme). EndOn: vista di controllo lungo X.</p><input type='checkbox' id='axis'><label for='axis'> Mostra gli assi strutturali proiettati (solo diagnostica)</label><main>");
int roundTrips=0,projections=0,volumeChecks=0,scaleChecks=0;
var controlHashes=new Dictionary<string,string>();
foreach (var specimen in cases)
{
    var g1=control with { BendY=specimen.Y,BendZ=specimen.Z };
    var g2=g1 with { Taper=.28 };
    var g3=g2 with { LobeY=.17,LobeZ=.12 };
    CurvedMass[] masses=[control,g1,g2,g3];
    html.Append($"<h2>{specimen.Name} - {specimen.Description}</h2><table><thead><tr><th>Vista</th>");
    foreach(var n in names) html.Append($"<th>{n}</th>");
    html.Append("</tr></thead><tbody>");
    for(int i=0;i<masses.Length;i++)
    {
        var m=masses[i];
        double minScale=double.PositiveInfinity;
        for(int j=0;j<=128;j++)
        {
            double t=-1+2.0*j/128;
            var (sy,sz)=m.Scale(t);
            minScale=Math.Min(minScale,Math.Min(sy,sz));
            Require(sy>0 && sz>0,"Nonpositive transverse scale."); scaleChecks++;
            for(int k=0;k<16;k++)
            {
                double r=Math.Sqrt(Math.Max(0,1-t*t)), angle=2*Math.PI*k/16;
                var p=new Vec3(a*t,b*r*Math.Cos(angle),c*r*Math.Sin(angle));
                var q=m.Map(p);
                Require((m.Inverse(q)-p).Length<1e-10 && q.X==p.X,"Inverse or axial-coordinate failure.");
                roundTrips++;
            }
        }
        double volume=m.Volume(), reference=4*Math.PI*a*b*c/3;
        if(i<=1) { Require(Math.Abs(volume/reference-1)<1e-6,"G0/G1 volume mismatch."); volumeChecks++; }
        shapes.Add(new { Case=specimen.Name,Variant=$"G{i}",Parameters=m,MinSampledScale=minScale,VolumeM3=volume/1000,RelativeVolume=volume/reference,TipSagM=Math.Sqrt(m.BendY*m.BendY+m.BendZ*m.BendZ)/10 });
    }
    foreach(var view in cameras)
    {
        html.Append($"<tr><th>{view.Name}</th>");
        for(int i=0;i<masses.Length;i++)
        {
            var m=masses[i];
            var coarse=Projection.Build(m,view.Camera,64,32,192);
            var fine=Projection.Build(m,view.Camera,128,64,384);
            double change=Math.Abs(fine.Area-coarse.Area)/fine.Area;
            Require(change<.015,$"Projection convergence failed: {specimen.Name}/G{i}/{view.Name}: {change}");
            double? analyticError=i==0? Math.Abs(fine.Area/Projection.EllipsoidArea(m,view.Camera)-1):null;
            if(analyticError.HasValue) Require(analyticError.Value<.01,"Ellipsoid analytic reference failed.");
            Require(fine.Contour.All(p=>Math.Abs(p.X)<17 && Math.Abs(p.Y)<14),"Common frame exceeded.");
            string points=string.Join(" ",fine.Contour.Select(p=>F(p.X)+","+F(p.Y)));
            string axis=string.Join(" ",Enumerable.Range(0,97).Select(j=>view.Camera.Project(m.Axis(-1+2.0*j/96))).Select(p=>F(p.X)+","+F(p.Y)));
            const string opening="<svg xmlns='http://www.w3.org/2000/svg' width='136mm' height='112mm' viewBox='-17 -14 34 28'>";
            string path=$"<polygon points='{points}' fill='white' stroke='#222' stroke-width='0.065' stroke-linejoin='round'/>";
            string svg=opening+path+"</svg>\n";
            string name=$"{specimen.Name}-G{i}-{view.Name}.svg";
            File.WriteAllText(Path.Combine(output,name),svg,new UTF8Encoding(false));
            string hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(svg))).ToLowerInvariant();
            if(i==0)
            {
                if(controlHashes.TryGetValue(view.Name,out var old)) Require(old==hash,"G0 changed between cases.");
                else controlHashes.Add(view.Name,hash);
            }
            html.Append($"<td>{opening}{path}<polyline class='axis' points='{axis}' fill='none' stroke='#b55d3b' stroke-width='.075' stroke-dasharray='.28 .20'/></svg><a href='{name}'>SVG</a><small>Area {F(fine.Area/100)} m²</small></td>");
            rows.Add(new { Case=specimen.Name,Variant=$"G{i}",View=view.Name,Azimuth=view.Camera.AzimuthDeg,Elevation=view.Camera.ElevationDeg,File=name,Sha256=hash,AreaM2=fine.Area/100,WidthM=fine.Width/10,HeightM=fine.Height/10,RelativeAreaChange=change,AnalyticAreaError=analyticError });
            projections++;
        }
        html.Append("</tr>");
    }
    html.Append("</tbody></table>");
}
html.Append("<p>G3 modula lo spessore di un solo volume: non e una fusione di lobi. Il volume G1 conserva esattamente il volume teorico G0. G2/G3 possono variarlo. Le forme sono campioni astratti, non le masse estratte da un albero.</p></main></html>");
File.WriteAllText(Path.Combine(output,"index.html"),html.ToString(),new UTF8Encoding(false));
var report=new { Status="Complete",Release="LE11D1",PaperScale=paperScale,RoundTrips=roundTrips,ScaleChecks=scaleChecks,VolumeChecks=volumeChecks,Projections=projections,Coarse=new{Latitudes=64,Angles=32,Columns=192},Fine=new{Latitudes=128,Angles=64,Columns=384},Shapes=shapes,Views=rows };
File.WriteAllText(Path.Combine(output,"report.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true})+"\n",new UTF8Encoding(false));
var manifest=Directory.GetFiles(output).OrderBy(p=>Path.GetFileName(p),StringComparer.Ordinal).Select(p=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant()+"  "+Path.GetFileName(p));
File.WriteAllLines(Path.Combine(output,"MANIFEST.sha256"),manifest,new UTF8Encoding(false));
Console.WriteLine($"LE11D1 complete: {projections} SVG, {roundTrips} inverse checks, {scaleChecks} scale checks, {volumeChecks} volume checks. Open index.html.");
