using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using ProceduralFlora;
using ProceduralFlora.CrownMassLab;
using ProceduralFlora.CrownLightLab;
using ProceduralFlora.CrownInkLab;
using ProceduralFlora.CrownOrientationLab;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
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
var cases=new[]{(Id:"Round",Seed:"Quercolia ventosa",Variant:Variant.Round),(Id:"Spreading",Seed:"Quercolia ventosa",Variant:Variant.Spreading),(Id:"Irregular",Seed:"Quercolia ventosa",Variant:Variant.Irregular)};
var specimens=Specimens.All();
string[] names=["Quadrant","Yaw","YawPitch","YawPitchRoll"];
const int resolution=64;
var quadrantCal=new Dictionary<(int Template,double Yaw,int View),double>();
double CalibrationArea(int template,double yaw,int view)
{
    var key=(template,yaw,view);if(quadrantCal.TryGetValue(key,out double a))return a;
    var c=views[view].Camera;
    a=Projection.Build(specimens[template].Lobes,new Camera(c.Kind,c.AzimuthDeg-yaw,c.ElevationDeg),96)[1].Area;
    quadrantCal.Add(key,a);return a;
}
var quadrantCache=new Dictionary<(int Template,Orientation Rot,int View),(Projection.Result Shape,Lighting Light)>();
var layouts=new List<object>();var fits=new List<object>();var angles=new List<object>();var audits=new List<object>();var convergence=new List<object>();var rows=new List<object>();
var plates=new List<(string Case,string View,string Variant,string Mode,string Content,Vec2[] Points,double SumArea)>();
int rotations=0,fieldChecks=0,neutralInkChecks=0,normalMaps=0;long normalSamples=0;
double maxResidual=0,minFacing=1,maxFieldError=0;
foreach(var test in cases)
{
    var legacy=TreeSnapshot.Capture(test.Seed,test.Variant,FoliageMassEngine.Legacy);
    var enhanced=TreeSnapshot.Capture(test.Seed,test.Variant,FoliageMassEngine.LegacyEnhanced);
    legacy.RequireSameLayout(enhanced);
    layouts.Add(new{Case=test.Id,test.Seed,Nodes=legacy.Nodes.Length,Masses=legacy.Masses.Length,IdenticalLayout=true});
    var middle=legacy.Masses.Aggregate(Vec3.Zero,(s,m)=>s+m.Center)/legacy.Masses.Length;
    var hasChildren=new bool[legacy.Nodes.Length];foreach(int parent in legacy.Parents)if(parent>=0)hasChildren[parent]=true;
    var tips=Enumerable.Range(0,legacy.Nodes.Length).Where(i=>!hasChildren[i]&&legacy.Parents[i]>=0).ToArray();
    Require(tips.Length>0,"No terminal branches.");
    var placements=legacy.Masses.Select((m,i)=>{
        int template=i%specimens.Length;
        var radial=m.Center-middle;
        int tip=tips.OrderBy(j=>legacy.Nodes[j].DistanceSquaredTo(m.Center)).ThenBy(j=>j).First();
        var branch=legacy.Nodes[tip]-legacy.Nodes[legacy.Parents[tip]];
        bool fallback=radial.X*radial.X+radial.Z*radial.Z<1e-12;
        double yaw=Orientation.RadialYaw(fallback?branch:radial);
        double q=Orientation.Quadrant(yaw);
        var outward=new Vec3(1,0,0).RotateY(yaw*Math.PI/180);
        if(branch.Dot(outward)<0)branch=-branch;
        double pitch=Math.Clamp(Math.Atan2(branch.Y,Math.Sqrt(branch.X*branch.X+branch.Z*branch.Z))*180/Math.PI,-35,35);
        double roll=Rng.FromString($"{test.Seed}/{test.Id}/{i}/orientation-roll").Range(-30,30);
        Orientation[] variants=[new(q,0,0),new(yaw,0,0),new(yaw,pitch,0),new(yaw,pitch,roll)];
        double target=Enumerable.Range(0,3).Sum(v=>Area(m.Form.Project(views[v].Camera,0).PhysicalOutline())*m.Radius*m.Radius);
        double source=Enumerable.Range(0,3).Sum(v=>CalibrationArea(template,q,v));
        double scale=Math.Sqrt(target/source);
        Require(double.IsFinite(scale)&&scale>0&&Math.Abs(source*scale*scale/target-1)<1e-10,"Invalid baseline calibration.");
        fits.Add(new{Case=test.Id,Index=i,Template=specimens[template].Name,Center=new[]{m.Center.X,m.Center.Y,m.Center.Z},m.Radius,Scale=scale,LegacyThreeArea=target,UnblendedThreeArea=source*scale*scale,NearestTip=tip,TipDistance=legacy.Nodes[tip].DistanceTo(m.Center),RadialFallback=fallback});
        var rotated=variants.Select((rot,k)=>{
            rot.Validate();rotations++;
            var local=specimens[template].Lobes;var lobes=local.Select(l=>l.Rotated(rot.Apply)).ToArray();
            // Check the field itself, not just Euler angles; all deformation coefficients remain identical.
            for(int j=0;j<local.Length;j++)foreach(double t in new[]{-1.0,-.5,0,.5,1.0})
            {
                var p=local[j].Axis(t)+new Vec3(.31,-.23,.17);
                double error=Math.Abs(local[j].Field(p)-lobes[j].Field(rot.Apply(p)));
                maxFieldError=Math.Max(maxFieldError,error);fieldChecks++;
                Require(error<1e-9&&(rot.Apply(local[j].Axis(t))-lobes[j].Axis(t)).Length<1e-9,"Rigid field/axis invariance failed.");
            }
            angles.Add(new{Case=test.Id,Index=i,Variant=names[k],rot.Yaw,rot.Pitch,rot.Roll,AngularError=Orientation.Distance(rot.Yaw,yaw),Scale=scale,Center=new[]{m.Center.X,m.Center.Y,m.Center.Z}});
            return lobes;
        }).ToArray();
        return (Template:template,Variants:variants,Lobes:rotated,Scale:scale);
    }).ToArray();
    Require(placements.Select(p=>Math.Round(p.Variants[1].Yaw,6)).Distinct().Count()>4,"Continuous yaw did not diversify orientations.");
    for(int v=0;v<views.Length;v++)
    {
        var cam=views[v].Camera;var projectedNodes=legacy.Nodes.Select(cam.Project).ToArray();
        var wood=new StringBuilder("<g class='wood' fill='none' stroke='#6c655b' stroke-linecap='round'>");
        for(int i=0;i<legacy.Nodes.Length;i++)
        {
            int parent=legacy.Parents[i];if(parent<0)continue;var a=projectedNodes[parent];var b=projectedNodes[i];
            wood.Append($"<path d='M{F(a.X)} {F(a.Y)} L{F(b.X)} {F(b.Y)}' stroke-width='{F(Math.Max(.12,legacy.Radii[i]*1.4))}'/>");
        }
        wood.Append("</g>");
        var order=Enumerable.Range(0,legacy.Masses.Length).OrderBy(i=>cam.Depth(legacy.Masses[i].Center)).ThenBy(i=>i).ToArray();
        // Neutral Legacy and Enhanced references, unchanged physical supports.
        for(int r=0;r<2;r++)
        {
            var content=new StringBuilder(wood.ToString());var all=new List<Vec2>(projectedNodes);double area=0;
            foreach(int i in order)
            {
                var m=(r==0?legacy:enhanced).Masses[i];var center=cam.Project(m.Center);
                var loop=m.Form.Project(cam,0).PhysicalOutline().Select(p=>center+p*m.Radius).ToArray();
                all.AddRange(loop);area+=Area(loop);
                content.Append($"<path d='{Ink.Polyline(loop)} Z' fill='#d8d8d8' stroke='#364238' stroke-width='.18'/>");
            }
            plates.Add((test.Id,views[v].Name,r==0?"Legacy":"Enhanced","Neutral",content.ToString(),all.ToArray(),area));
        }
        for(int k=0;k<names.Length;k++)
        {
            Console.WriteLine($"{test.Id}/{views[v].Name}/{names[k]}: sampling {placements.Length} masses...");
            var shapes=new Projection.Result[placements.Length];var instances=new Instance[placements.Length];
            for(int i=0;i<placements.Length;i++)
            {
                var p=placements[i];var m=legacy.Masses[i];var lobes=p.Lobes[k];var key=(p.Template,p.Variants[k],v);
                if(k!=0||!quadrantCache.TryGetValue(key,out var result))
                {
                    var shape=Projection.Build(lobes,cam,resolution)[2];var light=new Lighting(lobes,cam);
                    result=(shape,light);normalMaps++;normalSamples+=light.Hits;
                    maxResidual=Math.Max(maxResidual,light.MaxResidual);minFacing=Math.Min(minFacing,light.MinFacing);
                    if(k==0)quadrantCache.Add(key,result);
                }
                shapes[i]=result.Shape;
                if(i==0)
                {
                    var fine=Projection.Build(lobes,cam,96)[2];double delta=Math.Abs(result.Shape.Area/fine.Area-1);
                    Require(delta<.05,"Representative projection convergence failed.");
                    convergence.Add(new{Case=test.Id,View=views[v].Name,Variant=names[k],Index=i,RelativeAreaChange=delta});
                }
                var center=cam.Project(m.Center);
                var loops=result.Shape.Loops.Select(l=>l.Select(pnt=>center+pnt*p.Scale).ToArray()).ToArray();
                double macro=Math.Clamp(((m.Center-middle).Normalized().Dot(Lighting.WorldLight)+1)*.5,0,1);
                instances[i]=new(new Support(loops),center,p.Scale,cam.Depth(m.Center),macro,result.Light);
            }
            var ink=instances.Select((m,i)=>{
                string seed=$"{test.Seed}/{test.Id}/{views[v].Name}/{i}";
                return (Edges:Ink.SelectEdges(m.Shape,instances.Where((_,j)=>j!=i).Select(a=>a.Shape).ToArray(),seed),Texture:Ink.Texture(m,cam.ProjectDirection(Lighting.WorldLight),seed));
            }).ToArray();
            var depth=Ink.DepthAudit(instances);
            audits.Add(new{Case=test.Id,View=views[v].Name,Variant=names[k],Depth=depth,Detail=ink.Sum(a=>a.Texture.Details),Hatch=ink.Sum(a=>a.Texture.Hatches),Omitted=ink.Sum(a=>a.Edges.Omitted)});
            double sumArea=shapes.Select((s,i)=>s.Area*placements[i].Scale*placements[i].Scale).Sum();
            var points=projectedNodes.Concat(instances.SelectMany(m=>m.Shape.Loops.SelectMany(l=>l))).ToArray();
            string Draw(bool withInk)
            {
                var defs=new StringBuilder();var content=new StringBuilder(wood.ToString());
                foreach(int i in order)
                {
                    var m=instances[i];string path=m.Shape.Path;
                    content.Append($"<path class='support' d='{path}' fill='#d8d8d8' fill-rule='evenodd'/>");
                    if(withInk)
                    {
                        string id=$"m{i}";string localPath=string.Join(" ",shapes[i].Loops.Select(l=>Ink.Polyline(l)+" Z"));
                        defs.Append($"<clipPath id='{id}c'><path d='{localPath}' clip-rule='evenodd'/></clipPath><g id='{id}' clip-path='url(#{id}c)'>{m.Light.Paths(true)}</g>");
                        defs.Append($"<clipPath id='{id}ink'><path d='{path}' clip-rule='evenodd'/></clipPath>");
                        content.Append($"<use href='#{id}' transform='translate({F(m.Center.X)} {F(m.Center.Y)}) scale({F(m.Scale)})'/>");
                        content.Append($"<path d='{path}' fill='{Lighting.Color(Lighting.Gray(m.Macro))}' fill-rule='evenodd' opacity='.55'/>");
                        content.Append($"<path class='hatch' d='{ink[i].Texture.Hatch}' clip-path='url(#{id}ink)' fill='none' stroke='#4c4c4c' stroke-width='.10' stroke-linecap='round'/>");
                        content.Append($"<path class='detail' d='{ink[i].Texture.Detail}' clip-path='url(#{id}ink)' fill='none' stroke='#454545' stroke-width='.13' stroke-linecap='round' stroke-linejoin='round'/>");
                        path=ink[i].Edges.Path;
                    }
                    content.Append($"<path class='mass-edge' d='{path}' fill='none' stroke='#364238' stroke-width='.18' stroke-linejoin='round' stroke-linecap='round'/>");
                }
                return "<defs>"+defs+"</defs>"+content;
            }
            string neutral=Draw(false),marked=Draw(true);
            IEnumerable<string?> Supports(string content)=>XElement.Parse("<svg>"+content+"</svg>").Elements("path").Where(e=>(string?)e.Attribute("class")=="support").Select(e=>(string?)e.Attribute("d"));
            Require(Supports(neutral).Count()==placements.Length&&Supports(neutral).SequenceEqual(Supports(marked)),"Ink changed the physical geometry.");neutralInkChecks++;
            plates.Add((test.Id,views[v].Name,names[k],"Neutral",neutral,points,sumArea));
            plates.Add((test.Id,views[v].Name,names[k],"Ink",marked,points,sumArea));
        }
    }
}
var allPoints=plates.SelectMany(p=>p.Points).ToArray();
double xmin=Math.Floor(allPoints.Min(p=>p.X)-5),ymin=Math.Floor(allPoints.Min(p=>p.Y)-5),width=Math.Ceiling(allPoints.Max(p=>p.X)+5)-xmin,height=Math.Ceiling(allPoints.Max(p=>p.Y)+5)-ymin;
Require(width>0&&height>0&&double.IsFinite(width+height),"Invalid common frame.");
string opening=$"<svg xmlns='http://www.w3.org/2000/svg' width='{F(width)}mm' height='{F(height)}mm' viewBox='{F(xmin)} {F(ymin)} {F(width)} {F(height)}'>";
var html=new StringBuilder("<!doctype html><html lang='it'><meta charset='utf-8'><title>LE11F1 - Orientamento continuo</title><style>body{font:15px system-ui;margin:20px;color:#222;background:#fff}table{border-collapse:collapse;width:100%;table-layout:fixed}td,th{border:1px solid #ccc;padding:5px;text-align:center}th:first-child{width:85px}img{display:block;width:100%;height:auto}h2{margin-top:30px}</style><h1>LE11F1 - Orientamento tridimensionale</h1><p>Quadranti / yaw continuo / yaw e pitch / yaw, pitch e roll. Stessi centri, scala O1 calibrata una volta sui quadranti, O2, luce Crown e segno Selective-Both (solo ipotesi). Scala SVG 1:100, frame comune, campionamento uguale in ogni colonna. Riferimenti Legacy/Enhanced neutri. Pitch dal terminale piu vicino (proxy, non attacco certo), roll deterministico. La geometria locale e la scala fisica non variano; le aree proiettate e i segni visibili possono variare.</p>");
foreach(var test in cases)
{
    html.Append($"<h2>{test.Id}</h2><table><thead><tr><th>Vista</th><th>Riferimento</th>{string.Concat(names.Select(n=>$"<th>{n}</th>"))}</tr></thead><tbody>");
    foreach(var view in views)foreach(string mode in new[]{"Neutral","Ink"})
    {
        html.Append($"<tr><th>{view.Name}<br>{mode}</th>");
        var group=plates.Where(p=>p.Case==test.Id&&p.View==view.Name&&p.Mode==mode&&names.Contains(p.Variant)).ToArray();
        Require(group.Length==4,"Missing orientation comparison.");
        var reference=plates.Single(p=>p.Case==test.Id&&p.View==view.Name&&p.Variant==(mode=="Neutral"?"Legacy":"Enhanced"));
        foreach(var p in new[]{reference}.Concat(group))
        {
            string file=$"{p.Case}-{p.View}-{p.Variant}-{p.Mode}.svg";
            File.WriteAllText(Path.Combine(output,file),opening+p.Content+"</svg>\n",new UTF8Encoding(false));
            rows.Add(new{p.Case,p.View,p.Variant,p.Mode,File=file,Sha256=Hash(Path.Combine(output,file)),SummedAreaM2=p.SumArea/100});
            html.Append($"<td><img loading='lazy' src='{file}' alt='{p.Variant}'><a href='{file}'>{p.Variant} SVG</a></td>");
        }
        html.Append("</tr>");
    }
    html.Append("</tbody></table>");
}
html.Append("<p>Neutral: contorni completi e riempimento uniforme. Ink: identico supporto, luce Crown, contorno selettivo e entrambi i segni. Painter ancora per centro; audit campionato nel JSON. Nessuna modifica produttiva.</p></html>");
File.WriteAllText(Path.Combine(output,"index.html"),html.ToString(),new UTF8Encoding(false));
var report=new{Status="Complete",Release="LE11F1",PaperScale=100,ProjectionResolution=resolution,LightingResolution=Lighting.Cells,Projections=rows.Count,LayoutChecks=layouts.Count,CalibrationChecks=fits.Count,RotationChecks=rotations,FieldChecks=fieldChecks,MaxFieldError=maxFieldError,NeutralInkChecks=neutralInkChecks,NormalMaps=normalMaps,NormalSamples=normalSamples,MaxResidual=maxResidual,MinFacing=minFacing,Frame=new[]{xmin,ymin,width,height},Layouts=layouts,Fits=fits,Angles=angles,Convergence=convergence,Audits=audits,Views=rows};
File.WriteAllText(Path.Combine(output,"report.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true})+"\n",new UTF8Encoding(false));
File.WriteAllLines(Path.Combine(output,"MANIFEST.sha256"),Directory.GetFiles(output).OrderBy(p=>Path.GetFileName(p),StringComparer.Ordinal).Select(p=>Hash(p)+"  "+Path.GetFileName(p)).ToArray(),new UTF8Encoding(false));
Console.WriteLine($"LE11F1 complete: {rows.Count} SVG, {rotations} rigid rotations, {fieldChecks} field/axis checks, {neutralInkChecks} neutral/ink geometry checks.");
