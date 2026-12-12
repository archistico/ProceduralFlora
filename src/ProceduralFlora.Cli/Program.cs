using System.Diagnostics;
using System.Globalization;
using ProceduralFlora;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Processing;
using ProceduralFlora.Scene;

using ProceduralFlora.Cli;

var parsed = CliParser.Parse(args);
bool verbose = args.Contains("--verbose", StringComparer.OrdinalIgnoreCase);
if (parsed.Command is not { } command)
{
    if (parsed.Error == "Catalog engine removed in LE08; use Legacy or LegacyEnhanced")
        Console.Error.WriteLine(parsed.Error);
    else Report(parsed.Exception ?? new ArgumentException(parsed.Error), verbose);
    return 2;
}
try { Run(command); return 0; }
catch (Exception ex)
{
    Report(ex is AggregateException aggregate ? aggregate.Flatten().InnerExceptions[0] : ex, command.Verbose);
    return 1;
}

static void Report(Exception ex, bool verbose) => Console.Error.WriteLine(verbose ? ex.ToString() :
    string.Join(" ", ex.Message.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)));

static void Run(CliCommand command)
{
    if (command.Help)
    {
        Console.WriteLine("""
            flora [options]
              --verbose                 show exception details on stderr
              --type <ElementType>     BroadleafTree, ConiferTree, PineTree, CypressTree, PalmTree, RoundedShrub, SpreadingShrub,
                                       FloweringShrub, GrassTuft, Boulder, Pebble, StratifiedRock, RockCluster, Composition,
                                       Fern, FloweringHerb, Agave, Cactus
              --seed <text>            any text; same seed = same drawing (random if omitted)
              --view <ViewKind>        Elevation | Plan | Axonometric | Sheet (elevation + plan) | GrowthSeries
              --growth <0.05..1>          stage of growth (1 = adult)
              --stages <n>             number of stages of a GrowthSeries plate (2..8)
              --nodims                 no dimension lines, scale bar or north arrow
              --localdepth             experimental local vector visibility (inactive with effective solid fills or independent plan symbols)
              --azimuth <deg>          rotation of the view around the vertical axis
              --variant <Variant>      broadleaf Round | Oval | Columnar (+ Spreading, Conical, Umbrella, Weeping, Irregular)
                                       conifer Conical | Spire | Tiered      palm Coconut | Date | Fan
                                       fern Arching | Upright               herb Daisy | Clustered
                                       agave OpenRosette | CompactRosette   cactus Columnar | Paddle
              sliders of the STANDARD page, 0..1 (default 0.5):
              --cleartrunk --crownwidth --wood --foliage --masssize --irregularity --branches
              --architecture Colonization|Monopodial|Sympodial  broadleaf skeleton (default Colonization)
              --massengine Legacy|LegacyEnhanced  Enhanced for BroadleafTree and Composition
              --harmonicbranches      experimental 3D branch trajectories (colonization plants only)
              --smoothjunctions       experimental anchored/flared wood junctions (colonization plants only)
              --developingorgans      experimental fern/agave development and herb phyllotaxis
              --height/--leaf <scale>  height 0.5..1.6; leaf 0.5..2 (default 1)
              --roughness <0..1>       rocks
              --planstyle Inherit|CrownOutline|CrownAndBranches|BranchSkeleton|Stippled|BotanicalTexture  independent plan convention
              --lod Symbolic|Architectural|Detailed|Illustrative  manual detail level (default Illustrative; 0..3 also accepted)
              --drawingstyle BotanicalDetailed|DepthStudy|ArchitecturalOutline|OrganicSketch|ArchitecturalEngraving|FacetedSketch  visual style (default BotanicalDetailed)
              --outline <style>        ContinuousSilhouette (default) | ClosedOutlines | ArtisticLostEdges
              --lost <0..1>            lost edges intensity (internal only by default; ignored in ClosedOutlines)
              --companions <n>         shrubs and rocks around the tree in a composition
              --season <Season>        Summer | Spring | Autumn | Winter (deciduous plants only)
              --leafless --flowers --noshadows --noshading --figure
              --fills [--fillthreshold <0.6..0.97>]   neutral-grey fills in the darkest shadow zones (default threshold 0.84)
              --hatch Dashed|Engraving  dashed single-direction hatching (STANDARD) or engraving cross hatching
              --light Drafting|Sun      45° light from the upper left in every view, or one physical sun
              --stacked                sheet with the plan under the elevation
              --profile Custom|Cad|Plotter|Illustration|ArchitecturalPlate
              --paper Default|A4|A3|A2  SVG page (default A3 for ArchitecturalPlate, A4 otherwise)
              --scale <denominator>   SVG fixed print scale 1:n (omit or use fit for automatic fit)
              --out <file.svg>  --dxf <file.dxf>  DXF always uses metres, no print scale
              --diagnostics <prefix>    write <prefix>.json and <prefix>.html beside the normal SVG (single view, Custom profile)
              --leaf-gallery <new directory>  isolated R34B leaf SVG/DXF laboratory (standalone command)
              --batch <n> --outdir <dir>     n random plates
              --growframes <n> --outdir <dir> growth animation frames (SVG)
            """);
        return;
    }
    if (command.LeafGallery is { } gallery) { LeafGallery.Write(gallery); return; }
    var configuration = command.Configuration!;
    var settings = configuration.Settings;
    FoliageMassPolicy.EnsureAvailable(settings.MassEngine);
    var view = configuration.View;
    var azimuth = configuration.Azimuth;
    var render = configuration.Options;
    var profile = command.Profile;
    ExportPlan Plan(GenerationSettings s) => ExportProfiles.Resolve(new PlateConfiguration(s, view, azimuth, render), profile, command.Paper, command.PrintScale);
    var initialPlan = Plan(settings);
    string? diagnosticPrefix = command.DiagnosticPrefix;
    int growFrames = command.GrowFrames;
    if (growFrames > 0)
    {
        // growth animation: N frames, all fitted to the adult size
        string dir = command.OutputDirectory;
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

    int batch = command.Batch;
    if (batch > 0)
    {
        string dir = command.OutputDirectory;
        Directory.CreateDirectory(dir);
        for (int i = 0; i < batch; i++)
        {
            var s = settings.Clone();
            s.Seed = FloraFactory.RandomSeed();
            Produce(s, Path.Combine(dir, $"{i:00}_{s.Type}_{initialPlan.Configuration.View}.svg"), null);
        }
        return;
    }

    Produce(settings, command.Output, command.Dxf);

    void Produce(GenerationSettings s, string svgPath, string? dxfPath)
    {
        var paths = new List<string> { svgPath };
        if (dxfPath is not null) paths.Add(dxfPath);
        if (diagnosticPrefix is not null) paths.AddRange([diagnosticPrefix + ".json", diagnosticPrefix + ".html"]);
        ExportPaths.Validate(paths.ToArray());
        var sw = Stopwatch.StartNew();
        var plan = Plan(s);
        var scene = FloraFactory.Create(plan.Configuration.Settings);
        long tGen = sw.ElapsedMilliseconds;
        var camera = Camera.For(plan.Configuration.View, azimuth);
        var options = profile == ExportProfile.Custom ? plan.Configuration.Options : plan.Configuration.EffectiveOptions;
        string? diagnosticJson = null, diagnosticHtml = null;
        Plate plate;
        if (diagnosticPrefix is not null)
        {
            var inspection = GeometryDiagnostics.Inspect(scene, camera, options);
            plate = plan.PreparePlate(inspection.Plate);
            diagnosticJson = inspection.Json;
            diagnosticHtml = inspection.Html;
        }
        else plate = plan.PreparePlate(SceneRenderer.Render(scene, camera, options));
        long tRender = sw.ElapsedMilliseconds - tGen;
        // Serialize before writing, so a rejected fixed scale does not create a partial drawing.
        string svg = SvgExporter.Export(plate, plan.Svg);
        string? dxfText = dxfPath is null ? null : DxfExporter.Export(plate, plan.IncludeDxfTitle);
        File.WriteAllText(svgPath, svg);
        if (dxfPath is not null && dxfText is not null) File.WriteAllText(dxfPath, dxfText);
        if (diagnosticPrefix is not null && diagnosticJson is not null && diagnosticHtml is not null)
        {
            File.WriteAllText(diagnosticPrefix + ".json", diagnosticJson);
            File.WriteAllText(diagnosticPrefix + ".html", diagnosticHtml);
        }
        Console.WriteLine($"{svgPath}: {scene.Title} ({s.Type}, seed \"{s.Seed}\") - {plate.Strokes.Count} strokes, " +
                          $"generate {tGen} ms, render {tRender} ms");
    }
}
