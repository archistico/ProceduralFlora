using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ProceduralFlora;
using ProceduralFlora.CrownMassLab;
using ProceduralFlora.CrownLightLab;
using ProceduralFlora.Geometry;
using ProceduralFlora.OrganicMassLab;
using ProceduralFlora.Rendering;

if(args.Length!=1)throw new ArgumentException("Expected: new-output-directory");
string output=Path.GetFullPath(args[0]);
if(Directory.Exists(output)||File.Exists(output))throw new IOException("Choose a new output directory.");
Directory.CreateDirectory(output);
string F(double d)=>d.ToString("0.######",CultureInfo.InvariantCulture);
void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
string Hash(string path)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
double Area(IEnumerable<Vec2> points){var p=points.ToArray();return Math.Abs(p.Select((v,i)=>v.Cross(p[(i+1)%p.Length])).Sum())*.5;}
var views=new[]{(Name:"Elevation",Camera:Camera.For(ViewKind.Elevation)),(Name:"Side",Camera:Camera.For(ViewKind.Elevation,90)),(Name:"Plan",Camera:Camera.For(ViewKind.Plan)),(Name:"Axonometric",Camera:Camera.For(ViewKind.Axonometric,31))};
var specimens=Specimens.All();
var cache=new Dictionary<(int Template,int Yaw,int View),Projection.Result[]>();
var convergence=new List<object>();
Projection.Result[] Get(int template,int yaw,int view)
{
    var key=(template,yaw,view);
    if(cache.TryGetValue(key,out var result))return result;
    var c=views[view].Camera;
    var local=new Camera(c.Kind,c.AzimuthDeg-yaw,c.ElevationDeg);
    var coarse=Projection.Build(specimens[template].Lobes,local,64);
    var fine=Projection.Build(specimens[template].Lobes,local,96);
    for(int i=1;i<=2;i++)
    {
        double delta=Math.Abs(coarse[i].Area/fine[i].Area-1);
        Require(delta<.035,"Template area convergence failed.");
        convergence.Add(new{Template=specimens[template].Name,Yaw=yaw,View=views[view].Name,Variant=$"O{i}",RelativeAreaChange=delta});
    }
    Require(fine[2].Area>=fine[1].Area-1e-8,"Blend area decreased.");
    cache.Add(key,fine);return fine;
}
// All cases have real production skeletons. Same default settings except seed and crown variant.
var cases=new[]{(Id:"Round",Seed:"Quercolia ventosa",Variant:Variant.Round),(Id:"Spreading",Seed:"Quercolia ventosa",Variant:Variant.Spreading),(Id:"Irregular",Seed:"Quercolia ventosa",Variant:Variant.Irregular)};
string[] names=["Legacy","Enhanced","Flat","Direct","Wrap","Crown"];
var lightCache=new Dictionary<(int Template,int Yaw,int View),Lighting>();
var lightChecks=new List<object>();
Lighting GetLight(int template,int yaw,int view)
{
    var key=(template,yaw,view);
    if(lightCache.TryGetValue(key,out var found))return found;
    var c=views[view].Camera;var local=new Camera(c.Kind,c.AzimuthDeg-yaw,c.ElevationDeg);
    var light=new Lighting(specimens[template].Lobes,local,yaw);
    lightCache.Add(key,light);
    lightChecks.Add(new{Template=specimens[template].Name,Yaw=yaw,View=views[view].Name,light.Hits,light.MaxResidual,light.MinFacing});
    return light;
}
var rows=new List<object>();var layouts=new List<object>();var fits=new List<object>();
var plates=new List<(string Case,string View,string Variant,string Content,Vec2[] Points,double SumArea)>();
foreach(var test in cases)
{
    var legacy=TreeSnapshot.Capture(test.Seed,test.Variant,FoliageMassEngine.Legacy);
    var enhanced=TreeSnapshot.Capture(test.Seed,test.Variant,FoliageMassEngine.LegacyEnhanced);
    legacy.RequireSameLayout(enhanced);
    layouts.Add(new{Case=test.Id,test.Seed,Nodes=legacy.Nodes.Length,Masses=legacy.Masses.Length,IdenticalLayout=true});
    var middle=legacy.Masses.Aggregate(Vec3.Zero,(s,m)=>s+m.Center)/legacy.Masses.Length;
    var placements=legacy.Masses.Select((m,i)=>{
        int template=i%specimens.Length;
        var radial=m.Center-middle;
        // Quadrant orientation independent of camera; not a new botanical attachment algorithm.
        int yaw=((int)Math.Round(Math.Atan2(-radial.Z,radial.X)/(Math.PI/2))*90+360)%360;
        double target=Enumerable.Range(0,3).Sum(v=>Area(m.Form.Project(views[v].Camera,0).PhysicalOutline())*m.Radius*m.Radius);
        double source=Enumerable.Range(0,3).Sum(v=>Get(template,yaw,v)[1].Area);
        double scale=Math.Sqrt(target/source);
        Require(double.IsFinite(scale)&&scale>0&&Math.Abs(source*scale*scale/target-1)<1e-10,"Invalid area calibration.");
        fits.Add(new{Case=test.Id,Index=i,Template=specimens[template].Name,Yaw=yaw,Center=new[]{m.Center.X,m.Center.Y,m.Center.Z},m.Radius,Scale=scale,LegacyThreeArea=target,UnblendedThreeArea=source*scale*scale});
        return (Template:template,Yaw:yaw,Scale:scale);
    }).ToArray();
    for(int v=0;v<views.Length;v++)
    {
        var cam=views[v].Camera;var projectedNodes=legacy.Nodes.Select(cam.Project).ToArray();
        var wood=new StringBuilder("<g class='wood' fill='none' stroke='#6c655b' stroke-linecap='round'>");
        for(int i=0;i<legacy.Nodes.Length;i++)
        {
            int parent=legacy.Parents[i];if(parent<0)continue;
            var a=projectedNodes[parent];var b=projectedNodes[i];
            wood.Append($"<path d='M{F(a.X)} {F(a.Y)} L{F(b.X)} {F(b.Y)}' stroke-width='{F(Math.Max(.12,legacy.Radii[i]*1.4))}'/>");
        }
        wood.Append("</g>");
        for(int mode=0;mode<names.Length;mode++)
        {
            var content=new StringBuilder(wood.ToString());var defs=new StringBuilder();var defined=new HashSet<string>();var all=new List<Vec2>(projectedNodes);double sumArea=0;
            // Approximate whole-mass painter order, identical in all panels.
            foreach(int i in Enumerable.Range(0,legacy.Masses.Length).OrderBy(i=>cam.Depth(legacy.Masses[i].Center)).ThenBy(i=>i))
            {
                var m=legacy.Masses[i];var center=cam.Project(m.Center);Vec2[][] loops;
                if(mode<=1)
                {
                    var form=(mode==0?m:enhanced.Masses[i]).Form;
                    var loop=form.Project(cam,0).PhysicalOutline().Select(p=>center+p*m.Radius).ToArray();
                    loops=[loop];sumArea+=Area(loop);
                }
                else
                {
                    var placement=placements[i];var shape=Get(placement.Template,placement.Yaw,v)[2];
                    loops=shape.Loops.Select(l=>l.Select(p=>center+p*placement.Scale).ToArray()).ToArray();
                    sumArea+=shape.Area*placement.Scale*placement.Scale;
                }
                all.AddRange(loops.SelectMany(l=>l));
                string path=string.Join(" ",loops.Select(l=>"M"+string.Join(" L",l.Select(p=>$"{F(p.X)} {F(p.Y)}"))+" Z"));
                content.Append($"<path d='{path}' fill='#d8d8d8' fill-rule='evenodd'/>");
                if(mode>=3)
                {
                    var placement=placements[i];var shape=Get(placement.Template,placement.Yaw,v)[2];
                    string id=$"t{placement.Template}y{placement.Yaw}v{v}m{mode}";
                    if(defined.Add(id))
                    {
                        string localPath=string.Join(" ",shape.Loops.Select(l=>"M"+string.Join(" L",l.Select(p=>$"{F(p.X)} {F(p.Y)}"))+" Z"));
                        var light=GetLight(placement.Template,placement.Yaw,v);
                        defs.Append($"<clipPath id='{id}c'><path d='{localPath}' clip-rule='evenodd'/></clipPath><g id='{id}' clip-path='url(#{id}c)'>{light.Paths(mode!=3)}</g>");
                    }
                    content.Append($"<use href='#{id}' transform='translate({F(center.X)} {F(center.Y)}) scale({F(placement.Scale)})'/>");
                    if(mode==5)
                    {
                        // Same wrapped local tone, with a crown-scale directional term shared by neighbouring masses.
                        var radial=(m.Center-middle).Normalized();
                        double macro=Math.Clamp((radial.Dot(Lighting.WorldLight)+1)*.5,0,1);
                        content.Append($"<path d='{path}' fill='{Lighting.Color(Lighting.Gray(macro))}' fill-rule='evenodd' opacity='.55'/>");
                    }
                }
                content.Append($"<path class='mass-edge' d='{path}' fill='none' stroke='#364238' stroke-width='.18' stroke-linejoin='round'/>");
            }
            plates.Add((test.Id,views[v].Name,names[mode],"<defs>"+defs.ToString()+"</defs>"+content.ToString(),all.ToArray(),sumArea));
        }
    }
    Console.WriteLine($"{test.Id}: {legacy.Nodes.Length} nodes, {legacy.Masses.Length} identical mass centres/radii.");
}
foreach(var test in cases)foreach(var view in views)
{
    var group=plates.Where(p=>p.Case==test.Id&&p.View==view.Name&&names.Skip(2).Contains(p.Variant)).ToArray();
    Require(group.Length==4&&group.All(p=>p.SumArea==group[0].SumArea&&p.Points.SequenceEqual(group[0].Points)),"O2 geometry changed across lighting variants.");
}
// One physical frame and one scale for every case and view, no per-panel auto-fit.
var points=plates.SelectMany(p=>p.Points).ToArray();
double xmin=Math.Floor(points.Min(p=>p.X)-5),ymin=Math.Floor(points.Min(p=>p.Y)-5),xmax=Math.Ceiling(points.Max(p=>p.X)+5),ymax=Math.Ceiling(points.Max(p=>p.Y)+5);
double width=xmax-xmin,height=ymax-ymin;
Require(width>0&&height>0&&double.IsFinite(width+height),"Invalid common frame.");
string opening=$"<svg xmlns='http://www.w3.org/2000/svg' width='{F(width)}mm' height='{F(height)}mm' viewBox='{F(xmin)} {F(ymin)} {F(width)} {F(height)}'>";
var html=new StringBuilder("<!doctype html><html lang='it'><meta charset='utf-8'><title>LE11E - Illuminazione</title><style>body{font:15px system-ui;margin:20px;color:#222;background:#fff}table{border-collapse:collapse;width:100%;table-layout:fixed}td,th{border:1px solid #ccc;padding:4px;text-align:center}th:first-child{width:85px}svg{display:block;width:100%;height:auto}small{display:block;color:#444}h2{margin-top:30px}</style><h1>LE11E - Illuminazione sulla stessa geometria</h1><p>Legacy ed Enhanced neutri; Flat, Direct, Wrap e Crown usano O2 identico. Luce fisica fissa nello spazio, niente texture o tratteggio. Direct: Lambert. Wrap: diffusione estesa. Crown: Wrap piu tono della chioma (55%). Ordine per centro, non occlusione reale. Scala SVG 1:100; il browser ridimensiona tutte le celle allo stesso modo.</p><main>");
foreach(var test in cases)
{
    html.Append($"<h2>{test.Id} - {test.Seed}</h2><table><thead><tr><th>Vista</th>");foreach(var n in names)html.Append($"<th>{n}</th>");html.Append("</tr></thead><tbody>");
    foreach(var view in views)
    {
        html.Append($"<tr><th>{view.Name}</th>");
        foreach(var p in plates.Where(p=>p.Case==test.Id&&p.View==view.Name))
        {
            string file=$"{p.Case}-{p.View}-{p.Variant}.svg";
            File.WriteAllText(Path.Combine(output,file),opening+p.Content+"</svg>\n",new UTF8Encoding(false));
            rows.Add(new{p.Case,p.View,p.Variant,File=file,Sha256=Hash(Path.Combine(output,file)),SummedAreaM2=p.SumArea/100});
            html.Append($"<td><img style='width:100%;height:auto' src='{file}' alt='{p.Variant}'><a href='{file}'>SVG</a><small>Somma aree: {F(p.SumArea/100)} m²</small></td>");
        }
        html.Append("</tr>");
    }
    html.Append("</tbody></table>");
}
html.Append("<p>La somma delle aree individuali conta le sovrapposizioni piu' volte: non e' area della chioma. La calibrazione O1 usa la somma delle tre aree ortogonali Legacy per singola massa; O2 mantiene la stessa scala 3D. Nessun aggiustamento per vista. Nessuna fusione tra masse diverse. Le sette bande tonali sono strisce vettoriali campionate e tagliate dal contorno, non una tecnica grafica definitiva. La profondita e le normali sono locali alla massa; non sono calcolate ombre portate o occlusione fra masse. I prototipi non sono un renderer produttivo.</p></main></html>");
File.WriteAllText(Path.Combine(output,"index.html"),html.ToString(),new UTF8Encoding(false));
var report=new{Status="Complete",Release="LE11E",PaperScale=100,Projections=rows.Count,LayoutChecks=layouts.Count,CalibrationChecks=fits.Count,TemplateChecks=convergence.Count,GeometryChecks=cases.Length*views.Length,NormalMaps=lightChecks.Count,NormalSamples=lightCache.Values.Sum(x=>x.Hits),LightingChecks=lightChecks,Light=new[]{Lighting.WorldLight.X,Lighting.WorldLight.Y,Lighting.WorldLight.Z},Frame=new[]{xmin,ymin,width,height},Layouts=layouts,Fits=fits,Convergence=convergence,Views=rows};
File.WriteAllText(Path.Combine(output,"report.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true})+"\n",new UTF8Encoding(false));
var manifest=Directory.GetFiles(output).OrderBy(p=>Path.GetFileName(p),StringComparer.Ordinal).Select(p=>Hash(p)+"  "+Path.GetFileName(p)).ToArray();
File.WriteAllLines(Path.Combine(output,"MANIFEST.sha256"),manifest,new UTF8Encoding(false));
Console.WriteLine($"LE11E complete: {rows.Count} SVG, {layouts.Count} layout checks, {fits.Count} calibrations, {convergence.Count} template checks.");
