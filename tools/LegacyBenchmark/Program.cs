using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ProceduralFlora;
using ProceduralFlora.Cli;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

// Standalone LE01 measurement tool. The actual CLI parser, scene factory and renderer
// are reused; no instrumentation or settings are added to production assemblies.
if (args.Length != 5 || !int.TryParse(args[2], out int repetitions) || repetitions is < 1 or > 10 ||
    args[3] is not ("Elevation" or "All"))
    throw new ArgumentException("Expected: output-directory seed repetitions Elevation|All baseline-evidence.json");
string output = Path.GetFullPath(args[0]), seed = args[1];
if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Choose a new output directory.");
using var reference = JsonDocument.Parse(File.ReadAllText(args[4]));
Directory.CreateDirectory(output);
var views = args[3] == "All" ? new[] { ViewKind.Elevation, ViewKind.Plan, ViewKind.Axonometric } : new[] { ViewKind.Elevation };
var rows = new List<Sample>();
var first = new List<FirstRender>();
var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
var utf8 = new UTF8Encoding(false);
string Hash(string s) => Convert.ToHexString(SHA256.HashData(utf8.GetBytes(s)));
string FileHash(string p) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p)));
File.WriteAllText(Path.Combine(output, "run-info.json"), JsonSerializer.Serialize(new
{
    Checkpoint = "LE11C2", EngineBaseline = "R34F-E5", Seed = seed, Repetitions = repetitions,
    Views = views.Select(v => v.ToString()).ToArray(), Framework = RuntimeInformation.FrameworkDescription,
    OS = RuntimeInformation.OSDescription, Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
    ReferenceEvidenceSha256 = FileHash(args[4]), CoreSha256 = FileHash(typeof(FloraFactory).Assembly.Location),
    CliSha256 = FileHash(typeof(CliParser).Assembly.Location)
}, jsonOptions), utf8);

// This order is alternated between views; it is not a fresh-process or GUI latency measurement.
foreach (var view in views)
{
    var engines = view == ViewKind.Plan ? new[] { FoliageMassEngine.LegacyEnhanced, FoliageMassEngine.Legacy }
        : new[] { FoliageMassEngine.Legacy, FoliageMassEngine.LegacyEnhanced };
    foreach (var engine in engines)
    {
        var parsed = CliParser.Parse(["--type", "BroadleafTree", "--seed", seed, "--variant", "Round", "--view", view.ToString(),
            "--azimuth", "31", "--drawingstyle", "ArchitecturalEngraving", "--nodims", "--massengine", engine.ToString()]);
        var command = parsed.Command ?? throw new InvalidOperationException(parsed.Error);
        var plan = ExportProfiles.Resolve(command.Configuration!, command.Profile, command.Paper, command.PrintScale);
        var start = Stopwatch.GetTimestamp();
        var scene = FloraFactory.Create(plan.Configuration.Settings);
        double generationMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var camera = Camera.For(plan.Configuration.View, plan.Configuration.Azimuth);
        var original = plan.Configuration.Options;
        (string Name, RenderOptions Options)[] profiles =
        [
            ("Full", original),
            ("NoTexture", original with { TextureDensity = 0 }),
            ("NoShading", original with { Shading = false }),
            ("NoShadingNoTexture", original with { Shading = false, TextureDensity = 0 }),
            ("NoGroundShadows", original with { Shadows = false })
        ];
        // Initial full render on this particular scene; JIT may already be warm.
        start = Stopwatch.GetTimestamp();
        var initial = plan.PreparePlate(SceneRenderer.Render(scene, camera, original));
        double initialMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        string initialSvg = SvgExporter.Export(initial, plan.Svg), initialDxf = DxfExporter.Export(initial, plan.IncludeDxfTitle);
        string stem = $"{engine}-{view}";
        File.WriteAllText(Path.Combine(output, stem + ".svg"), initialSvg, utf8);
        File.WriteAllText(Path.Combine(output, stem + ".dxf"), initialDxf, utf8);
        string svgHash = Hash(initialSvg), dxfHash = Hash(initialDxf);
        bool? baselineMatch = null;
        if (engine != FoliageMassEngine.LegacyEnhanced && seed == reference.RootElement.GetProperty("seed").GetString())
        {
            var expected = reference.RootElement.GetProperty("plates").EnumerateArray().Single(x =>
                x.GetProperty("Mode").GetString()!.Equals(engine.ToString(), StringComparison.OrdinalIgnoreCase) &&
                x.GetProperty("View").GetString() == view.ToString());
            baselineMatch = string.Equals(svgHash, expected.GetProperty("SvgSha256").GetString(), StringComparison.OrdinalIgnoreCase) &&
                string.Equals(dxfHash, expected.GetProperty("DxfSha256").GetString(), StringComparison.OrdinalIgnoreCase);
        }
        first.Add(new(engine.ToString(), view.ToString(), generationMs, initialMs, initial.Strokes.Count, svgHash, dxfHash, baselineMatch));
        Save();
        for (int repeat = 0; repeat < repetitions; repeat++)
        for (int offset = 0; offset < profiles.Length; offset++)
        {
            var profile = profiles[(offset + repeat) % profiles.Length];
            start = Stopwatch.GetTimestamp();
            var plate = plan.PreparePlate(SceneRenderer.Render(scene, camera, profile.Options));
            double renderMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            start = Stopwatch.GetTimestamp();
            string svg = SvgExporter.Export(plate, plan.Svg), dxf = DxfExporter.Export(plate, plan.IncludeDxfTitle);
            double serializationMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            rows.Add(new(engine.ToString(), view.ToString(), profile.Name, repeat + 1, renderMs, serializationMs,
                plate.Strokes.Count, plate.Fills.Count, utf8.GetByteCount(svg), utf8.GetByteCount(dxf), Hash(svg), Hash(dxf)));
            Console.WriteLine(FormattableString.Invariant($"{engine} {view} {profile.Name} #{repeat + 1}: {renderMs:F2} ms, {plate.Strokes.Count} strokes"));
            Save();
        }
    }
}
var groups = rows.GroupBy(r => (r.Engine, r.View, r.Profile)).Select(g =>
{
    double[] ms = g.Select(x => x.RenderMs).OrderBy(x => x).ToArray();
    double median = (ms[(ms.Length - 1) / 2] + ms[ms.Length / 2]) / 2;
    bool stable = g.Select(x => (x.SvgSha256, x.DxfSha256)).Distinct().Count() == 1;
    if (g.Key.Profile == "Full")
    {
        var original = first.Single(f => f.Engine == g.Key.Engine && f.View == g.Key.View);
        stable &= g.All(x => x.SvgSha256 == original.SvgSha256 && x.DxfSha256 == original.DxfSha256);
    }
    return new { g.Key.Engine, g.Key.View, g.Key.Profile, Count = ms.Length, MedianMs = median, MinMs = ms[0], MaxMs = ms[^1], Stable = stable };
}).ToArray();
File.WriteAllText(Path.Combine(output, "summary.json"), JsonSerializer.Serialize(new
{
    Checkpoint = "LE11C2", EngineBaseline = "R34F-E5", Seed = seed, Repetitions = repetitions,
    Framework = RuntimeInformation.FrameworkDescription, OS = RuntimeInformation.OSDescription,
    Architecture = RuntimeInformation.ProcessArchitecture.ToString(), LogicalProcessors = Environment.ProcessorCount,
    ReferenceEvidenceSha256 = FileHash(args[4]), CoreSha256 = FileHash(typeof(FloraFactory).Assembly.Location),
    CliSha256 = FileHash(typeof(CliParser).Assembly.Location), FirstRenders = first, Groups = groups
}, jsonOptions), utf8);
Console.WriteLine($"Results: {output}");
if (groups.Any(g => !g.Stable)) { Console.Error.WriteLine("Non-deterministic export detected; inspect samples.json."); return 1; }
if (first.Any(f => f.E5ReferenceMatch == false)) Console.WriteLine("E5 Legacy reference hash mismatch: investigate before release.");
return 0;

// Save completed observations even if a later render fails. Only summary.json marks completion.
void Save() => File.WriteAllText(Path.Combine(output, "samples.json"), JsonSerializer.Serialize(new { FirstRenders = first, Samples = rows }, jsonOptions), utf8);

/// <summary>One repeated render on a reused scene; serialization timing excludes file writes and hashing.</summary>
/// <param name="Engine">Foliage engine name.</param>
/// <param name="View">Orthographic view.</param>
/// <param name="Profile">Ablation configuration.</param>
/// <param name="Repeat">One-based repeat index.</param>
/// <param name="RenderMs">Render and plate preparation milliseconds.</param>
/// <param name="SerializationMs">SVG and DXF string serialization milliseconds.</param>
/// <param name="Strokes">Vector stroke count.</param>
/// <param name="Fills">Vector fill count.</param>
/// <param name="SvgBytes">UTF-8 SVG length without BOM.</param>
/// <param name="DxfBytes">UTF-8 DXF length without BOM.</param>
/// <param name="SvgSha256">SVG SHA-256 digest.</param>
/// <param name="DxfSha256">DXF SHA-256 digest.</param>
internal sealed record Sample(string Engine, string View, string Profile, int Repeat, double RenderMs, double SerializationMs,
    int Strokes, int Fills, int SvgBytes, int DxfBytes, string SvgSha256, string DxfSha256);
/// <summary>Initial scene build and first full render, with original E5 reference parity when applicable.</summary>
/// <param name="Engine">Foliage engine name.</param>
/// <param name="View">Orthographic view.</param>
/// <param name="GenerateMs">Factory generation milliseconds.</param>
/// <param name="FirstRenderMs">First render on this scene in milliseconds; not a cold process.</param>
/// <param name="Strokes">Vector stroke count.</param>
/// <param name="SvgSha256">SVG SHA-256 digest.</param>
/// <param name="DxfSha256">DXF SHA-256 digest.</param>
/// <param name="E5ReferenceMatch">Both reference digests match; null for an unmeasured seed.</param>
internal sealed record FirstRender(string Engine, string View, double GenerateMs, double FirstRenderMs, int Strokes,
    string SvgSha256, string DxfSha256, bool? E5ReferenceMatch);
