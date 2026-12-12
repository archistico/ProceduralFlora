using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ProceduralFlora;
using ProceduralFlora.Cli;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

// Real renderer review, not a geometry-only lab. Fixed, declared specimens prevent cherry-picking.
if (args.Length != 3 || args[1] is not ("All" or "Elevation"))
    throw new ArgumentException("Expected: output-directory All|Elevation manifest-path");
var output = Path.GetFullPath(args[0]);
if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Choose a new output directory.");
Directory.CreateDirectory(output);
var seeds = new[] { "Quercolia ventosa", "Acer rubrum", "Betula pendula", "Fagus sylvatica", "Fraxinus excelsior",
    "Carpinus betulus", "Tilia cordata", "Ulmus minor", "Platanus orientalis", "Quercus robur", "Salix alba", "Populus nigra" };
// Seed text is only a deterministic input, not a claim that the drawing depicts the named species.
var variants = new[] { Variant.Round, Variant.Oval, Variant.Spreading, Variant.Irregular };
var irregularities = new[] { .3, .5, .8 };
var views = args[1] == "All" ? new[] { ViewKind.Elevation, ViewKind.Plan, ViewKind.Axonometric } : new[] { ViewKind.Elevation };
var engines = new[] { FoliageMassEngine.Legacy, FoliageMassEngine.LegacyEnhanced };
var utf8 = new UTF8Encoding(false);
var json = new JsonSerializerOptions { WriteIndented = true };
var rows = new List<MatrixRow>();
string FileHash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
void WriteJson(string name, object value) => File.WriteAllText(Path.Combine(output, name), JsonSerializer.Serialize(value, json), utf8);
string F(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
string E(string value) => WebUtility.HtmlEncode(value);
string Group(Variant variant, double irr, ViewKind view) => $"{variant}-{F(irr)}-{view}";
int expected = seeds.Length * variants.Length * irregularities.Length * views.Length * engines.Length;
WriteJson("review-version.json", new
{
    Release = "LE11C2", ManifestSha256 = FileHash(args[2]), CoreSha256 = FileHash(typeof(FloraFactory).Assembly.Location),
    CliSha256 = FileHash(typeof(CliParser).Assembly.Location), ToolSha256 = FileHash(typeof(MatrixRow).Assembly.Location),
    Framework = RuntimeInformation.FrameworkDescription, OS = RuntimeInformation.OSDescription,
    Seeds = seeds, Variants = variants.Select(v => v.ToString()), Irregularities = irregularities,
    Views = views.Select(v => v.ToString()), Engines = engines.Select(e => e.ToString()), ExpectedPlates = expected,
    Azimuth = 31, DrawingStyle = "ArchitecturalEngraving", ScalePolicy = "Fixed shared SVG scale per pair; render-time tone scale remains renderer-selected."
});
// Build each scene once and reuse across cameras. Measure real render, excluding serialization and I/O.
foreach (var variant in variants)
foreach (double irr in irregularities)
for (int si = 0; si < seeds.Length; si++)
{
    string seed = seeds[si];
    var plans = new ExportPlan[2]; var scenes = new FloraScene[2]; var generationMs = new double[2];
    var familyCounts = new (int O, int I, int T, int L, int Delta)[2];
    for (int ei = 0; ei < engines.Length; ei++)
    {
        var parsed = CliParser.Parse(["--type", "BroadleafTree", "--seed", seed, "--variant", variant.ToString(),
            "--irregularity", F(irr), "--view", "Elevation", "--azimuth", "31", "--drawingstyle", "ArchitecturalEngraving",
            "--nodims", "--massengine", engines[ei].ToString()]);
        var command = parsed.Command ?? throw new InvalidOperationException(parsed.Error);
        var plan = ExportProfiles.Resolve(command.Configuration!, command.Profile, command.Paper, command.PrintScale);
        plans[ei] = plan;
        long start = Stopwatch.GetTimestamp();
        scenes[ei] = FloraFactory.Create(plan.Configuration.Settings);
        generationMs[ei] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var families = ((ColonizationPlant)scenes[ei].Elements.Single()).GetEnhancedMassFamilies();
        familyCounts[ei] = (families.Count(f => f == "O"), families.Count(f => f == "I"), families.Count(f => f == "T"), families.Count(f => f == "L"), families.Count(f => f == "Delta"));
        if (ei == 1 && (families.Count == 0 || families.Any(f => f is not ("O" or "I" or "T" or "L" or "Delta")) || families.Count(f => f != "O") != FoliageMassPolicy.RareFormQuota(families.Count, irr)))
            throw new InvalidOperationException($"Family quota mismatch: {variant}/{F(irr)}/{seed}");
    }
    foreach (var view in views)
    {
        var plates = new Plate[2]; var renderMs = new double[2];
        // Rotate order to avoid giving the same engine all first-run costs.
        for (int order = 0; order < 2; order++)
        {
            int ei = (order + si) % 2;
            var camera = Camera.For(view, 31);
            long start = Stopwatch.GetTimestamp();
            plates[ei] = plans[ei].PreparePlate(SceneRenderer.Render(scenes[ei], camera, plans[ei].Configuration.Options));
            renderMs[ei] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        // One orientation and denominator per pair. Fixed-scale serialization cannot crop a specimen.
        var svgOptions = plans[0].Svg with { AutoOrient = false, ShowScale = true,
            PageWidthMm = view == ViewKind.Elevation ? 210 : 297, PageHeightMm = view == ViewKind.Elevation ? 297 : 210 };
        double denominator = Math.Max(1, Math.Ceiling(plates.Max(p => SvgExporter.MinimumScaleDenominator(p, svgOptions))));
        string group = Group(variant, irr, view);
        Directory.CreateDirectory(Path.Combine(output, group));
        for (int ei = 0; ei < engines.Length; ei++)
        {
            string relative = $"{group}/{si + 1:D2}-{engines[ei]}.svg";
            string path = Path.Combine(output, relative);
            string svg = SvgExporter.Export(plates[ei], svgOptions with { FixedScaleDenominator = denominator });
            File.WriteAllText(path, svg, utf8);
            var counts = familyCounts[ei];
            rows.Add(new(seed, variant.ToString(), irr, view.ToString(), engines[ei].ToString(), relative,
                generationMs[ei], renderMs[ei], plates[ei].Strokes.Count, denominator,
                ei == 0 ? null : counts.O, ei == 0 ? null : counts.I, ei == 0 ? null : counts.T, ei == 0 ? null : counts.L, ei == 0 ? null : counts.Delta,
                new FileInfo(path).Length, FileHash(path)));
        }
        Console.WriteLine($"{group} {si + 1}/{seeds.Length}: Legacy {F(renderMs[0])} ms / Enhanced {F(renderMs[1])} ms");
        WriteJson("samples.json", rows);
    }
}
if (rows.Count != expected) throw new InvalidOperationException($"Expected {expected} plates, found {rows.Count}.");
const string style = "<!doctype html><meta charset='utf-8'><style>body{font:15px system-ui;margin:1.5rem;color:#222}table{border-collapse:collapse;width:100%;max-width:1250px}th,td{border-bottom:1px solid #ccc;padding:10px;vertical-align:top}img{width:100%;height:auto;max-width:460px}td{width:40%}td:first-child{width:20%}a{color:#245b8a}</style>";
var index = new StringBuilder(style + "<h1>LE11C2 — Wide visual comparison</h1><p>12 fixed seeds; O/I/T/L/Delta counts refer to Enhanced adult masses. Matched SVG export scale per pair. In-process timings, not a repeated benchmark. Seed text is not a botanical identification.</p><ul>");
foreach (var variant in variants)
foreach (double irr in irregularities)
foreach (var view in views)
{
    string group = Group(variant, irr, view);
    var html = new StringBuilder(style + $"<h1>{E(group)}</h1><p><a href='index.html'>All groups</a></p><table><tr><th>Specimen</th><th>Legacy</th><th>Enhanced</th></tr>");
    foreach (string seed in seeds)
    {
        var pair = rows.Where(r => r.Variant == variant.ToString() && r.Irregularity == irr && r.View == view.ToString() && r.Seed == seed).ToArray();
        if (pair.Length != 2 || pair[0].ScaleDenominator != pair[1].ScaleDenominator) throw new InvalidOperationException("Invalid pair.");
        html.Append($"<tr><td>{E(seed)}<br>1:{F(pair[0].ScaleDenominator)}</td>");
        foreach (var row in pair)
            html.Append($"<td><a href='{E(row.File)}'><img loading='lazy' src='{E(row.File)}' alt='{E(row.Engine)}'></a><br>{F(row.RenderMs)} ms · {row.Strokes} strokes" +
                (row.O.HasValue ? $"<br>O {row.O} · I {row.I} · T {row.T} · L {row.L} · Δ {row.Delta}" : "") + "</td>");
        html.Append("</tr>");
    }
    html.Append("</table>");
    File.WriteAllText(Path.Combine(output, group + ".html"), html.ToString(), utf8);
    index.Append($"<li><a href='{E(group)}.html'>{E(group)}</a></li>");
}
index.Append("</ul><p><a href='samples.json'>Raw measurements and SVG hashes</a></p>");
File.WriteAllText(Path.Combine(output, "index.html"), index.ToString(), utf8);
WriteJson("completion.json", new { Release = "LE11C2", Expected = expected, Produced = rows.Count, Status = "Complete" });
Console.WriteLine($"Review complete: {rows.Count}/{expected} plates, {output}");

// Internal record serialized as the review evidence. Legacy counts are intentionally null.
internal sealed record MatrixRow(string Seed, string Variant, double Irregularity, string View, string Engine,
    string File, double GenerateMs, double RenderMs, int Strokes, double ScaleDenominator,
    int? O, int? I, int? T, int? L, int? Delta, long SvgBytes, string SvgSha256);
