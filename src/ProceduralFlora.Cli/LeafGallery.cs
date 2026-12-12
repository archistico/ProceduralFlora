using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Cli;

/// <summary>Isolated, deterministic leaf laboratory; never changes the ordinary plant CLI path.</summary>
internal static class LeafGallery
{
    /// <summary>One specimen with its explicit geometry, maturation and camera settings.</summary>
    private sealed record Sample(string Group, string Name, LeafSpec Spec, double Maturity = 1,
        ViewKind View = ViewKind.Elevation, bool Tilted = false, DetailLevel Lod = DetailLevel.Illustrative, ComplexLeafSpec? Complex = null,
        CompoundLeafKind? Compound = null, LeafArrangement? Arrangement = null, LeafEdgeSpec? Edge = null, StemLeafKind? Stem = null);

    /// <summary>Creates a new offline SVG/DXF gallery with reproducible parameters and file hashes.</summary>
    /// <param name="directory">New destination directory; an existing directory is never overwritten.</param>
    public static void Write(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || directory == "true")
            throw new ArgumentException("--leaf-gallery requires a new output directory.");
        string root = Path.GetFullPath(directory);
        if (Directory.Exists(root) || File.Exists(root)) throw new IOException("Gallery destination already exists: " + root);
        var samples = Samples().ToArray();
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        var html = new StringBuilder("<!doctype html><html lang=\"en\"><meta charset=\"utf-8\"><title>Leaf laboratory R34B</title>" +
            "<style>body{font:16px system-ui;margin:2rem;color:#242820;background:#f6f2e8}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(230px,1fr));gap:1rem}article{border:1px solid #ccc;padding:.6rem}img{width:100%;display:block}h2{margin-top:2rem}a{color:#315d50}</style><h1>Leaf morphology — R34B</h1>" +
            "<p>Isolated C# geometric specimens, not species identifications. Same paper scale 1:2; no integration into plant generators or exact self-occlusion claim. SVG and DXF use the normal engine exporters.</p>");
        foreach (var group in samples.GroupBy(s => s.Group))
        {
            html.Append("<h2>").Append(WebUtility.HtmlEncode(group.Key)).Append("</h2><section>");
            foreach (var s in group)
            {
                string key = s.Group + "-" + s.Name;
                string svg = key + ".svg", dxf = key + ".dxf";
                var forward = s.Tilted ? new Vec3(0, .916515138991168, .4) : Vec3.UnitY;
                var across = new Vec3(1, 0, 0);
                var camera = Camera.For(s.View, s.Tilted || s.Arrangement.HasValue || s.Stem.HasValue ? 25 : 0);
                var plate = s.Edge is { } edge
                    ? LeafEdgeStudy.Project(LeafEdgeStudy.Build(edge, Vec3.Zero, forward, across, s.Maturity), camera, s.Lod, s.Name)
                    : s.Stem is { } stem
                        ? StemLeafStudy.Project(StemLeafStudy.Build(stem, Vec3.Zero, forward, across), camera, s.Lod, s.Name)
                    : s.Complex is { } complex
                    ? ComplexLeafMorphology.Project(ComplexLeafMorphology.Build(complex, Vec3.Zero, forward, across, s.Maturity), camera, s.Lod, s.Name)
                    : s.Compound is { } compound
                        ? CompoundLeafMorphology.Project(CompoundLeafMorphology.Build(compound, Vec3.Zero, forward, across, maturity: s.Maturity), camera, s.Lod, s.Name)
                        : s.Arrangement is { } arrangement
                            ? CompoundLeafMorphology.Project(CompoundLeafMorphology.Arrange(arrangement, Vec3.Zero, forward, across, s.Maturity), camera, s.Lod, s.Name)
                            : LeafMorphology.Project(LeafMorphology.Build(s.Spec, Vec3.Zero, forward, across, s.Maturity), camera, s.Lod, s.Name);
                files.Add(svg, SvgExporter.Export(plate, new SvgOptions
                {
                    FixedScaleDenominator = 2, PageWidthMm = 120, PageHeightMm = 140, MarginMm = 10,
                    AutoOrient = false, ShowScale = true, OptimizeForPlotter = false
                }));
                files.Add(dxf, DxfExporter.Export(plate, includeTitle: false));
                string label = WebUtility.HtmlEncode(s.Name + (s.Stem.HasValue || s.Edge?.Kind == LeafEdgeKind.Revolute ? " (material wireframe)" : ""));
                html.Append("<article><b>").Append(label).Append("</b><img alt=\"").Append(label)
                    .Append("\" src=\"").Append(svg).Append("\"><a href=\"").Append(svg).Append("\">SVG</a> · <a href=\"")
                    .Append(dxf).Append("\">DXF</a></article>");
            }
            html.Append("</section>");
        }
        files.Add("index.html", html.Append("</html>").ToString());
        var json = new JsonSerializerOptions { WriteIndented = true };
        json.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        files.Add("samples.json", JsonSerializer.Serialize(samples, json));
        files.Add("status.json", JsonSerializer.Serialize(new { Release = "R34B", Status = "Passed", Samples = samples.Length,
            ScaleDenominator = 2 }, json));
        ExportPaths.Validate(files.Keys.Append("MANIFEST.sha256").Select(name => Path.Combine(root, name)).ToArray());
        Directory.CreateDirectory(root);
        var utf8 = new UTF8Encoding(false);
        foreach (var (name, value) in files.Where(f => f.Key != "status.json"))
            File.WriteAllText(Path.Combine(root, name), value, utf8);
        File.WriteAllLines(Path.Combine(root, "MANIFEST.sha256"), files.Keys.OrderBy(n => n, StringComparer.Ordinal).Select(name =>
            Convert.ToHexString(SHA256.HashData(name == "status.json" ? utf8.GetBytes(files[name]) : File.ReadAllBytes(Path.Combine(root, name)))).ToLowerInvariant() + "  " + name));
        // Publish completion only after all other output and its manifest have been written.
        File.WriteAllText(Path.Combine(root, "status.json"), files["status.json"], utf8);
        Console.WriteLine($"R34B: {samples.Length} SVG/DXF specimens in {root}");
    }

    /// <summary>Independent comparison groups; width ratios are illustrative choices, not species measurements.</summary>
    private static IEnumerable<Sample> Samples()
    {
        var spec = new LeafSpec();
        foreach (var shape in Enum.GetValues<LeafShape>())
        {
            double width = shape switch
            {
                LeafShape.Subulate => .12, LeafShape.Linear => .16, LeafShape.Lanceolate => .42,
                LeafShape.Oblanceolate => .48, LeafShape.Oblong => .65, LeafShape.Spatulate => .7,
                LeafShape.Ovate or LeafShape.Obovate => .95, LeafShape.Rhomboid => .88,
                LeafShape.Deltoid => 1.1, LeafShape.Orbicular => 1.5, _ => .75
            };
            yield return new("shapes", shape.ToString(), spec with { Shape = shape, Width = width });
        }
        foreach (var margin in Enum.GetValues<LeafMargin>()) yield return new("margins", margin.ToString(), spec with { Margin = margin });
        foreach (var tip in Enum.GetValues<LeafTip>()) yield return new("tips", tip.ToString(), spec with { Tip = tip });
        foreach (var basis in Enum.GetValues<LeafBase>()) yield return new("bases", basis.ToString(), spec with { Base = basis });
        for (int i = 1; i <= 4; i++) yield return new("maturity", (25 * i).ToString("D3", System.Globalization.CultureInfo.InvariantCulture), spec, i / 4d);
        var curved = spec with { Bend = .18, Twist = .45, Margin = LeafMargin.Serrate };
        foreach (var view in new[] { ViewKind.Elevation, ViewKind.Plan, ViewKind.Axonometric })
            yield return new("views", view.ToString(), curved, View: view, Tilted: true);
        foreach (var lod in Enum.GetValues<DetailLevel>()) yield return new("lod", lod.ToString(), spec, Lod: lod);
        yield return new("geometry", "Bend", spec with { Bend = .28 }, Tilted: true);
        yield return new("geometry", "Twist", spec with { Twist = .55 }, Tilted: true);
        yield return new("geometry", "Asymmetry", spec with { Asymmetry = .22 });
        foreach (var shape in Enum.GetValues<ComplexLeafShape>())
        {
            var complex = new ComplexLeafSpec { Shape = shape, Width = shape switch
                { ComplexLeafShape.Terete => .10, ComplexLeafShape.Reniform => 1.55, ComplexLeafShape.Hastate => 1.25, _ => .95 },
                Length = shape == ComplexLeafShape.Reniform ? .80 : 1.2 };
            yield return new("complex", shape.ToString(), spec, Complex: complex);
        }
        foreach (var kind in Enum.GetValues<CompoundLeafKind>())
            yield return new("compound", kind.ToString(), spec, Compound: kind);
        foreach (var arrangement in Enum.GetValues<LeafArrangement>())
            yield return new("arrangement", arrangement.ToString(), spec,
                View: arrangement == LeafArrangement.Rosette ? ViewKind.Plan : ViewKind.Axonometric, Arrangement: arrangement);
        yield return new("complex-views", "Terete-Plan", spec, View: ViewKind.Plan,
            Complex: new ComplexLeafSpec { Shape = ComplexLeafShape.Terete, Width = .10 });
        yield return new("complex-views", "Peltate-Axonometric", spec, View: ViewKind.Axonometric, Tilted: true,
            Complex: new ComplexLeafSpec { Shape = ComplexLeafShape.Peltate });
        yield return new("complex-views", "Bipinnate-Axonometric", spec, View: ViewKind.Axonometric, Tilted: true,
            Compound: CompoundLeafKind.Bipinnate);
        yield return new("complex-growth", "Cordate-050", spec, .5, Complex: new ComplexLeafSpec());
        yield return new("complex-growth", "OddPinnate-050", spec, .5, Compound: CompoundLeafKind.OddPinnate);
        foreach (var kind in Enum.GetValues<LeafEdgeKind>())
            yield return new("special-edges", kind.ToString(), spec, Edge: new LeafEdgeSpec { Kind = kind });
        foreach (var kind in Enum.GetValues<StemLeafKind>())
            yield return new("stem-attachments", kind.ToString(), spec, View: ViewKind.Axonometric, Stem: kind);
        yield return new("special-views", "Revolute-Plan", spec, View: ViewKind.Plan,
            Edge: new LeafEdgeSpec { Kind = LeafEdgeKind.Revolute });
        yield return new("special-views", "Revolute-Axonometric", spec, View: ViewKind.Axonometric,
            Edge: new LeafEdgeSpec { Kind = LeafEdgeKind.Revolute });
        yield return new("special-views", "Perfoliate-Plan", spec, View: ViewKind.Plan, Stem: StemLeafKind.Perfoliate);

    }
}
