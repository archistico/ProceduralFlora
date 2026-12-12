using ProceduralFlora.Processing;
using ProceduralFlora.Elements;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Naming;
using ProceduralFlora.Scene;

namespace ProceduralFlora;

/// <summary>Scene families supported by the procedural factory and desktop selector.</summary>
public enum ElementType
{
    /// <summary>Branching tree with clusters of broadleaf foliage.</summary>
    BroadleafTree,
    /// <summary>Conifer with foliage arranged in branch tiers.</summary>
    ConiferTree,
    /// <summary>Pine with distinct masses of needles.</summary>
    PineTree,
    /// <summary>Cypress with a narrow upright crown.</summary>
    CypressTree,
    /// <summary>Palm with a crown of fronds.</summary>
    PalmTree,
    /// <summary>Multi-stem shrub with a compact crown.</summary>
    RoundedShrub,
    /// <summary>Low shrub with outward-growing stems.</summary>
    SpreadingShrub,
    /// <summary>Woody shrub with flowers distributed across the foliage.</summary>
    FloweringShrub,
    /// <summary>Clump of individual grass blades.</summary>
    GrassTuft,
    /// <summary>Single rough rock.</summary>
    Boulder,
    /// <summary>Small rounded stone.</summary>
    Pebble,
    /// <summary>Rock with visible strata.</summary>
    StratifiedRock,
    /// <summary>Group of stones rendered together.</summary>
    RockCluster,
    /// <summary>Scene containing several generated elements.</summary>
    Composition,
    /// <summary>Individual pinnules on arching or upright fronds.</summary>
    Fern,
    /// <summary>Flowering stems with individually generated petals.</summary>
    FloweringHerb,
    /// <summary>Radial rosette of tapered succulent leaves.</summary>
    Agave,
    /// <summary>Columnar or branching paddle-shaped succulent.</summary>
    Cactus,
}

/// <summary>
/// Form of a species. The first nine are the variations of the STANDARD page (broadleaf Round, Oval, Columnar;
/// conifer Conical, Spire, Tiered; palm Coconut, Date, Fan); subsequent values include extra broadleaf crowns and individual-organ botanical forms.
/// </summary>
public enum Variant
{
    /// <summary>Lets the seed choose a form for the selected element.</summary>
    Auto,
    /// <summary>Rounded crown with a broad middle.</summary>
    Round,
    /// <summary>Elongated crown with rounded ends.</summary>
    Oval,
    /// <summary>Tall, narrow growth habit.</summary>
    Columnar,
    /// <summary>Crown that tapers toward the top.</summary>
    Conical,
    /// <summary>Narrow conifer with short branch tiers.</summary>
    Spire,
    /// <summary>Conifer with distinct, widely spaced branch layers.</summary>
    Tiered,
    /// <summary>Palm with arching coconut fronds.</summary>
    Coconut,
    /// <summary>Date palm with feather-like fronds.</summary>
    Date,
    /// <summary>Palm with fan-shaped leaves.</summary>
    Fan,
    /// <summary>Low crown extending out to the sides.</summary>
    Spreading,
    /// <summary>Raised canopy with a broad, flattened top.</summary>
    Umbrella,
    /// <summary>Crown with drooping foliage.</summary>
    Weeping,
    /// <summary>Asymmetric crown with an uneven outline.</summary>
    Irregular,
    /// <summary>Fern fronds curving outward.</summary>
    Arching,
    /// <summary>Fern fronds with a predominantly vertical habit.</summary>
    Upright,
    /// <summary>Large single radial blooms.</summary>
    Daisy,
    /// <summary>Groups of smaller blooms.</summary>
    Clustered,
    /// <summary>Low, widely spreading succulent leaves.</summary>
    OpenRosette,
    /// <summary>Steeper, more compact succulent leaves.</summary>
    CompactRosette,
    /// <summary>Flattened branching cactus pads.</summary>
    Paddle,
}

/// <summary>
/// User controls. The seven 0..1 sliders mirror the STANDARD page (0.5 = the species as drawn by its seed);
/// the scales are multipliers (1 = unchanged).
/// </summary>
public sealed class GenerationSettings
{
    /// <summary>Element family used to choose the generator.</summary>
    public ElementType Type { get; set; } = ElementType.BroadleafTree;
    /// <summary>Text seed controlling repeatable morphology and generated detail.</summary>
    public string Seed { get; set; } = "Quercolia ventosa";
    /// <summary>Form of the species; <see cref="Variant.Auto"/> lets the seed choose. See <see cref="FloraFactory.VariantsOf"/>.</summary>
    public Variant Variant { get; set; } = Variant.Auto;

    /// <summary>0..1 height of the bare trunk under the crown.</summary>
    public double ClearTrunk { get; set; } = 0.5;
    /// <summary>0..1 width of the crown.</summary>
    public double CrownWidth { get; set; } = 0.5;
    /// <summary>0..1 thickness of trunk and branches.</summary>
    public double WoodThickness { get; set; } = 0.5;
    /// <summary>0..1 amount of foliage: 0 an airy crown that shows its branches, 1 a full one.</summary>
    public double Foliage { get; set; } = 0.5;
    /// <summary>0..1 size of the foliage masses (fewer, bigger masses when high).</summary>
    public double MassSize { get; set; } = 0.5;
    /// <summary>
    /// 0..1 irregularity: how far each individual departs from the regular form of its species
    /// (asymmetric crowns, leaning or forked trunks, missing branches, lobed foliage masses...).
    /// </summary>
    public double Irregularity { get; set; } = 0.5;
    /// <summary>0..1 number of branches (palms: fronds, conifers: tiers).</summary>
    public double BranchDensity { get; set; } = 0.5;

    /// <summary>Multiplier applied to nominal element dimensions; one preserves seed-derived size.</summary>
    public double HeightScale { get; set; } = 1;
    /// <summary>Size of the leaf texture (scallops, marks, leaflets).</summary>
    public double LeafSizeScale { get; set; } = 1;
    /// <summary>0..1 roughness/angularity of rocks.</summary>
    public double Roughness { get; set; } = 0.5;
    /// <summary>Requests generation without foliage where supported.</summary>
    public bool Leafless { get; set; }
    /// <summary>Enables flowers for generators with optional flowering.</summary>
    public bool Flowers { get; set; }
    /// <summary>Enables experimental harmonic axes for plants using space colonization (ignored by other generators).</summary>
    public bool HarmonicBranches { get; set; }
    /// <summary>Enables experimental anchored and flared wood junctions in colonization plants.</summary>
    public bool SmoothJunctions { get; set; }
    /// <summary>Experimental broadleaf skeleton selection; other families ignore it.</summary>
    public BranchArchitecture Architecture { get; set; }
    /// <summary>Enables experimental organ arrangement and local development for ferns, agaves and flowering herbs.</summary>
    public bool DevelopingOrgans { get; set; }
    /// <summary>Foliage mass generator; Legacy preserves existing production geometry.</summary>
    public FoliageMassEngine MassEngine { get; set; } = FoliageMassEngine.Legacy;

    /// <summary>Number of shrubs and rocks added around the tree in a composition.</summary>
    public int Companions { get; set; } = 7;

    // multipliers derived from the sliders (midpoint depends on the interval)
    /// <summary>Maps a clamped normalized slider to a generator multiplier interval.</summary>
    /// <param name="v">Slider value, clamped to zero through one.</param>
    /// <param name="lo">Multiplier at zero.</param>
    /// <param name="hi">Multiplier at one.</param>
    /// <returns>Linearly interpolated multiplier.</returns>
    private static double K(double v, double lo, double hi) => lo + (hi - lo) * Math.Clamp(v, 0, 1);
    /// <summary>Clear-trunk multiplier, 0.3 to 1.7.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public double ClearK => K(ClearTrunk, 0.3, 1.7);
    /// <summary>Crown-width multiplier, 0.55 to 1.45.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public double WidthK => K(CrownWidth, 0.55, 1.45);
    /// <summary>Wood-thickness multiplier, 0.5 to 1.5.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public double WoodK => K(WoodThickness, 0.5, 1.5);
    /// <summary>Foliage multiplier, 0.4 to 1.4; 0.9 at the slider midpoint.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public double FoliageK => K(Foliage, 0.4, 1.4);
    /// <summary>Foliage-mass multiplier, 0.6 to 1.4.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public double MassK => K(MassSize, 0.6, 1.4);
    /// <summary>Branch-density multiplier, 0.5 to 1.5.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public double BranchK => K(BranchDensity, 0.5, 1.5);

    /// <summary>Copies scalar and string settings so a caller can change a companion independently.</summary>
    /// <returns>New settings instance with the same values.</returns>
    public GenerationSettings Clone() => (GenerationSettings)MemberwiseClone();
}

/// <summary>Creates deterministic scenes and maps user-facing variants to generator specifications.</summary>
public static class FloraFactory
{
    /// <summary>Produces an invented botanical seed name.</summary>
    /// <param name="random">Optional random source for choosing a name.</param>
    /// <returns>Text suitable for deterministic scene generation.</returns>
    public static string RandomSeed(Random? random = null)
    {
        var r = new Rng((uint)(random ?? Random.Shared).Next(1, int.MaxValue));
        return Binomen.Generate(r);
    }

    /// <summary>The variants offered for an element type (Auto first); a single Auto when the type has none.</summary>
    /// <param name="t">Element family.</param>
    /// <returns>Array of allowed variants.</returns>
    public static Variant[] VariantsOf(ElementType t) => t switch
    {
        ElementType.BroadleafTree => [Variant.Auto, Variant.Round, Variant.Oval, Variant.Columnar, Variant.Spreading, Variant.Conical, Variant.Umbrella, Variant.Weeping, Variant.Irregular],
        ElementType.ConiferTree => [Variant.Auto, Variant.Conical, Variant.Spire, Variant.Tiered],
        ElementType.PalmTree => [Variant.Auto, Variant.Coconut, Variant.Date, Variant.Fan],
        ElementType.PineTree => [Variant.Auto, Variant.Umbrella, Variant.Irregular],
        ElementType.RoundedShrub or ElementType.SpreadingShrub or ElementType.FloweringShrub => [Variant.Auto, Variant.Round, Variant.Spreading],
        ElementType.Fern => [Variant.Auto, Variant.Arching, Variant.Upright],
        ElementType.FloweringHerb => [Variant.Auto, Variant.Daisy, Variant.Clustered],
        ElementType.Agave => [Variant.Auto, Variant.OpenRosette, Variant.CompactRosette],
        ElementType.Cactus => [Variant.Auto, Variant.Columnar, Variant.Paddle],
        _ => [Variant.Auto],
    };

    /// <summary>Maps a UI variant to a colonization crown shape.</summary>
    /// <param name="v">Requested variant.</param>
    /// <returns>Mapped crown shape, or null for unmapped variants.</returns>
    private static CrownShape? ShapeOf(Variant v) => v switch
    {
        Variant.Round => CrownShape.Round,
        Variant.Oval => CrownShape.Oval,
        Variant.Columnar => CrownShape.Columnar,
        Variant.Conical => CrownShape.Conical,
        Variant.Spreading => CrownShape.Spreading,
        Variant.Umbrella => CrownShape.Umbrella,
        Variant.Weeping => CrownShape.Weeping,
        Variant.Irregular => CrownShape.Irregular,
        _ => null,
    };

    /// <summary>Returns the human-readable label for an element type.</summary>
    /// <param name="t">Element family.</param>
    /// <returns>Display label.</returns>
    public static string Describe(ElementType t) => t switch
    {
        ElementType.BroadleafTree => "Broadleaf tree",
        ElementType.ConiferTree => "Conifer",
        ElementType.PineTree => "Pine",
        ElementType.CypressTree => "Cypress",
        ElementType.PalmTree => "Palm",
        ElementType.RoundedShrub => "Rounded shrub",
        ElementType.SpreadingShrub => "Spreading shrub",
        ElementType.FloweringShrub => "Flowering shrub",
        ElementType.GrassTuft => "Grass tuft",
        ElementType.Boulder => "Boulder",
        ElementType.Pebble => "Pebble",
        ElementType.StratifiedRock => "Stratified rock",
        ElementType.RockCluster => "Rock cluster",
        ElementType.Fern => "Fern",
        ElementType.FloweringHerb => "Flowering herb",
        ElementType.Agave => "Agave",
        ElementType.Cactus => "Cactus",
        _ => "Composition",
    };

    /// <summary>Constructs a seeded scene from the selected generation settings.</summary>
    /// <param name="s">Generation parameters including seed and element type.</param>
    /// <returns>Scene containing generated elements and descriptive metadata.</returns>
    /// <param name="cancellationToken">Optional cooperative cancellation token.</param>
    public static FloraScene Create(GenerationSettings s, CancellationToken cancellationToken = default)
    {
        FoliageMassPolicy.Validate(s);
        FoliageMassPolicy.EnsureAvailable(s.MassEngine);
        using var operation = WorkCancellation.Enter(cancellationToken);
        var scene = new FloraScene { Seed = s.Seed };
        var rng = Rng.FromString(s.Seed + "|" + s.Type);
        string name = Binomen.Generate(Rng.FromString(s.Seed));

        switch (s.Type)
        {
            case ElementType.RockCluster:
                AddRockCluster(scene, s, rng, Vec3.Zero, 1.0);
                break;
            case ElementType.Composition:
                BuildComposition(scene, s, rng, name);
                break;
            default:
                scene.Elements.Add(CreateSingle(s.Type, s, rng, name));
                break;
        }

        bool isRock = s.Type is ElementType.Boulder or ElementType.Pebble or ElementType.StratifiedRock or ElementType.RockCluster;
        scene.Title = isRock ? RockName(rng.Fork("name")) : s.Seed;
        scene.Subtitle = Describe(s.Type);
        WorkCancellation.Check();
        return scene;
    }

    /// <summary>Constructs one scene element using its family-specific specification.</summary>
    /// <param name="type">Element family to instantiate.</param>
    /// <param name="s">User generation settings.</param>
    /// <param name="rng">Deterministic element stream.</param>
    /// <param name="name">Display name assigned to the element.</param>
    /// <returns>Generated element with the supplied name.</returns>
    public static SceneElement CreateSingle(ElementType type, GenerationSettings s, Rng rng, string name)
    {
        FoliageMassPolicy.Validate(s);
        FoliageMassPolicy.EnsureAvailable(s.MassEngine);
        if (s.MassEngine != FoliageMassEngine.Legacy && type != ElementType.BroadleafTree)
            throw new InvalidDataException("Experimental engines require BroadleafTree.");
        return type switch
        {
            ElementType.BroadleafTree => new ColonizationPlant(BroadleafSpec(s, rng.Fork("spec")), rng, "Broadleaf tree") { Name = name },
            ElementType.RoundedShrub => new ColonizationPlant(ShrubSpec(s, rng.Fork("spec"), spreading: s.Variant == Variant.Spreading, flowering: s.Flowers), rng, "Rounded shrub") { Name = name },
            ElementType.SpreadingShrub => new ColonizationPlant(ShrubSpec(s, rng.Fork("spec"), spreading: s.Variant != Variant.Round, flowering: s.Flowers), rng, "Spreading shrub") { Name = name },
            ElementType.FloweringShrub => new ColonizationPlant(ShrubSpec(s, rng.Fork("spec"), spreading: s.Variant == Variant.Auto ? rng.Chance(0.4) : s.Variant == Variant.Spreading, flowering: true), rng, "Flowering shrub") { Name = name },
            ElementType.ConiferTree => new LayeredConifer(LayeredConiferSpec.Random(rng.Fork("spec"), s), rng) { Name = name },
            ElementType.PineTree => new ColonizationPlant(PineSpec(s, rng.Fork("spec")), rng, "Pine") { Name = name },
            ElementType.CypressTree => new ColonizationPlant(CypressSpec(s, rng.Fork("spec")), rng, "Cypress") { Name = name },
            ElementType.PalmTree => new Palm(PalmSpec.Random(rng.Fork("spec"), s), rng) { Name = name },
            ElementType.GrassTuft => new GrassTuft(GrassSpec.Random(rng.Fork("spec"), s), rng) { Name = name },
            ElementType.Pebble => new Rock(RockSpec.Random(rng.Fork("spec"), s, RockStyle.Pebble), rng) { Name = name },
            ElementType.StratifiedRock => new Rock(RockSpec.Random(rng.Fork("spec"), s, RockStyle.Stratified), rng) { Name = name },
            ElementType.Fern or ElementType.FloweringHerb or ElementType.Agave or ElementType.Cactus =>
                new BotanicalPlant(type, s, rng) { Name = name },
            _ => new Rock(RockSpec.Random(rng.Fork("spec"), s, RockStyle.Boulder), rng) { Name = name },
        };
    }

    // ------------------------------------------------------------------ presets

    /// <summary>Builds a broadleaf specification with organic foliage and slider-driven dimensions.</summary>
    /// <param name="s">User generation settings.</param>
    /// <param name="r">Deterministic specification stream.</param>
    /// <returns>Parameters for the colonization generator.</returns>
    public static ColonizationSpec BroadleafSpec(GenerationSettings s, Rng r)
    {
        var shape = ShapeOf(s.Variant) ?? r.PickWeighted(
            [CrownShape.Round, CrownShape.Oval, CrownShape.Spreading, CrownShape.Conical, CrownShape.Umbrella, CrownShape.Columnar, CrownShape.Weeping, CrownShape.Irregular],
            [3, 2.5, 1.5, 0.6, 0.8, 1.2, 0.8, 1.2]);
        var spec = new ColonizationSpec
        {
            Shape = shape,
            Height = r.Range(85, 150) * s.HeightScale,
            CrownBase = r.Range(0.28, 0.42),
            CrownWidth = r.Range(0.6, 0.85),
            CrownDepthRatio = r.Range(0.8, 1.1),
            ShapeNoise = r.Range(0.12, 0.3),
            Gaps = r.Range(0.05, 0.45),
            Attractors = r.Int(700, 1100),
            Influence = r.Range(13, 18),
            KillDistance = r.Range(3.2, 4.2),
            Step = r.Range(1.6, 2.0),
            Jitter = r.Range(0.15, 0.35),
            TrunkLean = r.Range(0, 0.12),
            PipeExponent = r.Range(2.2, 2.7),
            BaseRadiusRatio = r.Range(0.022, 0.032),
            Clumps = (int)r.Range(30, 46),
            OrganicFoliage = true,
            ClumpPad = r.Range(5.5, 7.5),
            LeafSize = r.Range(2.6, 3.4) * s.LeafSizeScale,
            Edge = r.PickWeighted([LeafEdge.Tufted, LeafEdge.Scallop, LeafEdge.Fine], [6, 1.5, 1]),
            EdgeIrregularity = r.Range(0.12, 0.22),
            FoliageDensity = r.Range(0.55, 0.85),
            Mark = r.PickWeighted([LeafMark.Squiggle, LeafMark.Arc, LeafMark.Tick, LeafMark.Leaf], [6, 1.5, 1, 1]),
            Leafless = s.Leafless,
        };
        switch (shape)
        {
            case CrownShape.Oval:
                spec.CrownWidth *= 0.75; spec.CrownBase *= 0.85; break;
            case CrownShape.Spreading:
                spec.CrownWidth = r.Range(0.95, 1.25); spec.CrownBase = r.Range(0.3, 0.42); spec.Height *= 0.85; spec.Tropism = new Vec3(0, 0.04, 0); break;
            case CrownShape.Conical:
                spec.CrownWidth = r.Range(0.5, 0.65); spec.CrownBase = r.Range(0.12, 0.22); break;
            case CrownShape.Umbrella:
                spec.CrownWidth = r.Range(0.9, 1.2); spec.CrownBase = r.Range(0.55, 0.68); spec.Tropism = new Vec3(0, 0.02, 0); spec.Gaps *= 0.5; break;
            case CrownShape.Columnar:
                spec.CrownWidth = r.Range(0.22, 0.3); spec.CrownBase = r.Range(0.1, 0.18); spec.Height *= 1.15; spec.ClumpPad *= 0.85; spec.Tropism = new Vec3(0, 0.3, 0); spec.Clumps = (int)(spec.Clumps * 0.8); break;
            case CrownShape.Weeping:
                spec.CrownWidth = r.Range(0.8, 1.0); spec.CrownBase = r.Range(0.12, 0.2); spec.Tropism = new Vec3(0, 0.05, 0);
                spec.MassStretch = r.Range(1.5, 1.9); spec.MassDrop = 0.45; spec.HatchAngle = Math.PI / 2 - 0.2; break;
            case CrownShape.Irregular:
                spec.ShapeNoise = r.Range(0.35, 0.55); spec.Gaps = r.Range(0.4, 0.7); spec.Clumps = (int)(spec.Clumps * 0.85); break;
        }
        ApplySliders(spec, s, tree: true);
        ApplyIrregularity(spec, s.Irregularity, r.Fork("irregular"), allowTwin: true);
        spec.Architecture = s.Architecture;
        FoliageMassPolicy.Validate(s);
        spec.MassEngine = s.MassEngine;
        return spec;
    }

    /// <summary>Maps the STANDARD sliders onto a colonization species.</summary>
    /// <param name="spec">Mutable colonization specification.</param>
    /// <param name="s">User generation settings.</param>
    /// <param name="tree">True to apply clear-trunk scaling for trees.</param>
    private static void ApplySliders(ColonizationSpec spec, GenerationSettings s, bool tree)
    {
        spec.HarmonicBranches = s.HarmonicBranches;
        spec.SmoothJunctions = s.SmoothJunctions;
        if (tree) spec.CrownBase = Math.Clamp(spec.CrownBase * s.ClearK, 0.04, 0.78);
        spec.CrownWidth *= s.WidthK;
        spec.BaseRadiusRatio *= s.WoodK;
        double mass = s.MassK, fol = s.FoliageK;
        spec.ClumpPad *= mass;
        spec.Clumps = Math.Max(3, (int)Math.Round(spec.Clumps * Math.Sqrt(fol) / Math.Pow(mass, 1.6)));
        spec.Fullness = fol;
        spec.FoliageDensity *= 0.6 + 0.4 * fol;
        spec.Attractors = (int)(spec.Attractors * s.BranchK);
        spec.KillDistance /= Math.Sqrt(s.BranchK);
    }

    /// <summary>Widens the random ranges of a colonization species according to the irregularity setting.</summary>
    /// <param name="spec">Mutable colonization specification.</param>
    /// <param name="irr">Irregularity slider value.</param>
    /// <param name="r">Deterministic random stream.</param>
    /// <param name="allowTwin">Whether a single trunk can become two leaders.</param>
    private static void ApplyIrregularity(ColonizationSpec spec, double irr, Rng r, bool allowTwin)
    {
        irr = Math.Clamp(irr, 0, 1);
        spec.Irregularity = irr;
        spec.ShapeNoise *= 0.6 + 1.2 * irr;
        spec.Gaps = Math.Clamp(spec.Gaps + irr * r.Range(-0.05, 0.25), 0, 0.9);
        spec.Jitter *= 0.7 + 0.8 * irr;
        spec.TrunkLean *= 0.4 + 2.2 * irr;
        spec.Height *= 1 + irr * r.Range(-0.18, 0.18);
        spec.CrownWidth *= 1 + irr * r.Range(-0.22, 0.25);
        spec.CrownDepthRatio *= 1 + irr * r.Range(-0.25, 0.2);
        spec.EdgeIrregularity *= 0.7 + 0.8 * irr;
        // forked trunk: two codominant leaders
        if (allowTwin && spec.Roots == 1 && r.Chance(0.3 * irr))
        {
            spec.Roots = 2;
            spec.RootSpread = r.Range(0.12, 0.3);
            spec.BaseRadiusRatio *= 0.8;
        }
    }

    /// <summary>Pine: tall bare trunk, irregular or umbrella crown made of flat needle pads.</summary>
    /// <param name="s">User generation settings.</param>
    /// <param name="r">Deterministic specification stream.</param>
    /// <returns>Pine parameters for the colonization generator.</returns>
    public static ColonizationSpec PineSpec(GenerationSettings s, Rng r)
    {
        bool umbrella = s.Variant == Variant.Umbrella || (s.Variant != Variant.Irregular && r.Chance(0.5));
        var spec = new ColonizationSpec
        {
            Shape = umbrella ? CrownShape.Umbrella : CrownShape.Irregular,
            Height = r.Range(90, 150) * s.HeightScale,
            CrownBase = umbrella ? r.Range(0.58, 0.7) : r.Range(0.45, 0.6),
            CrownWidth = (umbrella ? r.Range(0.8, 1.05) : r.Range(0.5, 0.7)) ,
            CrownDepthRatio = r.Range(0.8, 1.05),
            ShapeNoise = r.Range(0.25, 0.45),
            Gaps = r.Range(0.45, 0.7),
            Attractors = r.Int(650, 900),
            Influence = r.Range(16, 20),
            KillDistance = r.Range(3.6, 4.4),
            Step = r.Range(1.8, 2.2),
            Jitter = r.Range(0.25, 0.4),
            TrunkLean = r.Range(0.06, 0.2),
            Tropism = new Vec3(0, 0.06, 0),
            PipeExponent = r.Range(2.3, 2.6),
            BaseRadiusRatio = r.Range(0.026, 0.034) ,
            Clumps = (int)r.Range(18, 30),
            ClumpPad = r.Range(4.5, 6.0),
            LeafSize = r.Range(1.8, 2.4) * s.LeafSizeScale,
            Edge = LeafEdge.Jagged,
            EdgeIrregularity = r.Range(0.2, 0.32),
            FoliageDensity = r.Range(0.6, 0.9) ,
            Mark = LeafMark.Tick,
            MassStretch = r.Range(0.5, 0.65),
            HatchAngle = Math.PI / 2 - 0.3,
            Leafless = s.Leafless,
            Evergreen = true,
        };
        ApplySliders(spec, s, tree: true);
        ApplyIrregularity(spec, s.Irregularity, r.Fork("irregular"), allowTwin: true);
        return spec;
    }

    /// <summary>Italian cypress: narrow flame of small, vertically elongated masses.</summary>
    /// <param name="s">User generation settings.</param>
    /// <param name="r">Deterministic specification stream.</param>
    /// <returns>Cypress parameters for the colonization generator.</returns>
    public static ColonizationSpec CypressSpec(GenerationSettings s, Rng r)
    {
        var spec = CypressBase(s, r);
        ApplySliders(spec, s, tree: true);
        double lean = spec.TrunkLean;
        ApplyIrregularity(spec, s.Irregularity * 0.6, r.Fork("irregular"), allowTwin: false);
        spec.TrunkLean = lean + 0.03 * s.Irregularity;
        return spec;
    }

    /// <summary>Creates the baseline cypress parameters before slider adjustments.</summary>
    /// <param name="s">User generation settings.</param>
    /// <param name="r">Deterministic specification stream.</param>
    /// <returns>Unadjusted cypress specification.</returns>
    private static ColonizationSpec CypressBase(GenerationSettings s, Rng r) => new()
    {
        Shape = CrownShape.Columnar,
        Height = r.Range(100, 170) * s.HeightScale,
        CrownBase = r.Range(0.03, 0.08),
        CrownWidth = r.Range(0.15, 0.22) ,
        CrownDepthRatio = 1,
        ShapeNoise = r.Range(0.1, 0.18),
        Gaps = r.Range(0.05, 0.2),
        Attractors = r.Int(900, 1200),
        Influence = r.Range(7, 8.5),
        KillDistance = r.Range(1.8, 2.2),
        Step = r.Range(1.0, 1.2),
        Jitter = 0.2,
        Tropism = new Vec3(0, 0.45, 0),
        PipeExponent = 2.4,
        BaseRadiusRatio = r.Range(0.018, 0.024) ,
        Clumps = (int)(r.Range(130, 170) ),
        ClumpPad = r.Range(1.1, 1.4),
        LeafSize = r.Range(0.8, 1.0) * s.LeafSizeScale,
        Edge = LeafEdge.Jagged,
        EdgeIrregularity = 0.2,
        FoliageDensity = r.Range(0.6, 0.9) ,
        Mark = LeafMark.Tick,
        MassStretch = r.Range(1.25, 1.45),
        HatchAngle = Math.PI / 2 - 0.25,
        Leafless = s.Leafless,
        Evergreen = true,
    };

    /// <summary>Builds a multi-stem shrub with smaller organic foliage groups and optional flowers.</summary>
    /// <param name="s">User generation settings.</param>
    /// <param name="r">Deterministic specification stream.</param>
    /// <param name="spreading">True for a lower, wider shrub.</param>
    /// <param name="flowering">True to enable flower marks.</param>
    /// <returns>Shrub parameters after slider and irregularity adjustments.</returns>
    public static ColonizationSpec ShrubSpec(GenerationSettings s, Rng r, bool spreading, bool flowering)
    {
        var spec = ShrubBase(s, r, spreading, flowering);
        // Fine, overlapping organic groups around the existing multi-stem skeleton.
        spec.OrganicFoliage = true;
        spec.Clumps = (int)Math.Round(spec.Clumps * 1.25);
        spec.ClumpPad *= 0.88;
        spec.LeafSize *= 0.82;
        spec.MassStretch = spreading ? 0.85 : 0.95;
        ApplySliders(spec, s, tree: false);
        ApplyIrregularity(spec, s.Irregularity, r.Fork("irregular"), allowTwin: false);
        return spec;
    }

    /// <summary>Creates the baseline multi-stem shrub parameters.</summary>
    /// <param name="s">User generation settings.</param>
    /// <param name="r">Deterministic specification stream.</param>
    /// <param name="spreading">Selects the wide rather than rounded envelope.</param>
    /// <param name="flowering">Enables flowers and affects evergreen selection.</param>
    /// <returns>Unadjusted shrub specification.</returns>
    private static ColonizationSpec ShrubBase(GenerationSettings s, Rng r, bool spreading, bool flowering) => new()
    {
        Shape = spreading ? CrownShape.Spreading : CrownShape.Round,
        Height = r.Range(14, 26) * s.HeightScale * (spreading ? 0.8 : 1),
        CrownBase = -r.Range(0.35, 0.6),
        CrownWidth = (spreading ? r.Range(1.6, 2.2) : r.Range(1.0, 1.4)) ,
        CrownDepthRatio = r.Range(0.8, 1.05),
        MinAttractorHeight = 0.12,
        ShapeNoise = r.Range(0.12, 0.3),
        Gaps = r.Range(0, 0.3),
        Attractors = r.Int(350, 550),
        Influence = r.Range(5.5, 7.5),
        KillDistance = r.Range(1.2, 1.6),
        Step = r.Range(0.65, 0.8),
        Jitter = 0.3,
        Roots = r.Int(3, 7),
        RootSpread = r.Range(0.5, 1.2),
        Tropism = new Vec3(0, 0.08, 0),
        PipeExponent = 2.5,
        BaseRadiusRatio = r.Range(0.012, 0.02) ,
        Flare = 0,
        Clumps = (int)(r.Range(14, 24)  * (spreading ? 1.3 : 1)),
        ClumpPad = r.Range(1.6, 2.2),
        LeafSize = r.Range(1.0, 1.4) * s.LeafSizeScale,
        Edge = r.PickWeighted([LeafEdge.Tufted, LeafEdge.Scallop, LeafEdge.Fine, LeafEdge.Jagged], [4, 1.5, 1.5, 1]),
        EdgeIrregularity = 0.15,
        FoliageDensity = r.Range(0.5, 0.8) ,
        Mark = r.PickWeighted([LeafMark.Squiggle, LeafMark.Arc, LeafMark.Tick, LeafMark.Leaf, LeafMark.Dot], [3, 1.5, 1.5, 1, 1]),
        Flowers = flowering ? r.Range(0.6, 1.0) : 0,
        Leafless = s.Leafless,
        // about half of the garden shrubs keep their leaves in winter (box, laurel, viburnum...)
        Evergreen = !flowering && r.Chance(0.5),
    };

    /// <summary>Chooses a descriptive rock name from rock and adjective lists.</summary>
    /// <param name="r">Deterministic naming stream.</param>
    /// <returns>Generated descriptive label, not a mineralogical classification.</returns>
    private static string RockName(Rng r)
    {
        string[] kinds = ["Granite", "Gneiss", "Basalt", "Limestone", "Sandstone", "Schist", "Diorite", "Porphyry", "Serpentinite", "Marble"];
        string[] adj = ["erratic", "split", "weathered", "mossy", "fractured", "glacial", "rounded", "banded", "veined"];
        return $"{r.Pick(kinds)}, {r.Pick(adj)}";
    }

    // ------------------------------------------------------------------ compositions

    /// <summary>Places a group of rocks with approximate footprint separation.</summary>
    /// <param name="scene">Destination scene.</param>
    /// <param name="s">Generation settings.</param>
    /// <param name="rng">Deterministic cluster stream.</param>
    /// <param name="center">Reference position on the ground.</param>
    /// <param name="scale">Multiplier for rock sizes.</param>
    private static void AddRockCluster(FloraScene scene, GenerationSettings s, Rng rng, Vec3 center, double scale)
    {
        int count = rng.Int(3, 6);
        var placed = new List<(Vec3 p, double r)>();
        for (int i = 0; i < count; i++)
        {
            WorkCancellation.Check();
            var rr = rng.Fork(i);
            var style = rr.PickWeighted([RockStyle.Boulder, RockStyle.Pebble, RockStyle.Stratified], [5, 2, 1.5]);
            var spec = RockSpec.Random(rr, s, style);
            double sc = (i == 0 ? 1.0 : rr.Range(0.3, 0.75)) * scale;
            spec.Size *= sc;
            var rock = new Rock(spec, rr) { Yaw = rr.Range(0, Math.PI * 2) };
            Vec3 pos = center;
            for (int tries = 0; tries < 60 && i > 0; tries++)
            {
                double a = rr.Range(0, Math.PI * 2);
                double d = placed[0].r * rr.Range(0.8, 2.0) + rock.FootprintRadius;
                var cand = center + new Vec3(Math.Cos(a) * d, 0, Math.Sin(a) * d * 0.8);
                if (placed.All(q => q.p.DistanceTo(cand) > (q.r + rock.FootprintRadius) * 0.85)) { pos = cand; break; }
            }
            rock.Position = pos;
            placed.Add((pos, rock.FootprintRadius));
            scene.Elements.Add(rock);
        }
    }

    /// <summary>Creates a mixed landscape scene with companion elements.</summary>
    /// <param name="scene">Destination scene.</param>
    /// <param name="s">Generation settings.</param>
    /// <param name="rng">Deterministic composition stream.</param>
    /// <param name="name">Name for the main element.</param>
    private static void BuildComposition(FloraScene scene, GenerationSettings s, Rng rng, string name)
    {
        var treeType = rng.PickWeighted(
            [ElementType.BroadleafTree, ElementType.ConiferTree, ElementType.PineTree, ElementType.CypressTree, ElementType.PalmTree],
            [5, 1.5, 1.2, 0.8, 0.8]);
        var treeSettings = s.Clone();
        treeSettings.Type = treeType;
        if (!FoliageMassPolicy.Supports(treeType, treeSettings.MassEngine))
            treeSettings.MassEngine = FoliageMassEngine.Legacy;
        var tree = CreateSingle(treeType, treeSettings, rng.Fork("tree"), name);
        scene.Elements.Add(tree);
        var placed = new List<(Vec3 p, double r)> { (Vec3.Zero, Math.Max(6, tree.FootprintRadius * 0.25)) };
        double ring = Math.Max(20, tree.FootprintRadius);
        int companions = Math.Clamp(s.Companions, 0, 14);
        for (int i = 0; i < companions; i++)
        {
            WorkCancellation.Check();
            var r = rng.Fork("companion" + i);
            var type = r.PickWeighted(
                [ElementType.RoundedShrub, ElementType.SpreadingShrub, ElementType.FloweringShrub, ElementType.GrassTuft, ElementType.Boulder, ElementType.Pebble, ElementType.StratifiedRock],
                [3, 2, 1.5, 2.5, 2, 1, 0.7]);
            var sub = s.Clone();
            sub.Type = type;
            sub.MassEngine = FoliageMassEngine.Legacy;
            sub.HeightScale = (type is ElementType.Boulder or ElementType.Pebble or ElementType.StratifiedRock ? r.Range(1.0, 1.6) : r.Range(1.0, 1.35))
                              * (1 + s.Irregularity * r.Range(-0.35, 0.45));
            sub.CrownWidth = 0.5;
            sub.Variant = Variant.Auto;
            var e = CreateSingle(type, sub, r, Binomen.Generate(r.Fork("n")));
            e.Yaw = r.Range(0, Math.PI * 2);
            for (int tries = 0; tries < 80; tries++)
            {
                Vec3 cand;
                if (placed.Count > 1 && r.Chance(0.5 * s.Irregularity))
                {
                    // irregular gardens: companions gather in groups instead of a regular ring
                    var (anchor, ar) = placed[1 + r.Int(placed.Count - 1)];
                    double a2 = r.Range(0, Math.PI * 2);
                    cand = anchor + new Vec3(Math.Cos(a2), 0, Math.Sin(a2)) * (ar + e.FootprintRadius) * r.Range(0.9, 1.3);
                }
                else
                {
                    double a = r.Range(0, Math.PI * 2);
                    double d = r.Range(0.55, 1.7) * ring;
                    cand = new Vec3(Math.Cos(a) * d, 0, Math.Sin(a) * d * 0.7);
                }
                if (placed.All(q => q.p.DistanceTo(cand) > q.r + e.FootprintRadius * 0.9))
                {
                    e.Position = cand;
                    placed.Add((cand, e.FootprintRadius));
                    scene.Elements.Add(e);
                    break;
                }
            }
        }
    }
}
