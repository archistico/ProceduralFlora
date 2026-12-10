using System.Diagnostics;
using System.Globalization;
using ProceduralFlora;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Rendering;
using ProceduralFlora.Processing;
using ProceduralFlora.Scene;

// Command line front-end, handy for batch generation and for testing the library without a UI.
//   flora --type BroadleafTree --seed "Quercolia ventosa" --view Elevation --out tree.svg [--dxf tree.dxf]
//   flora --batch 12 --type Composition --outdir plates/

var opts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
for (int i = 0; i < args.Length; i++)
{
    if (!args[i].StartsWith("--")) continue;
    string key = args[i][2..];
    string value = i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[++i] : "true";
    opts[key] = value;
}

if (opts.ContainsKey("help"))
{
    Console.WriteLine("""
        flora [options]
          --type <ElementType>     BroadleafTree, ConiferTree, PineTree, CypressTree, PalmTree, RoundedShrub, SpreadingShrub,
                                   FloweringShrub, GrassTuft, Boulder, Pebble, StratifiedRock, RockCluster, Composition,
                                   Fern, FloweringHerb, Agave, Cactus
          --seed <text>            any text; same seed = same drawing (random if omitted)
          --view <ViewKind>        Elevation | Plan | Axonometric | Sheet (elevation + plan) | GrowthSeries
          --growth <0..1>          stage of growth (1 = adult)
          --stages <n>             number of stages of a GrowthSeries plate (2..8)
          --nodims                 no dimension lines, scale bar or north arrow
          --azimuth <deg>          rotation of the view around the vertical axis
          --variant <Variant>      broadleaf Round | Oval | Columnar (+ Spreading, Conical, Umbrella, Weeping, Irregular)
                                   conifer Conical | Spire | Tiered      palm Coconut | Date | Fan
                                   fern Arching | Upright               herb Daisy | Clustered
                                   agave OpenRosette | CompactRosette   cactus Columnar | Paddle
          sliders of the STANDARD page, 0..1 (default 0.5):
          --cleartrunk --crownwidth --wood --foliage --masssize --irregularity --branches
          --height/--leaf <scale>  height and leaf texture multipliers (default 1)
          --roughness <0..1>       rocks
          --planstyle Inherit|CrownOutline|CrownAndBranches|BranchSkeleton|Stippled|BotanicalTexture  independent plan convention
          --drawingstyle BotanicalDetailed|DepthStudy|ArchitecturalOutline|OrganicSketch|ArchitecturalEngraving|FacetedSketch  visual style (default BotanicalDetailed)
          --outline <style>        ContinuousSilhouette (default) | ClosedOutlines | ArtisticLostEdges
          --lost <0..1>            lost edges intensity (internal only by default; ignored in ClosedOutlines)
          --companions <n>         shrubs and rocks around the tree in a composition
          --season <Season>        Summer | Spring | Autumn | Winter (deciduous plants only)
          --leafless --flowers --noshadows --noshading --figure
          --fills [--fillthreshold <0..1>]   neutral-grey fills in the darkest shadow zones (default threshold 0.84)
          --hatch Dashed|Engraving  dashed single-direction hatching (STANDARD) or engraving cross hatching
          --light Drafting|Sun      45° light from the upper left in every view, or one physical sun
          --stacked                sheet with the plan under the elevation
          --profile Custom|Cad|Plotter|Illustration|ArchitecturalPlate
          --paper Default|A4|A3|A2  SVG page (default A3 for ArchitecturalPlate, A4 otherwise)
          --scale <denominator>   SVG fixed print scale 1:n (omit or use fit for automatic fit)
          --out <file.svg>  --dxf <file.dxf>  DXF always uses metres, no print scale
          --batch <n> --outdir <dir>     n random plates
          --growframes <n> --outdir <dir> growth animation frames (SVG)
        """);
    return;
}

string Get(string k, string def) => opts.TryGetValue(k, out var v) ? v : def;
double GetD(string k, double def) => opts.TryGetValue(k, out var v) ? double.Parse(v, CultureInfo.InvariantCulture) : def;

var settings = new GenerationSettings
{
    Type = Enum.Parse<ElementType>(Get("type", "BroadleafTree"), true),
    Seed = Get("seed", FloraFactory.RandomSeed()),
    Variant = Enum.Parse<Variant>(Get("variant", Get("shape", "Auto")), true),
    ClearTrunk = GetD("cleartrunk", 0.5),
    CrownWidth = GetD("crownwidth", 0.5),
    WoodThickness = GetD("wood", 0.5),
    Foliage = GetD("foliage", 0.5),
    MassSize = GetD("masssize", 0.5),
    BranchDensity = GetD("branches", 0.5),
    HeightScale = GetD("height", 1),
    LeafSizeScale = GetD("leaf", 1),
    Roughness = GetD("roughness", 0.5),
    Leafless = opts.ContainsKey("leafless"),
    Flowers = opts.ContainsKey("flowers"),
    Companions = (int)GetD("companions", 7),
    Irregularity = GetD("irregularity", 0.5),
};
var view = Enum.Parse<ViewKind>(Get("view", "Elevation"), true);
var render = new RenderOptions
{
    Shadows = !opts.ContainsKey("noshadows"),
    Shading = !opts.ContainsKey("noshading"),
    Leafless = settings.Leafless,
    LostEdges = GetD("lost", 0.5),
    OutlineStyle = Enum.Parse<OutlineStyle>(Get("outline", "ContinuousSilhouette"), true),
    DrawingStyle = Enum.Parse<DrawingStyle>(Get("drawingstyle", "BotanicalDetailed"), true),
    PlanStyle = Enum.Parse<PlanStyle>(Get("planstyle", "Inherit"), true),
    Dimensions = !opts.ContainsKey("nodims"),
    ShowScaleFigure = opts.ContainsKey("figure"),
    Growth = GetD("growth", 1),
    Season = Enum.Parse<Season>(Get("season", "Summer"), true),
    SeriesStages = (int)GetD("stages", 5),
    ShadowFills = opts.ContainsKey("fills"),
    FillThreshold = GetD("fillthreshold", 0.84),
    Hatch = Enum.Parse<HatchStyle>(Get("hatch", "Dashed"), true),
    Lighting = Enum.Parse<LightMode>(Get("light", "Drafting"), true),
    Layout = opts.ContainsKey("stacked") ? SheetLayout.Stacked : SheetLayout.SideBySide,
};
double azimuth = GetD("azimuth", 0);
var profile = Enum.Parse<ExportProfile>(Get("profile", "Custom"), true);
var paper = Enum.Parse<ExportPaper>(Get("paper", "Default"), true);
double? printScale = Get("scale", "fit").Equals("fit", StringComparison.OrdinalIgnoreCase) ? null : GetD("scale", 0);
ExportPlan Plan(GenerationSettings s) => ExportProfiles.Resolve(new PlateConfiguration(s, view, azimuth, render), profile, paper, printScale);
var initialPlan = Plan(settings); // validate before writing any output

int growFrames = (int)GetD("growframes", 0);
if (growFrames > 0)
{
    if (profile == ExportProfile.ArchitecturalPlate)
        throw new ArgumentException("ArchitecturalPlate is a two-view sheet, not a growth animation profile.");
    // growth animation: N frames, all fitted to the adult size
    string dir = Get("outdir", "growth");
    Directory.CreateDirectory(dir);
    var scene = FloraFactory.Create(settings);
    var camera = Camera.For(view is ViewKind.Sheet or ViewKind.GrowthSeries ? ViewKind.Elevation : view, azimuth);
    var adult = SceneRenderer.Render(scene, camera, initialPlan.Configuration.Options with { Growth = 1, Dimensions = false });
    Parallel.For(0, growFrames, i =>
    {
        double g = 0.05 + 0.95 * Math.Pow((i + 1.0) / growFrames, 1.25);
        var plate = SceneRenderer.Render(scene, camera, initialPlan.Configuration.Options with { Growth = g, Dimensions = false }, adult.Bounds);
        string framePath = Path.Combine(dir, $"frame_{i:000}.svg");
        ExportPaths.Validate(framePath);
        File.WriteAllText(framePath, SvgExporter.Export(initialPlan.PreparePlate(plate), initialPlan.Svg with { OptimizeForPlotter = profile == ExportProfile.Plotter }));
    });
    Console.WriteLine($"{growFrames} frames in {dir}");
    return;
}

int batch = (int)GetD("batch", 0);
if (batch > 0)
{
    string dir = Get("outdir", "plates");
    Directory.CreateDirectory(dir);
    for (int i = 0; i < batch; i++)
    {
        var s = settings.Clone();
        s.Seed = FloraFactory.RandomSeed();
        Produce(s, Path.Combine(dir, $"{i:00}_{s.Type}_{initialPlan.Configuration.View}.svg"), null);
    }
    return;
}

Produce(settings, Get("out", "flora.svg"), opts.TryGetValue("dxf", out var dxf) ? dxf : null);

void Produce(GenerationSettings s, string svgPath, string? dxfPath)
{
    if (dxfPath is null) ExportPaths.Validate(svgPath);
    else ExportPaths.Validate(svgPath, dxfPath);
    var sw = Stopwatch.StartNew();
    var plan = Plan(s);
    var scene = FloraFactory.Create(plan.Configuration.Settings);
    long tGen = sw.ElapsedMilliseconds;
    var plate = plan.PreparePlate(SceneRenderer.Render(scene, Camera.For(plan.Configuration.View, azimuth),
        profile == ExportProfile.Custom ? plan.Configuration.Options : plan.Configuration.EffectiveOptions));
    long tRender = sw.ElapsedMilliseconds - tGen;
    // Serialize before writing, so a rejected fixed scale does not create a partial drawing.
    string svg = SvgExporter.Export(plate, plan.Svg);
    string? dxfText = dxfPath is null ? null : DxfExporter.Export(plate, plan.IncludeDxfTitle);
    File.WriteAllText(svgPath, svg);
    if (dxfPath is not null && dxfText is not null) File.WriteAllText(dxfPath, dxfText);
    Console.WriteLine($"{svgPath}: {scene.Title} ({s.Type}, seed \"{s.Seed}\") - {plate.Strokes.Count} strokes, " +
                      $"generate {tGen} ms, render {tRender} ms");
}
