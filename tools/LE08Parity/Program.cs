using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ProceduralFlora;
using ProceduralFlora.Cli;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;

if (args.Length != 2 || args[0] != "VerifyR1")
    throw new ArgumentException("Usage: VerifyR1 <project root> (capture is disabled in this release)");
ParityMatrix.Run(args[1], false, true);

/// <summary>Immutable LE07 vector reference and persisted configuration comparison.</summary>
public static class ParityMatrix
{
    private const string OriginalReference = "e683da62a53e9ca39d728768afe31e0c5fba7aceb18cf0467a7069a2296a8a1d";
    private const string StabilizedManifest = "b11691c107d95f21547c8d6287521fc00596d71d0cd50f13dbdfbcf3905166ca";
    private static readonly UTF8Encoding Utf8 = new(false);
    private static readonly string[] Types = ["BroadleafTree", "ConiferTree", "PineTree", "CypressTree", "PalmTree", "RoundedShrub", "SpreadingShrub", "FloweringShrub", "GrassTuft", "Boulder", "Pebble", "StratifiedRock", "RockCluster", "Composition", "Fern", "FloweringHerb", "Agave", "Cactus"];
    private static readonly string[] Views = ["Elevation", "Plan", "Axonometric", "Sheet", "GrowthSeries"];
    private static readonly string[] Seeds = ["Quercolia ventosa", "Acer rubrum", "Betula pendula", "Fagus sylvatica", "Fraxinus excelsior", "Carpinus betulus", "Tilia cordata", "Ulmus minor", "Platanus orientalis", "Quercus robur", "Salix alba", "Populus nigra"];
    private static readonly string[] CompositionSeeds = ["composition-0", "composition-1", "composition-2", "composition-3", "composition-7"];
    private static readonly string[] Engines = ["Legacy", "LegacyEnhanced"];
    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static string FileHash(string path) => Hash(File.ReadAllBytes(path));
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
    private static IEnumerable<(string Id, string[] Args)> Cases()
    {
        foreach (string type in Types)
        foreach (string view in Views)
            yield return ($"a/{type}/{view}", ["--type", type, "--view", view, "--seed", "sweep1"]);
        foreach (string engine in Engines)
        for (int i = 0; i < Seeds.Length; i++)
        foreach (string variant in new[] { "Round", "Oval", "Columnar", "Spreading", "Irregular" })
        foreach (string view in Views.Take(3))
        foreach (string style in new[] { "BotanicalDetailed", "ArchitecturalEngraving" })
        foreach (string irr in new[] { "0", "0.5", "1" })
            yield return ($"b/{engine}/{i+1:D2}/{variant}/{view}/{style}/{irr}", ["--type", "BroadleafTree", "--massengine", engine, "--seed", Seeds[i], "--variant", variant, "--view", view, "--drawingstyle", style, "--irregularity", irr, "--azimuth", "31"]);
        for (int i = 0; i < CompositionSeeds.Length; i++)
        foreach (string view in new[] { "Elevation", "Plan", "Sheet" })
            yield return ($"c/{i+1:D2}/{view}", ["--type", "Composition", "--massengine", "LegacyEnhanced", "--seed", CompositionSeeds[i], "--view", view, "--azimuth", "31"]);
    }
    /// <summary>Compares the stabilized Windows reference without writing any reference file.</summary>
    /// <param name="root">Project root containing tests/reference.</param>
    /// <param name="capture">Must be false; capture is disabled in the removal candidate.</param>
    /// <param name="stabilized">Must be true; verify the separate LE07-R1 reference.</param>
    public static void Run(string root, bool capture, bool stabilized = false)
    {
        Require(!capture && stabilized, "This removal candidate may only verify the previously captured LE07-R1 references.");
        string? pinnedReference = Environment.GetEnvironmentVariable("PROCEDURALFLORA_R1_REFERENCE_SHA256");
        Require(pinnedReference is not null && pinnedReference.Length == 64 && pinnedReference.All(Uri.IsHexDigit), "Supply the independently recorded LE07-R1 reference SHA-256.");
        Require(OperatingSystem.IsWindows(), "Reference parity requires the original Windows platform.");
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        root = Path.GetFullPath(root);
        string reference = Path.Combine(root, "tests", "reference");
        string target = stabilized ? Path.Combine(reference, "le07-r1") : reference;
        string hashes = Path.Combine(target, "le08-parity.sha256");
        Require(File.Exists(hashes) && string.Equals(FileHash(hashes), pinnedReference, StringComparison.OrdinalIgnoreCase), "LE07-R1 reference missing or differs from the independent pin; never recapture here.");
        string fixtures = Path.Combine(reference, "le08-fixtures");
        string metadata = Path.Combine(target, "le08-parity-environment.json");
        string originalHashes = Path.Combine(reference, "le08-parity.sha256");
        string originalMetadata = Path.Combine(reference, "le08-parity-environment.json");
        var cases = Cases().ToArray();
        Require(cases.Length == 2265 && cases.Select(c=>c.Id).Distinct().Count() == 2265, "Incorrect fixed parity matrix.");
        Require(Enum.GetNames<ElementType>().Order().SequenceEqual(Types.Order()), "Element types changed.");
        var required = cases.SelectMany(c=>new[]{c.Id+".svg",c.Id+".dxf"}).Order(StringComparer.Ordinal).ToArray();
        SortedDictionary<string,string>? original = null;
        if (stabilized || !capture)
        {
            Require(File.Exists(originalHashes) && Directory.Exists(fixtures) && File.Exists(originalMetadata), "Import the original LE07 reference and fixtures first.");
            Require(FileHash(originalHashes)==OriginalReference,"Original LE07 reference does not match the recorded capture. Never rebaseline.");
            original = ReadReference(originalHashes, originalMetadata, required);
            using var m = JsonDocument.Parse(File.ReadAllBytes(originalMetadata));
            Require(m.RootElement.GetProperty("FixtureManifestSha256").GetString()==FileHash(Path.Combine(fixtures,"fixtures.json")),"Original fixture manifest changed.");
            VerifyFixtures(fixtures);
        }
        var expected = ReadReference(hashes, metadata, required);
        using (var m = JsonDocument.Parse(File.ReadAllBytes(metadata)))
        {
            Require(m.RootElement.GetProperty("OriginalReferenceSha256").GetString()==OriginalReference,"R1 reference lineage mismatch.");
            Require(m.RootElement.GetProperty("SourceManifestSha256").GetString()==StabilizedManifest,"R1 source lineage mismatch.");
            var delta = CompareStabilized(original!, expected);
            string deltaPath=Path.Combine(target,"delta-from-le07.txt");
            Require(m.RootElement.GetProperty("DeltaSha256").GetString()==FileHash(deltaPath),"R1 delta report integrity mismatch.");
            Require(File.ReadAllLines(deltaPath).SequenceEqual(delta),"R1 delta report differs from the original reference.");
        }
        var actual = new SortedDictionary<string,string>(StringComparer.Ordinal);
        var mismatches = new List<string>();
        int done = 0;
        // Invoke the actual CLI entry point in-process. This executes Program.cs, including its
        // parser, render/export path and UTF-8 file writes, without a new runtime per plate.
        var entry=typeof(CliParser).Assembly.EntryPoint ?? throw new InvalidOperationException("CLI entry point unavailable.");
        string temp=Path.Combine(Path.GetTempPath(),"flora-le08-parity-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            string svg=Path.Combine(temp,"plate.svg"),dxf=Path.Combine(temp,"plate.dxf");
            foreach(var c in cases)
            {
                if(c.Id.StartsWith("a/",StringComparison.Ordinal))
                {
                    var parsed=CliParser.Parse(c.Args);
                    Require(parsed.Command?.Configuration?.Settings.MassEngine==FoliageMassEngine.Legacy,"Default engine changed.");
                }
                File.Delete(svg); File.Delete(dxf);
                var cliArgs=c.Args.Concat(new[]{"--out",svg,"--dxf",dxf}).ToArray();
                var previous=Console.Out;
                object? result;
                try { Console.SetOut(TextWriter.Null); result=entry.Invoke(null,new object[]{cliArgs}); }
                finally { Console.SetOut(previous); }
                Require(result is int code && code==0,"CLI failed: "+c.Id);
                Check(c.Id+".svg",FileHash(svg));
                Check(c.Id+".dxf",FileHash(dxf));
                if(++done%25==0 || done==cases.Length) Console.WriteLine($"Plates {done}/{cases.Length}; mismatches {mismatches.Count}");
            }
        }
        finally { Directory.Delete(temp,true); }
        void Check(string id,string hash)
        {
            actual.Add(id,hash);
            if (!capture && expected[id] != hash) mismatches.Add($"{id}: expected {expected[id]}, actual {hash}");
        }
        Require(actual.Count == 4530,"Missing vector hashes.");
        if (mismatches.Count > 0) throw new InvalidDataException($"Parity failed: {mismatches.Count}/4530 mismatches\n"+string.Join('\n',mismatches));
        using (var m=JsonDocument.Parse(File.ReadAllBytes(metadata)))
            Require(m.RootElement.GetProperty("FixtureManifestSha256").GetString()==FileHash(Path.Combine(fixtures,"fixtures.json")),"Fixture manifest changed.");
        VerifyFixtures(fixtures);
        if (stabilized || !capture)
            Require(FileHash(originalHashes)==OriginalReference,"Original LE07 reference changed during execution.");
        Require(string.Equals(FileHash(hashes), pinnedReference, StringComparison.OrdinalIgnoreCase), "LE07-R1 reference changed during verification.");
        Console.WriteLine($"Matched 4530/4530 vector hashes; 6/6 fixture files verified. Reference SHA-256: {FileHash(hashes)}");
    }

    // The full reference is always read from disk; malformed or incomplete references are rejected.
    private static SortedDictionary<string,string> ReadReference(string hashes, string metadata, string[] required)
    {
        using var meta=JsonDocument.Parse(File.ReadAllBytes(metadata));
        var m=meta.RootElement;
        Require(m.GetProperty("ReferenceSha256").GetString()==FileHash(hashes),"Reference file integrity mismatch.");
        Require(m.GetProperty("Framework").GetString()==RuntimeInformation.FrameworkDescription && m.GetProperty("OS").GetString()==RuntimeInformation.OSDescription && m.GetProperty("Architecture").GetString()==RuntimeInformation.ProcessArchitecture.ToString(),"Different reference runtime/platform; do not rebaseline.");
        var result=new SortedDictionary<string,string>(StringComparer.Ordinal);
        foreach(string line in File.ReadLines(hashes))
        {
            Require(line.Length>66 && line.Substring(64,2)=="  " && line[..64].All(Uri.IsHexDigit),"Malformed hash record.");
            result.Add(line[66..],line[..64]);
        }
        Require(result.Keys.SequenceEqual(required),"Reference coverage differs from fixed matrix.");
        return result;
    }

    // Only nonzero-irregularity Enhanced broadleaf plates and Enhanced compositions can change.
    private static string[] CompareStabilized(SortedDictionary<string,string> original, SortedDictionary<string,string> candidate)
    {
        Require(original.Keys.SequenceEqual(candidate.Keys),"R1 matrix differs from the original matrix.");
        int protectedCount=0;
        var delta=new List<string>();
        foreach(var pair in original)
        {
            bool eligible=pair.Key.StartsWith("c/",StringComparison.Ordinal) ||
                (pair.Key.StartsWith("b/LegacyEnhanced/",StringComparison.Ordinal) &&
                 (pair.Key.EndsWith("/0.5.svg",StringComparison.Ordinal) || pair.Key.EndsWith("/0.5.dxf",StringComparison.Ordinal) ||
                  pair.Key.EndsWith("/1.svg",StringComparison.Ordinal) || pair.Key.EndsWith("/1.dxf",StringComparison.Ordinal)));
            string next=candidate[pair.Key];
            if (!eligible)
            {
                protectedCount++;
                Require(next==pair.Value,"Unexpected R1 behavioral change: "+pair.Key);
            }
            else if(next!=pair.Value) delta.Add($"{pair.Key}  {pair.Value}  {next}");
        }
        Require(protectedCount==3060,"Incorrect R1 protected coverage.");
        return delta.ToArray();
    }

    private sealed record Fixture(string File,string Engine,string Sha256,string OriginalConfigSha256,string FallbackConfigSha256,Guid? PresetId,string? PresetName,bool? Favorite);
    private static string ConfigHash(PlateConfiguration cfg) => Hash(JsonSerializer.SerializeToUtf8Bytes(cfg));
    private static (PlateConfiguration Config,Guid? Id,string? Name,bool? Favorite) ReadConfig(string path,string kind, Action<string> warning)
    {
        if(kind=="preset")
        {
            var p=PresetLibraryStore.Read(path, warning).Single();
            return (p.Configuration,p.Id,p.Name,p.Favorite);
        }
        return (PlateHistoryStore.Read(path, warning).Single(),null,null,null);
    }
    private static void VerifyFixtures(string dir)
    {
        var fixtures=JsonSerializer.Deserialize<Fixture[]>(File.ReadAllBytes(Path.Combine(dir,"fixtures.json"))) ?? throw new InvalidDataException("Invalid fixtures.");
        var required=new[]{"Legacy","LegacyEnhanced","Catalog"}.SelectMany(e=>new[]{e+"-preset.json",e+"-history.json"}).Order(StringComparer.Ordinal);
        Require(fixtures.Length==6 && fixtures.Select(f=>f.File).Order(StringComparer.Ordinal).SequenceEqual(required),"Incomplete fixtures.");
        bool oldAvailable=Enum.GetNames<FoliageMassEngine>().Contains("Catalog",StringComparer.Ordinal);
        foreach(var f in fixtures)
        {
            string path=Path.Combine(dir,f.File);
            Require(FileHash(path)==f.Sha256,"Fixture changed: "+f.File);
            var warnings = new List<string>();
            var cfg=ReadConfig(path,f.File.EndsWith("-preset.json",StringComparison.Ordinal)?"preset":"history", warnings.Add);
            Require(warnings.Count==(f.Engine=="Catalog"?1:0),"Missing or unexpected compatibility warning: "+f.File);
            string expected=f.Engine=="Catalog"&&!oldAvailable?f.FallbackConfigSha256:f.OriginalConfigSha256;
            Require(ConfigHash(cfg.Config)==expected,"Persistence mismatch: "+f.File);
            Require(cfg.Id==f.PresetId && cfg.Name==f.PresetName && cfg.Favorite==f.Favorite,"Preset metadata mismatch: "+f.File);
            Require(FileHash(path)==f.Sha256,"Read changed file: "+f.File);
        }
    }
}
