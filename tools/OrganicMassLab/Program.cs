using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ProceduralFlora.OrganicMassLab;
using ProceduralFlora.Rendering;

if(args.Length!=1)throw new ArgumentException("Expected: new-output-directory");
string output=Path.GetFullPath(args[0]);
if(Directory.Exists(output)||File.Exists(output))throw new IOException("Choose a new output directory.");
Directory.CreateDirectory(output);
string F(double v)=>v.ToString("0.######",CultureInfo.InvariantCulture);
void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
string Hash(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();
const string opening="<svg xmlns='http://www.w3.org/2000/svg' width='144mm' height='144mm' viewBox='-18 -18 36 36'>";
string[] ids=["O0","O1","O2","O3"];
string[] labels=["O0 - Lobo principale","O1 - Unione netta","O2 - Raccordo locale","O3 - Raccordo maggiore"];
var views=new[]{(Name:"Elevation",Camera:Camera.For(ViewKind.Elevation)),(Name:"Plan",Camera:Camera.For(ViewKind.Plan)),(Name:"Axonometric",Camera:Camera.For(ViewKind.Axonometric,31)),(Name:"EndOn",Camera:Camera.For(ViewKind.Elevation,90))};
var html=new StringBuilder("<!doctype html><html lang='it'><meta charset='utf-8'><title>LE11D3 - Organic mass lab</title><style>body{font:15px system-ui;margin:24px;color:#222;background:#fff}table{border-collapse:collapse;width:100%;table-layout:fixed}td,th{border:1px solid #ccc;padding:5px;text-align:center}th:first-child{width:100px}svg{display:block;width:100%;height:auto}.axis{display:none}#axis:checked~main .axis{display:inline}small{display:block;color:#444}h2{margin-top:32px}</style><h1>LE11D3 - Raccordo volumetrico dei lobi</h1><p>O0 e' il solo lobo principale; O1/O2/O3 hanno identici supporti, ma raccordi differenti. Tutti gli SVG hanno scala 1:25. Nessuna luce o texture. Il raccordo cambia anche il volume, non e' un filtro grafico.</p><input type='checkbox' id='axis'><label for='axis'> Assi 3D proiettati (anche nascosti)</label><main>");
var rows=new List<object>();var geometry=new List<object>();int overlapChecks=0,boundsChecks=0,monotoneChecks=0;
foreach(var specimen in Specimens.All())
{
    var lobes=specimen.Lobes;
    for(int i=1;i<lobes.Length;i++)
    {
        double overlap=lobes[0].Field(lobes[i].Center);
        Require(overlap>0,$"No principal support overlap: {specimen.Name}/{i}");
        geometry.Add(new{Case=specimen.Name,Lobe=i,OverlapResidual=overlap});overlapChecks++;
    }
    foreach(var lobe in lobes)
    {
        // Two smooth-max operations can add at most k/2, even outside the union.
        Require(lobe.Center.Length+lobe.Bound(Projection.Blends[3]/2)<Projection.Half,"Conservative world bound exceeded.");boundsChecks++;
    }
    html.Append($"<h2>{specimen.Name}</h2><table><thead><tr><th>Vista</th>");foreach(var label in labels)html.Append($"<th>{label}</th>");html.Append("</tr></thead><tbody>");
    foreach(var view in views)
    {
        var coarse=Projection.Build(lobes,view.Camera,96);var fine=Projection.Build(lobes,view.Camera,160);
        html.Append($"<tr><th>{view.Name}</th>");
        for(int i=0;i<ids.Length;i++)
        {
            var p=fine[i];double delta=Math.Abs(coarse[i].Area/p.Area-1);
            Require(delta<.035,$"Projection area convergence: {specimen.Name}/{ids[i]}/{view.Name}: {delta}");
            // Topology at two resolutions is diagnostic, not a certificate of topology in the continuum.
            if(i>0){Require(p.Area+1e-8>=fine[i-1].Area,"Nonmonotone projected area.");monotoneChecks++;}
            string path=string.Join(" ",p.Loops.Select(loop=>"M"+string.Join(" L",loop.Select(v=>$"{F(v.X)} {F(v.Y)}"))+" Z"));
            string element=$"<path d='{path}' fill='#e8eee4' fill-rule='evenodd' stroke='#26352a' stroke-width='.065' stroke-linejoin='round'/>";
            string axes=string.Concat(lobes.Take(i==0?1:3).Select(l=>"<polyline class='axis' fill='none' stroke='#a55f42' stroke-width='.075' stroke-dasharray='.28 .20' points='"+string.Join(" ",Enumerable.Range(0,65).Select(j=>view.Camera.Project(l.Axis(-1+j/32.0))).Select(v=>$"{F(v.X)},{F(v.Y)}"))+"'/>"));
            string name=$"{specimen.Name}-{ids[i]}-{view.Name}.svg",svg=opening+element+"</svg>\n",hash=Hash(svg);
            File.WriteAllText(Path.Combine(output,name),svg,new UTF8Encoding(false));
            html.Append($"<td>{opening}{element}{axes}</svg><a href='{name}'>SVG</a><small>Area {F(p.Area/100)} m²; anelli {p.Loops.Length}</small></td>");
            rows.Add(new{Case=specimen.Name,Variant=ids[i],View=view.Name,File=name,Sha256=hash,AreaM2=p.Area/100,RelativeAreaChange=delta,CoarseLoops=coarse[i].Loops.Length,FineLoops=p.Loops.Length,Blend=Projection.Blends[i]});
        }
        html.Append("</tr>");
    }
    html.Append("</tbody></table>");
}
html.Append("<p>Campo implicito approssimato: il raccordo allarga l'unione netta. Un cambio di topologia o una concavita piccola possono dipendere dalla risoluzione. Nessuna integrazione nella chioma.</p></main></html>");
File.WriteAllText(Path.Combine(output,"index.html"),html.ToString(),new UTF8Encoding(false));
var report=new{Status="Complete",Release="LE11D3",PaperScale=25,Projections=rows.Count,OverlapChecks=overlapChecks,BoundsChecks=boundsChecks,MonotoneChecks=monotoneChecks,Geometry=geometry,Views=rows};
File.WriteAllText(Path.Combine(output,"report.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true})+"\n",new UTF8Encoding(false));
var manifest=Directory.GetFiles(output).OrderBy(p=>Path.GetFileName(p),StringComparer.Ordinal).Select(p=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant()+"  "+Path.GetFileName(p));
File.WriteAllLines(Path.Combine(output,"MANIFEST.sha256"),manifest,new UTF8Encoding(false));
Console.WriteLine($"LE11D3 complete: {rows.Count} SVG, {overlapChecks} overlap, {boundsChecks} bounds, {monotoneChecks} monotonicity checks.");
