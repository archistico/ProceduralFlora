using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using ProceduralFlora;
using ProceduralFlora.CrownMassLab;
using ProceduralFlora.CrownLightLab;
using ProceduralFlora.CrownInkLab;
using ProceduralFlora.Geometry;
using ProceduralFlora.OrganicMassLab;
using ProceduralFlora.Rendering;

Ink.SelfCheck();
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
string[] names=["Legacy","Enhanced","Full-None","Full-Detail","Full-Hatch","Full-Both","Selective-None","Selective-Detail","Selective-Hatch","Selective-Both"];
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
var inkChecks=new List<object>();var depthChecks=new List<object>();
var diagnostics=new Dictionary<(string Case,string View),(double Total,double Covered,double Omitted,int Detail,int Hatch,Ink.DepthResult Depth)>();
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
        var instances=placements.Select((placement,i)=>{
            var m=legacy.Masses[i];var center=cam.Project(m.Center);
            var shape=Get(placement.Template,placement.Yaw,v)[2];
            var loops=shape.Loops.Select(l=>l.Select(p=>center+p*placement.Scale).ToArray()).ToArray();
            double macro=Math.Clamp(((m.Center-middle).Normalized().Dot(Lighting.WorldLight)+1)*.5,0,1);
            return new Instance(new Support(loops),center,placement.Scale,cam.Depth(m.Center),macro,GetLight(placement.Template,placement.Yaw,v));
        }).ToArray();
        var depth=Ink.DepthAudit(instances);
        depthChecks.Add(new{Case=test.Id,View=views[v].Name,depth.Overlaps,depth.Disagreements,depth.SignificantDisagreements,depth.MaxGap});
        var ink=instances.Select((m,i)=>{
            string seed=$"{test.Seed}/{test.Id}/{views[v].Name}/{i}";
            var edges=Ink.SelectEdges(m.Shape,instances.Where((_,j)=>j!=i).Select(a=>a.Shape).ToArray(),seed);
            var texture=Ink.Texture(m,cam.ProjectDirection(Lighting.WorldLight),seed);
            return (Edges:edges,Texture:texture);
        }).ToArray();
        var audit=(Total:ink.Sum(a=>a.Edges.Total),Covered:ink.Sum(a=>a.Edges.Covered),Omitted:ink.Sum(a=>a.Edges.Omitted),Detail:ink.Sum(a=>a.Texture.Details),Hatch:ink.Sum(a=>a.Texture.Hatches),Depth:depth);
        diagnostics.Add((test.Id,views[v].Name),audit);
        inkChecks.Add(new{Case=test.Id,View=views[v].Name,TotalEdge=audit.Total,CoveredEdge=audit.Covered,OmittedEdge=audit.Omitted,DetailMarks=audit.Detail,HatchMarks=audit.Hatch});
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
                    loops=instances[i].Shape.Loops;
                    sumArea+=shape.Area*placement.Scale*placement.Scale;
                }
                all.AddRange(loops.SelectMany(l=>l));
                string path=mode>=2?instances[i].Shape.Path:string.Join(" ",loops.Select(l=>"M"+string.Join(" L",l.Select(p=>$"{F(p.X)} {F(p.Y)}"))+" Z"));
                content.Append($"<path d='{path}' fill='#d8d8d8' fill-rule='evenodd'/>");
                if(mode>=2)
                {
                    var placement=placements[i];var shape=Get(placement.Template,placement.Yaw,v)[2];
                    string id=$"t{placement.Template}y{placement.Yaw}v{v}";
                    if(defined.Add(id))
                    {
                        string localPath=string.Join(" ",shape.Loops.Select(l=>"M"+string.Join(" L",l.Select(p=>$"{F(p.X)} {F(p.Y)}"))+" Z"));
                        var light=instances[i].Light;
                        defs.Append($"<clipPath id='{id}c'><path d='{localPath}' clip-rule='evenodd'/></clipPath><g id='{id}' clip-path='url(#{id}c)'>{light.Paths(true)}</g>");
                    }
                    content.Append($"<use href='#{id}' transform='translate({F(center.X)} {F(center.Y)}) scale({F(placement.Scale)})'/>");
                    content.Append($"<path d='{path}' fill='{Lighting.Color(Lighting.Gray(instances[i].Macro))}' fill-rule='evenodd' opacity='.55'/>");
                    int flags=(mode-2)%4;bool selective=mode>=6;
                    string clip=$"inkclip{i}";
                    if(flags!=0)defs.Append($"<clipPath id='{clip}'><path d='{path}' clip-rule='evenodd'/></clipPath>");
                    if((flags&2)!=0)content.Append($"<path class='hatch' d='{ink[i].Texture.Hatch}' clip-path='url(#{clip})' fill='none' stroke='#4c4c4c' stroke-width='.10' stroke-linecap='round'/>");
                    if((flags&1)!=0)content.Append($"<path class='detail' d='{ink[i].Texture.Detail}' clip-path='url(#{clip})' fill='none' stroke='#454545' stroke-width='.13' stroke-linecap='round' stroke-linejoin='round'/>");
                    if(selective)path=ink[i].Edges.Path;
                }
                content.Append($"<path class='mass-edge' d='{path}' fill='none' stroke='#364238' stroke-width='.18' stroke-linejoin='round' stroke-linecap='round'/>");
            }
            plates.Add((test.Id,views[v].Name,names[mode],"<defs>"+defs.ToString()+"</defs>"+content.ToString(),all.ToArray(),sumArea));
        }
    }
    Console.WriteLine($"{test.Id}: {legacy.Nodes.Length} nodes, {legacy.Masses.Length} identical mass centres/radii.");
}
foreach(var test in cases)foreach(var view in views)
{
    var group=plates.Where(p=>p.Case==test.Id&&p.View==view.Name&&names.Skip(2).Contains(p.Variant)).ToArray();
    Require(group.Length==8&&group.All(p=>p.SumArea==group[0].SumArea&&p.Points.SequenceEqual(group[0].Points)),"O2 geometry changed across ink variants.");
}
// Check the actual emitted SVG fragments, not just the input point arrays.
// Direct children carry the painter order; definitions may add per-mass clip paths.
int layerChecks=0;
foreach(var test in cases)foreach(var view in views)
{
    var panels=plates.Where(p=>p.Case==test.Id&&p.View==view.Name&&names.Skip(2).Contains(p.Variant))
        .Select(p=>XElement.Parse("<svg>"+p.Content+"</svg>")).ToArray();
    string Layer(XElement panel,string kind)=>string.Concat(panel.Elements("path")
        .Where(e=>(string?)e.Attribute("class")==kind).Select(e=>e.ToString(SaveOptions.DisableFormatting)));
    string Base(XElement panel)=>string.Concat(panel.Elements().Where(e=>e.Name!="defs"&&
        ((string?)e.Attribute("class") is not ("mass-edge" or "detail" or "hatch")))
        .Select(e=>e.ToString(SaveOptions.DisableFormatting)));
    string LightDefinitions(XElement panel)=>string.Concat(panel.Element("defs")!.Elements()
        .Where(e=>!((string?)e.Attribute("id")??"").StartsWith("inkclip",StringComparison.Ordinal))
        .Select(e=>e.ToString(SaveOptions.DisableFormatting)));
    Require(panels.Length==8&&panels.All(p=>Base(p)==Base(panels[0])&&LightDefinitions(p)==LightDefinitions(panels[0])),"Base tone/geometry or painter order changed.");
    for(int k=0;k<8;k++)
    {
        Require(Layer(panels[k],"mass-edge")==Layer(panels[k<4?0:4],"mass-edge"),"Contour changed with texture.");
        Require(Layer(panels[k],"detail")==((k&1)==0?"":Layer(panels[1],"detail")),"Detail changed with other factors.");
        Require(Layer(panels[k],"hatch")==((k&2)==0?"":Layer(panels[2],"hatch")),"Hatch changed with other factors.");
    }
    layerChecks++;
}
// One physical frame and one scale for every case and view, no per-panel auto-fit.
var points=plates.SelectMany(p=>p.Points).ToArray();
double xmin=Math.Floor(points.Min(p=>p.X)-5),ymin=Math.Floor(points.Min(p=>p.Y)-5),xmax=Math.Ceiling(points.Max(p=>p.X)+5),ymax=Math.Ceiling(points.Max(p=>p.Y)+5);
double width=xmax-xmin,height=ymax-ymin;
Require(width>0&&height>0&&double.IsFinite(width+height),"Invalid common frame.");
string opening=$"<svg xmlns='http://www.w3.org/2000/svg' width='{F(width)}mm' height='{F(height)}mm' viewBox='{F(xmin)} {F(ymin)} {F(width)} {F(height)}'>";
var html=new StringBuilder("<!doctype html><html lang='it'><meta charset='utf-8'><title>LE11F - Segno botanico</title><style>body{font:15px system-ui;margin:20px;color:#222;background:#fff}table{border-collapse:collapse;width:100%;table-layout:fixed}td,th{border:1px solid #ccc;padding:5px;text-align:center}th:first-child{width:90px}img{display:block;width:100%;height:auto}small{display:block;color:#444}h2{margin-top:30px}</style><h1>LE11F - Contorni, dettaglio e tratteggio</h1><p>O2 e luce Crown invariati. Esperimento fattoriale 2x2x2: contorni completi/selettivi, archi botanici assenti/presenti, tratteggio assente/presente. Legacy/Enhanced sono riferimenti fisici neutri, non render produttivi. Scala SVG 1:100; frame globale identico.</p><main>");
foreach(var test in cases)
{
    html.Append($"<h2>{test.Id} - {test.Seed}</h2><table><thead><tr><th>Vista</th><th>Riferimento</th><th>Nessun segno</th><th>Dettaglio</th><th>Tratteggio</th><th>Entrambi</th></tr></thead><tbody>");
    foreach(var view in views)
    {
        var group=plates.Where(p=>p.Case==test.Id&&p.View==view.Name).ToArray();
        Require(group.Length==10,"Missing plate.");
        foreach(int[] indices in new[]{new[]{0,2,3,4,5},new[]{1,6,7,8,9}})
        {
            html.Append($"<tr><th>{view.Name}<br>{(indices[0]==0?"Completi":"Selettivi")}</th>");
            foreach(int index in indices)
            {
                var p=group[index];
                string file=$"{p.Case}-{p.View}-{p.Variant}.svg";
                File.WriteAllText(Path.Combine(output,file),opening+p.Content+"</svg>\n",new UTF8Encoding(false));
                rows.Add(new{p.Case,p.View,p.Variant,File=file,Sha256=Hash(Path.Combine(output,file)),SummedAreaM2=p.SumArea/100});
                html.Append($"<td><img src='{file}' alt='{p.Variant}'><a href='{file}'>{p.Variant} SVG</a></td>");
            }
            html.Append("</tr>");
        }
        var a=diagnostics[(test.Id,view.Name)];
        string ratio=a.Depth.Overlaps==0?"n/d":F(100.0*a.Depth.SignificantDisagreements/a.Depth.Overlaps)+"%";
        html.Append($"<tr><td colspan='6'><small>{view.Name}: contorno omesso {F(100*a.Omitted/a.Total)}% del totale; {a.Detail} archi, {a.Hatch} tratti candidati; profondita discordante &gt;0.5 unita: {a.Depth.SignificantDisagreements}/{a.Depth.Overlaps} campioni sovrapposti ({ratio}).</small></td></tr>");
    }
    html.Append("</tbody></table>");
}
html.Append("<p>I contorni selettivi interrompono soltanto tratti campionati all'interno di un altro supporto proiettato; non e' una unione esatta. Segni di dettaglio Arc della libreria Legacy, distribuzione sperimentale in mezzitoni. Tratteggio sperimentale separato, non quello produttivo. Entrambi sono segni 2D alla scala della tavola, non nuovi organi o rametti; clip even-odd ai supporti. Il report registra le lunghezze e i candidati prima dell'occlusione del painter. L'audit di profondita' confronta il centro con la prima intersezione campionata: non modifica il painter. Nessuna ombra portata o fusione fra masse diverse.</p></main></html>");
File.WriteAllText(Path.Combine(output,"index.html"),html.ToString(),new UTF8Encoding(false));
var report=new{Status="Complete",Release="LE11F",PaperScale=100,Projections=rows.Count,LayoutChecks=layouts.Count,CalibrationChecks=fits.Count,TemplateChecks=convergence.Count,GeometryChecks=cases.Length*views.Length,LayerChecks=layerChecks,NormalMaps=lightChecks.Count,NormalSamples=lightCache.Values.Sum(x=>x.Hits),LightingChecks=lightChecks,InkChecks=inkChecks,DepthChecks=depthChecks,Light=new[]{Lighting.WorldLight.X,Lighting.WorldLight.Y,Lighting.WorldLight.Z},Frame=new[]{xmin,ymin,width,height},Layouts=layouts,Fits=fits,Convergence=convergence,Views=rows};
File.WriteAllText(Path.Combine(output,"report.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true})+"\n",new UTF8Encoding(false));
var manifest=Directory.GetFiles(output).OrderBy(p=>Path.GetFileName(p),StringComparer.Ordinal).Select(p=>Hash(p)+"  "+Path.GetFileName(p)).ToArray();
File.WriteAllLines(Path.Combine(output,"MANIFEST.sha256"),manifest,new UTF8Encoding(false));
Console.WriteLine($"LE11F complete: {rows.Count} SVG, {layouts.Count} layout checks, {fits.Count} calibrations, {convergence.Count} template checks.");
