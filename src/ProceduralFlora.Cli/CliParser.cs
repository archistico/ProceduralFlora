using System.Globalization;
using ProceduralFlora;
using ProceduralFlora.Elements;
using ProceduralFlora.Geometry;
using ProceduralFlora.Export;
using ProceduralFlora.Rendering;
using ProceduralFlora.Processing;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Cli;

/// <summary>Parsed command, including a validated plate snapshot and export policy for drawing commands.</summary>
/// <param name="Configuration">Validated configuration, null for isolated commands.</param>
/// <param name="Profile">Export profile.</param>
/// <param name="Paper">SVG paper size.</param>
/// <param name="PrintScale">Fixed denominator or null for fit.</param>
/// <param name="Batch">Number of random plates, zero for a single plate.</param>
/// <param name="GrowFrames">Number of growth frames, zero when inactive.</param>
/// <param name="Output">SVG destination.</param>
/// <param name="Dxf">Optional DXF destination.</param>
/// <param name="OutputDirectory">Batch, growth or gallery destination.</param>
/// <param name="DiagnosticPrefix">Optional diagnostic filename prefix.</param>
/// <param name="LeafGallery">Standalone leaf laboratory destination.</param>
/// <param name="Help">Whether to show usage.</param>
/// <param name="Verbose">Whether to show exception details.</param>
public sealed record CliCommand(PlateConfiguration? Configuration, ExportProfile Profile, ExportPaper Paper,
    double? PrintScale, int Batch, int GrowFrames, string Output, string? Dxf, string OutputDirectory,
    string? DiagnosticPrefix, string? LeafGallery, bool Help, bool Verbose);

/// <summary>Nonthrowing result for expected command-line input errors.</summary>
/// <param name="Command">Valid command, or null on error.</param>
/// <param name="Error">Human-readable error, or null on success.</param>
/// <param name="Exception">Original exception for verbose diagnostics.</param>
public sealed record CliParseResult(CliCommand? Command, string? Error, Exception? Exception)
{
    /// <summary>True when the command is valid.</summary>
    public bool Success => Command is not null;
}

/// <summary>Parses and validates CLI arguments without generating geometry or writing files.</summary>
public static class CliParser
{
    private static readonly HashSet<string> Flags = new(StringComparer.OrdinalIgnoreCase)
    { "help", "verbose", "nodims", "localdepth", "harmonicbranches", "smoothjunctions", "developingorgans",
      "leafless", "flowers", "noshadows", "noshading", "figure", "fills", "stacked" };
    private static readonly HashSet<string> Values = new(StringComparer.OrdinalIgnoreCase)
    { "type", "seed", "view", "growth", "stages", "azimuth", "variant", "shape", "cleartrunk", "crownwidth",
      "wood", "foliage", "masssize", "irregularity", "branches", "architecture", "massengine", "height", "leaf", "roughness",
      "planstyle", "lod", "drawingstyle", "outline", "lost", "companions", "season", "fillthreshold", "hatch",
      "light", "profile", "paper", "scale", "out", "dxf", "diagnostics", "leaf-gallery", "batch", "outdir", "growframes" };

    /// <summary>Parses invariant finite decimal numbers; a single comma without a dot is a decimal separator.</summary>
    /// <param name="value">Numeric argument without grouping separators.</param>
    /// <returns>Parsed finite value.</returns>
    public static double ParseNumber(string value)
    {
        if (value.Count(c => c == ',') == 1 && !value.Contains('.')) value = value.Replace(',', '.');
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double result) || !double.IsFinite(result))
            throw new ArgumentException($"Invalid number '{value}'. Expected a finite decimal number without grouping separators.");
        return result;
    }

    /// <summary>Returns a command or a readable error, without throwing for expected invalid input.</summary>
    /// <param name="args">CLI arguments excluding executable name.</param>
    /// <returns>Validated command or error details.</returns>
    public static CliParseResult Parse(IReadOnlyList<string> args)
    {
        try { return new(ParseCore(args), null, null); }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException)
        { return new(null, ex.Message, ex); }
    }

    private static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
        for (int j = 1; j <= b.Length; j++)
        {
            d[i,j] = Math.Min(Math.Min(d[i-1,j]+1, d[i,j-1]+1), d[i-1,j-1]+(a[i-1]==b[j-1]?0:1));
            if (i > 1 && j > 1 && a[i-1] == b[j-2] && a[i-2] == b[j-1])
                d[i,j] = Math.Min(d[i,j], d[i-2,j-2]+1);
        }
        return d[a.Length,b.Length];
    }

    private static CliCommand ParseCore(IReadOnlyList<string> args)
    {
        var opts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal)) throw new ArgumentException($"Unexpected argument '{arg}'.");
            string key = arg[2..];
            if (!Flags.Contains(key) && !Values.Contains(key))
            {
                var closest = Flags.Concat(Values).Select(k => (Key:k, Distance:Distance(key.ToLowerInvariant(), k)))
                    .OrderBy(x => x.Distance).ThenBy(x => x.Key, StringComparer.Ordinal).First();
                throw new ArgumentException($"Unknown option --{key}." + (closest.Distance <= 2 ? $" Did you mean --{closest.Key}?" : ""));
            }
            if (Flags.Contains(key)) { opts[key] = "true"; continue; }
            if (i + 1 >= args.Count || args[i+1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"--{key} requires a value.");
            opts[key] = args[++i];
        }
        if (opts.TryGetValue("massengine", out string? retired) && retired.Equals("Catalog", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Catalog engine removed in LE08; use Legacy or LegacyEnhanced");
        bool verbose = opts.ContainsKey("verbose");
        if (opts.ContainsKey("help")) return new(null, default, default, null, 0, 0, "", null, "", null, null, true, verbose);
        if (opts.TryGetValue("leaf-gallery", out var gallery))
        {
            if (string.IsNullOrWhiteSpace(gallery) || gallery == "true") throw new ArgumentException("--leaf-gallery requires a new output directory.");
            if (opts.Keys.Any(k => !k.Equals("leaf-gallery", StringComparison.OrdinalIgnoreCase) && !k.Equals("verbose", StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("--leaf-gallery is a standalone command.");
            return new(null, default, default, null, 0, 0, "", null, "", null, gallery, false, verbose);
        }
        string Get(string k, string def) => opts.TryGetValue(k, out var v) ? v : def;
        double GetD(string k, double def)
        {
            if (!opts.TryGetValue(k, out var v)) return def;
            try { return ParseNumber(v); } catch (ArgumentException ex) { throw new ArgumentException($"--{k}: {ex.Message}", ex); }
        }
        int GetI(string k, int def)
        {
            if (!opts.TryGetValue(k, out var v)) return def;
            if (!int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
                throw new ArgumentException($"--{k} requires an integer.");
            return n;
        }
        T GetEnum<T>(string k, string def) where T : struct, Enum
        {
            string v = Get(k, def);
            if (!Enum.TryParse<T>(v, true, out var result) || !Enum.IsDefined(result) || v.Contains(','))
                throw new ArgumentException($"Invalid --{k} '{v}'. Valid values: {string.Join(", ", Enum.GetNames<T>())}.");
            return result;
        }
        var type = GetEnum<ElementType>("type", "BroadleafTree");
        var variants = FloraFactory.VariantsOf(type);
        var variantText = Get("variant", Get("shape", "Auto"));
        if (!Enum.TryParse<Variant>(variantText, true, out var variant) || variantText.Contains(',') || !variants.Contains(variant))
            throw new ArgumentException($"Invalid Variant '{variantText}' for {type}. Valid values: {string.Join(", ", variants)}.");
        var settings = new GenerationSettings
        {
            Type = type,
            Seed = Get("seed", FloraFactory.RandomSeed()),
            Variant = variant,
            ClearTrunk = GetD("cleartrunk", 0.5),
            CrownWidth = GetD("crownwidth", 0.5),
            WoodThickness = GetD("wood", 0.5),
            Foliage = GetD("foliage", 0.5),
            MassSize = GetD("masssize", 0.5),
            BranchDensity = GetD("branches", 0.5),
            HarmonicBranches = opts.ContainsKey("harmonicbranches"),
            SmoothJunctions = opts.ContainsKey("smoothjunctions"),
            DevelopingOrgans = opts.ContainsKey("developingorgans"),
            Architecture = GetEnum<BranchArchitecture>("architecture", "Colonization"),
            MassEngine = GetEnum<FoliageMassEngine>("massengine", "Legacy"),
            HeightScale = GetD("height", 1),
            LeafSizeScale = GetD("leaf", 1),
            Roughness = GetD("roughness", 0.5),
            Leafless = opts.ContainsKey("leafless"),
            Flowers = opts.ContainsKey("flowers"),
            Companions = GetI("companions", 7),
            Irregularity = GetD("irregularity", 0.5),
        };
        var view = GetEnum<ViewKind>("view", "Elevation");
        var render = new RenderOptions
        {
            Shadows = !opts.ContainsKey("noshadows"),
            Shading = !opts.ContainsKey("noshading"),
            Leafless = settings.Leafless,
            LostEdges = GetD("lost", 0.5),
            OutlineStyle = GetEnum<OutlineStyle>("outline", "ContinuousSilhouette"),
            DrawingStyle = GetEnum<DrawingStyle>("drawingstyle", "BotanicalDetailed"),
            PlanStyle = GetEnum<PlanStyle>("planstyle", "Inherit"),
            DetailLevel = GetEnum<DetailLevel>("lod", "Illustrative"),
            LocalSurfaceDepth = opts.ContainsKey("localdepth"),
            Dimensions = !opts.ContainsKey("nodims"),
            ShowScaleFigure = opts.ContainsKey("figure"),
            Growth = GetD("growth", 1),
            Season = GetEnum<Season>("season", "Summer"),
            SeriesStages = GetI("stages", 5),
            ShadowFills = opts.ContainsKey("fills"),
            FillThreshold = GetD("fillthreshold", 0.84),
            Hatch = GetEnum<HatchStyle>("hatch", "Dashed"),
            Lighting = GetEnum<LightMode>("light", "Drafting"),
            Layout = opts.ContainsKey("stacked") ? SheetLayout.Stacked : SheetLayout.SideBySide,
        };
        double azimuth = GetD("azimuth", 0) % 360;
        if (azimuth < 0) azimuth += 360;
        var profile = GetEnum<ExportProfile>("profile", "Custom");
        var paper = GetEnum<ExportPaper>("paper", "Default");
        double? printScale = Get("scale", "fit").Equals("fit", StringComparison.OrdinalIgnoreCase) ? null : GetD("scale", 0);
        var configuration = new PlateConfiguration(settings, view, azimuth, render);
        PlateHistoryStore.Validate(configuration);
        if (printScale is <= 0) throw new ArgumentException("--scale must be positive or fit.");
        _ = ExportProfiles.Resolve(configuration, profile, paper, printScale);
        string? diagnosticPrefix = opts.GetValueOrDefault("diagnostics");
        if (diagnosticPrefix is not null)
        {
            if (string.IsNullOrWhiteSpace(diagnosticPrefix) || diagnosticPrefix == "true")
                throw new ArgumentException("--diagnostics requires a file prefix.");
            if (profile != ExportProfile.Custom || view is not (ViewKind.Elevation or ViewKind.Plan or ViewKind.Axonometric) ||
                opts.ContainsKey("batch") || opts.ContainsKey("growframes"))
                throw new ArgumentException("Diagnostics require a single view, Custom profile, and no batch or growth animation.");
        }
        int batch = GetI("batch", 0), growFrames = GetI("growframes", 0);
        if (batch < 0 || growFrames < 0) throw new ArgumentException("--batch and --growframes must be nonnegative integers.");
        if (growFrames > 0 && profile == ExportProfile.ArchitecturalPlate)
            throw new ArgumentException("ArchitecturalPlate is a two-view sheet, not a growth animation profile.");
        return new(configuration, profile, paper, printScale, batch, growFrames, Get("out", "flora.svg"),
            opts.GetValueOrDefault("dxf"), Get("outdir", growFrames > 0 ? "growth" : "plates"), diagnosticPrefix, null, false, verbose);
    }
}
