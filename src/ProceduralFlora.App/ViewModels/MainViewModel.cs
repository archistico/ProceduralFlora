using System.Collections.ObjectModel;
using Avalonia.Threading;
using ProceduralFlora.Elements;
using ProceduralFlora.Geometry;
using ProceduralFlora.Export;
using ProceduralFlora.Rendering;
using ProceduralFlora.Processing;
using ProceduralFlora.Scene;

namespace ProceduralFlora.App.ViewModels;

/// <summary>An entry of the "latest plates" strip.</summary>
/// <param name="plate">Rendered plate shown by the thumbnail.</param>
/// <param name="configuration">Generation, camera and drawing snapshot.</param>
public sealed class PlateThumbnail(Plate plate, PlateConfiguration configuration)
{
    /// <summary>Rendered vector plate.</summary>
    public Plate Plate { get; } = plate;
    /// <summary>Configuration used to reconstruct the plate.</summary>
    public PlateConfiguration Configuration { get; } = configuration;
    /// <summary>Generation settings associated with the thumbnail.</summary>
    public GenerationSettings Settings => Configuration.Settings;
    /// <summary>Plate title displayed alongside the thumbnail.</summary>
    public string Label => Plate.Title;
    /// <summary>Display name of the element type in the saved configuration.</summary>
    public string Kind => FloraFactory.Describe(Settings.Type);
}

/// <summary>Owns the desktop controls, latest rendering request, animation and persistent history.</summary>
public sealed partial class MainViewModel : ViewModelBase
{
    private readonly DispatcherTimer _playTimer;
    private readonly RenderWorkCoordinator _work = new();
    private readonly SemaphoreSlim _renderGate = new(1, 1);
    private readonly List<PlateConfiguration> _historyEntries = [];
    private CancellationTokenSource? _historyCancellation = new();
    private bool _closed, _historyWritable = true, _preparingGrowth;
    private string? _historyCompatibilityWarning;
    private long _historyEpoch;
    private Plate? _committedPlate;
    private FloraScene? _scene;
    private bool _suspend;

    // generation
    private int _typeIndex;
    private int _variantIndex;
    private Variant[] _variants = FloraFactory.VariantsOf(ElementType.BroadleafTree);
    private string _seed = "Quercolia ventosa";
    private double _irregularity = 0.5, _lostEdges = 0.5;
    // the seven sliders of the STANDARD page (0..1, 0.5 = the species as drawn by its seed)
    private double _clearTrunk = 0.5, _crownWidth = 0.5, _wood = 0.5, _foliage = 0.5, _massSize = 0.5, _branchDensity = 0.5;
    private double _heightScale = 1, _leafSize = 1, _roughness = 0.5;
    private bool _leafless, _flowers, _harmonicBranches, _smoothJunctions, _developingOrgans;
    private int _architectureIndex;
    private readonly FoliageEngineControlState _foliageEngine = new();
    private double _companions = 7;

    // rendering
    private int _viewIndex;
    private double _azimuth;
    private double _hatchDensity = 1, _texture = 1;
    private bool _shading = true, _shadows = true, _ground = true, _dimensions = true, _showScaleFigure;
    private int _hatchStyleIndex, _lightingIndex, _outlineStyleIndex, _drawingStyleIndex, _planStyleIndex;
    private int _detailLevelIndex = (int)DetailLevel.Illustrative;
    private bool _shadowFills, _stackedSheet, _localSurfaceDepth;
    private double _fillThreshold = 0.84;
    private int _seasonIndex;
    private double _growth = 1;
    private readonly DispatcherTimer _growTimer;
    private Plate[]? _frames;
    private int _frameIndex;
    private bool _isGrowing;

    // state
    private Plate? _plate;
    private double _progress = 1;
    private bool _isBusy, _isPlaying;
    private string _status = "";
    private PlateThumbnail? _selectedHistory;

    /// <summary>Initializes desktop commands, timers, available settings and history.</summary>
    public MainViewModel()
    {
        GenerateCommand = new RelayCommand(() => { _suspend = true; Seed = FloraFactory.RandomSeed(); _suspend = false; Refresh(true, 0); });
        RegenerateCommand = new RelayCommand(() => Refresh(true, 0));
        RandomSeedCommand = new RelayCommand(() => Seed = FloraFactory.RandomSeed());
        ResetCommand = new RelayCommand(ResetSliders);
        PlayCommand = new RelayCommand(TogglePlay);
        GrowCommand = new RelayCommand(ToggleGrow);
        ClearHistoryCommand = new RelayCommand(ClearHistory);
        _growTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        _growTimer.Tick += (_, _) =>
        {
            if (_frames is null || _frameIndex >= _frames.Length) { StopGrow(); return; }
            CurrentPlate = _frames[_frameIndex++];
        };
        _playTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _playTimer.Tick += (_, _) =>
        {
            Progress = Math.Min(1, Progress + 1.0 / (6.0 * 30));
            if (Progress >= 1) StopPlay();
        };
        UpdateVariants();
        InitializeHistory();
        InitializeLibrary();
        Refresh(true, 0);
        LoadHistory();
    }

    // ------------------------------------------------------------------ lists for the UI

    /// <summary>Display names for the element type selector in enum order.</summary>
    public IReadOnlyList<string> ElementTypes { get; } = Enum.GetValues<ElementType>().Select(FloraFactory.Describe).ToList();
    /// <summary>Variants of the selected type (the first is "Auto": the seed chooses).</summary>
    public ObservableCollection<string> VariantNames { get; } = [];
    /// <summary>Hatching choices shown in the drawing controls.</summary>
    public IReadOnlyList<string> HatchStyles { get; } = ["Dashed (STANDARD)", "Engraving (cross hatching)"];
    /// <summary>Lighting choices shown in the drawing controls.</summary>
    public IReadOnlyList<string> LightModes { get; } = ["Drafting: 45° from the upper left", "Sun: one light for all views"];
    /// <summary>Outline treatments available for foliage.</summary>
    public IReadOnlyList<string> OutlineStyles { get; } = ["Continuous silhouette", "Closed outlines", "Artistic lost edges"];
    /// <summary>Implemented drawing styles, in enumeration order.</summary>
    public IReadOnlyList<string> DrawingStyleNames { get; } = ["Botanical detailed", "Depth study (experimental)", "Architectural outline", "Organic sketch", "Architectural engraving", "Faceted sketch"];
    /// <summary>Independent plan conventions, in enum order.</summary>
    public IReadOnlyList<string> PlanStyleNames { get; } = ["Follow drawing style", "Crown outline", "Crown and branches", "Branch skeleton", "Stippled crown", "Botanical texture"];
    /// <summary>Manual detail levels, ordered from symbolic to the original full rendering.</summary>
    public IReadOnlyList<string> DetailLevelNames { get; } = ["LOD 0 — Symbolic", "LOD 1 — Architectural", "LOD 2 — Detailed", "LOD 3 — Illustrative (original)"];
    /// <summary>Season names shown in the appearance controls.</summary>
    public IReadOnlyList<string> Seasons { get; } = Enum.GetNames<Season>();
    /// <summary>Projection and sheet choices shown in the view selector.</summary>
    public IReadOnlyList<string> Views { get; } = ["Elevation", "Plan", "Axonometric", "Elevation + plan (sheet)", "Growth series"];

    /// <summary>Generates a new plate with a fresh seed.</summary>
    public RelayCommand GenerateCommand { get; }
    /// <summary>Rebuilds the plate with the current seed and settings.</summary>
    public RelayCommand RegenerateCommand { get; }
    /// <summary>Chooses a new value for the seed field.</summary>
    public RelayCommand RandomSeedCommand { get; }
    /// <summary>Restores the default slider values.</summary>
    public RelayCommand ResetCommand { get; }
    /// <summary>Starts or stops the stroke-by-stroke plotter preview.</summary>
    public RelayCommand PlayCommand { get; }
    /// <summary>Starts or stops the plant growth animation.</summary>
    public RelayCommand GrowCommand { get; }
    /// <summary>Clears the saved plate history and its thumbnails.</summary>
    public RelayCommand ClearHistoryCommand { get; }

    /// <summary>Thumbnails of saved configurations available to restore.</summary>
    public ObservableCollection<PlateThumbnail> History { get; } = [];

    // ------------------------------------------------------------------ generation properties

    /// <summary>Requested family index; changes rebuild the variant list, notify control visibility and request regeneration.</summary>
    public int TypeIndex
    {
        get => _typeIndex;
        set
        {
            if (!Set(ref _typeIndex, value)) return;
            _foliageEngine.SetType(SelectedType);
            NotifyMassEngineControls();
            UpdateVariants();
            OnPropertyChanged(nameof(IsBroadleaf));
            OnPropertyChanged(nameof(IsRock));
            OnPropertyChanged(nameof(IsPlant));
            OnPropertyChanged(nameof(IsComposition));
            OnPropertyChanged(nameof(IsBotanical));
            OnPropertyChanged(nameof(ShowLegacyForm));
            OnPropertyChanged(nameof(ShowFoliageControl));
            OnPropertyChanged(nameof(ShowLeafSizeControl));
            OnPropertyChanged(nameof(ShowBranchControl));
            OnPropertyChanged(nameof(ShowHarmonicBranchesControl));
            OnPropertyChanged(nameof(ShowArchitectureControl));
            OnPropertyChanged(nameof(ShowDevelopingOrgansControl));
            OnPropertyChanged(nameof(ShowIrregularityControl));
            OnPropertyChanged(nameof(ShowLegacyPlantOptions));
            Refresh(true);
        }
    }

    /// <summary>Current element family, obtained by clamping the type selector index.</summary>
    public ElementType SelectedType => (ElementType)Math.Clamp(_typeIndex, 0, ElementTypes.Count - 1);
    /// <summary>Whether the selection is a broadleaf tree or composition.</summary>
    public bool IsBroadleaf => SelectedType is ElementType.BroadleafTree or ElementType.Composition;
    /// <summary>Whether the current family exposes more than one variant.</summary>
    public bool HasVariants => _variants.Length > 1;

    /// <summary>Updates the available variant selection for the current element family.</summary>
    private void UpdateVariants()
    {
        var current = SelectedVariant;
        _variants = FloraFactory.VariantsOf(SelectedType);
        bool was = _suspend;
        _suspend = true;
        VariantNames.Clear();
        foreach (var v in _variants) VariantNames.Add(v == Variant.Auto ? "Auto (from the seed)" : v.ToString());
        int keep = Array.IndexOf(_variants, current);
        _variantIndex = -1;
        VariantIndex = keep < 0 ? 0 : keep;
        _suspend = was;
        OnPropertyChanged(nameof(HasVariants));
    }

    /// <summary>Current variant, or Auto when the selector index is invalid.</summary>
    public Variant SelectedVariant => _variantIndex >= 0 && _variantIndex < _variants.Length ? _variants[_variantIndex] : Variant.Auto;
    /// <summary>Whether the selection includes rock generation controls.</summary>
    public bool IsRock => SelectedType is ElementType.Boulder or ElementType.Pebble or ElementType.StratifiedRock or ElementType.RockCluster or ElementType.Composition;
    /// <summary>Whether the selection includes plant generation controls.</summary>
    public bool IsPlant => !IsRock || SelectedType == ElementType.Composition;
    /// <summary>Whether the composition generator is selected.</summary>
    public bool IsComposition => SelectedType == ElementType.Composition;
    /// <summary>True for the four individual-organ botanical generators introduced in R10.</summary>
    public bool IsBotanical => SelectedType is ElementType.Fern or ElementType.FloweringHerb or ElementType.Agave or ElementType.Cactus;
    /// <summary>Retains the original trunk and mass controls only for the existing families.</summary>
    public bool ShowLegacyForm => !IsBotanical;
    /// <summary>Whether the foliage count control is used by this family.</summary>
    public bool ShowFoliageControl => IsPlant && SelectedType != ElementType.Cactus;
    /// <summary>Whether the family uses the leaf size multiplier.</summary>
    public bool ShowLeafSizeControl => IsPlant && SelectedType != ElementType.Cactus;
    /// <summary>Whether the family has a branch or frond count control.</summary>
    public bool ShowBranchControl => SelectedType != ElementType.Agave;
    /// <summary>Whether the current family uses the experimental colonization-axis deformation.</summary>
    public bool ShowHarmonicBranchesControl => SelectedType is ElementType.BroadleafTree or ElementType.PineTree or ElementType.CypressTree
        or ElementType.RoundedShrub or ElementType.SpreadingShrub or ElementType.FloweringShrub or ElementType.Composition;
    /// <summary>Regenerates morphology using the optional three-component axis deformation.</summary>
    public bool HarmonicBranches { get => _harmonicBranches; set { if (Set(ref _harmonicBranches, value)) Refresh(true); } }
    /// <summary>Regenerates the scene with optional anchored and flared wood junctions.</summary>
    public bool SmoothJunctions { get => _smoothJunctions; set { if (Set(ref _smoothJunctions, value)) Refresh(true); } }
    /// <summary>Whether the current family supports R31 experimental organ modelling.</summary>
    public bool ShowDevelopingOrgansControl => SelectedType is ElementType.Fern or ElementType.Agave or ElementType.FloweringHerb;
    /// <summary>Regenerates organs using the optional phyllotaxis and development model.</summary>
    public bool DevelopingOrgans { get => _developingOrgans; set { if (Set(ref _developingOrgans, value)) Refresh(true); } }
    /// <summary>Available adult skeleton construction modes in enum order.</summary>
    public IReadOnlyList<string> ArchitectureNames { get; } = ["Space colonization (original)", "Monopodial (experimental)", "Sympodial (experimental)"];
    /// <summary>Shows the architecture laboratory for broadleaf trees and compositions with a possible broadleaf tree.</summary>
    public bool ShowArchitectureControl => SelectedType is ElementType.BroadleafTree or ElementType.Composition;
    /// <summary>Selected skeleton constructor; changing it regenerates the scene.</summary>
    public int ArchitectureIndex
    {
        get => _architectureIndex;
        set { if (value >= 0 && value < ArchitectureNames.Count && Set(ref _architectureIndex, value)) Refresh(true); }
    }
    /// <summary>Whether irregularity affects the selected family's generation.</summary>
    public bool ShowIrregularityControl => SelectedType != ElementType.Cactus;
    /// <summary>Whether the older optional flowering and leafless settings are supported.</summary>
    public bool ShowLegacyPlantOptions => IsPlant && !IsBotanical;

    /// <summary>Foliage engines, independent of drawing style.</summary>
    public IReadOnlyList<string> MassEngineNames => _foliageEngine.AvailableEngines.Select(engine => engine switch
    {
        FoliageMassEngine.Legacy => "Legacy (classic)",
        _ => "Legacy Enhanced (experimental)"
    }).ToArray();
    private bool _updatingMassEngineControls;
    /// <summary>Whether this family supports the experimental Enhanced renderer.</summary>
    public bool ShowMassEngineControl => _foliageEngine.Supported;
    /// <summary>Index of the explicitly selected foliage engine.</summary>
    public int MassEngineIndex
    {
        get => _foliageEngine.SelectedIndex;
        set { if (!_updatingMassEngineControls && _foliageEngine.SelectEngine(value)) { OnPropertyChanged(nameof(MassEngineIndex)); Refresh(true); } }
    }
    private void NotifyMassEngineControls()
    {
        _updatingMassEngineControls = true;
        try
        {
            OnPropertyChanged(nameof(MassEngineNames));
            OnPropertyChanged(nameof(ShowMassEngineControl));
            OnPropertyChanged(nameof(MassEngineIndex));
        }
        finally { _updatingMassEngineControls = false; }
    }

    /// <summary>Selected index in the current variant list; nonnegative changes request regeneration immediately.</summary>
    public int VariantIndex { get => _variantIndex; set { if (value >= 0 && Set(ref _variantIndex, value)) Refresh(true, 0); } }
    /// <summary>Editable deterministic seed text; changes request regeneration after a 350 ms debounce.</summary>
    public string Seed { get => _seed; set { if (Set(ref _seed, value ?? "")) Refresh(true, 350); } }
    /// <summary>Generation irregularity control; changes invalidate geometry.</summary>
    public double Irregularity { get => _irregularity; set { if (Set(ref _irregularity, value)) Refresh(true); } }
    /// <summary>Height multiplier passed to the generator.</summary>
    public double HeightScale { get => _heightScale; set { if (Set(ref _heightScale, value)) Refresh(true); } }
    /// <summary>Clear-trunk control passed to the applicable generators.</summary>
    public double ClearTrunk { get => _clearTrunk; set { if (Set(ref _clearTrunk, value)) Refresh(true); } }
    /// <summary>Crown-width multiplier passed to the generator.</summary>
    public double CrownWidth { get => _crownWidth; set { if (Set(ref _crownWidth, value)) Refresh(true); } }
    /// <summary>Wood-thickness control passed to the applicable generators.</summary>
    public double WoodThickness { get => _wood; set { if (Set(ref _wood, value)) Refresh(true); } }
    /// <summary>Foliage-density control passed to the applicable generators.</summary>
    public double Foliage { get => _foliage; set { if (Set(ref _foliage, value)) Refresh(true); } }
    /// <summary>Foliage-mass size control passed to the applicable generators.</summary>
    public double MassSize { get => _massSize; set { if (Set(ref _massSize, value)) Refresh(true); } }
    /// <summary>Branch-density control passed to the applicable generators.</summary>
    public double BranchDensity { get => _branchDensity; set { if (Set(ref _branchDensity, value)) Refresh(true); } }
    /// <summary>Leaf-size multiplier passed to the applicable generators.</summary>
    public double LeafSizeScale { get => _leafSize; set { if (Set(ref _leafSize, value)) Refresh(true); } }
    /// <summary>Surface-roughness control passed to the applicable generators.</summary>
    public double Roughness { get => _roughness; set { if (Set(ref _roughness, value)) Refresh(true); } }
    /// <summary>Requests leafless geometry where supported and is also copied to rendering options.</summary>
    public bool Leafless { get => _leafless; set { if (Set(ref _leafless, value)) Refresh(true, 0); } }
    /// <summary>Requests optional flowering where supported by the generator.</summary>
    public bool Flowers { get => _flowers; set { if (Set(ref _flowers, value)) Refresh(true, 0); } }
    /// <summary>Composition companion-count control, rounded to an integer-valued double.</summary>
    public double Companions { get => _companions; set { if (Set(ref _companions, Math.Round(value))) Refresh(true); } }

    // ------------------------------------------------------------------ rendering properties

    /// <summary>Requested view index; changes request rendering without invalidating geometry.</summary>
    public int ViewIndex { get => _viewIndex; set { if (Set(ref _viewIndex, value)) { OnPropertyChanged(nameof(HasPlanView)); Refresh(false, 0); } } }
    /// <summary>Whether the current drawing includes a plan projection.</summary>
    public bool HasPlanView => SelectedView is ViewKind.Plan or ViewKind.Sheet;
    /// <summary>Independent plan convention; changes only the rendering request.</summary>
    public int PlanStyleIndex
    {
        get => _planStyleIndex;
        set { if (value >= 0 && value < PlanStyleNames.Count && Set(ref _planStyleIndex, value)) Refresh(false, 0); }
    }
    /// <summary>Manual detail level; changes only the rendering request, never the generated geometry.</summary>
    public int DetailLevelIndex
    {
        get => _detailLevelIndex;
        set { if (value >= 0 && value < DetailLevelNames.Count && Set(ref _detailLevelIndex, value)) Refresh(false, 0); }
    }
    /// <summary>Optional local vector visibility; requests a new drawing without regenerating the plant.</summary>
    public bool LocalSurfaceDepth { get => _localSurfaceDepth; set { if (Set(ref _localSurfaceDepth, value)) Refresh(false, 0); } }
    /// <summary>Camera azimuth in degrees; changes request rendering after a 120 ms debounce.</summary>
    public double Azimuth { get => _azimuth; set { if (Set(ref _azimuth, value)) Refresh(false, 120); } }
    /// <summary>Selected outline policy index; invalid values are ignored and valid changes request rendering.</summary>
    public int OutlineStyleIndex
    {
        get => _outlineStyleIndex;
        set
        {
            if (value < 0 || value >= OutlineStyles.Count || !Set(ref _outlineStyleIndex, value)) return;
            OnPropertyChanged(nameof(HasLostEdges));
            Refresh(false, 0);
        }
    }
    /// <summary>Whether the selected outline policy permits artistic edge removal.</summary>
    public bool HasLostEdges => UsesManualOutline && OutlineStyleIndex != (int)OutlineStyle.ClosedOutlines;
    /// <summary>Whether the selected style honors manual shading, cast shadows and outline controls.</summary>
    public bool UsesManualTonalControls => DrawingStyleIndex != (int)DrawingStyle.ArchitecturalOutline;
    /// <summary>Whether the outline selector is applicable; architectural styles require continuous silhouettes.</summary>
    public bool UsesManualOutline => DrawingStyleIndex < (int)DrawingStyle.ArchitecturalOutline;
    /// <summary>Whether the hatch selector is applicable; engraving fixes the hatch family.</summary>
    public bool UsesManualHatch => UsesManualTonalControls && DrawingStyleIndex != (int)DrawingStyle.ArchitecturalEngraving && DrawingStyleIndex != (int)DrawingStyle.FacetedSketch;
    /// <summary>Drawing style selector; changes request a new drawing without invalidating the generated scene.</summary>
    public int DrawingStyleIndex
    {
        get => _drawingStyleIndex;
        set
        {
            if (value < 0 || value >= DrawingStyleNames.Count || !Set(ref _drawingStyleIndex, value)) return;
            OnPropertyChanged(nameof(UsesManualTonalControls));
            OnPropertyChanged(nameof(UsesManualHatch));
            OnPropertyChanged(nameof(UsesManualOutline));
            OnPropertyChanged(nameof(HasLostEdges));
            Refresh(false, 0);
        }
    }
    /// <summary>Artistic lost-edge intensity passed to rendering options.</summary>
    public double LostEdges { get => _lostEdges; set { if (Set(ref _lostEdges, value)) Refresh(false); } }
    /// <summary>Hatch-density control converted to spacing as 1.1 divided by the greater of 0.2 and this value.</summary>
    public double HatchDensity { get => _hatchDensity; set { if (Set(ref _hatchDensity, value)) Refresh(false); } }
    /// <summary>Texture-density control passed to rendering options.</summary>
    public double TextureDensity { get => _texture; set { if (Set(ref _texture, value)) Refresh(false); } }
    /// <summary>Whether shading is enabled in the drawing.</summary>
    public bool Shading { get => _shading; set { if (Set(ref _shading, value)) Refresh(false, 0); } }
    /// <summary>Whether cast shadows are enabled in the drawing.</summary>
    public bool Shadows { get => _shadows; set { if (Set(ref _shadows, value)) Refresh(false, 0); } }
    /// <summary>Whether the ground indication is requested.</summary>
    public bool ShowGround { get => _ground; set { if (Set(ref _ground, value)) Refresh(false, 0); } }
    /// <summary>Requested season index, clamped when building rendering options.</summary>
    public int SeasonIndex { get => _seasonIndex; set { if (Set(ref _seasonIndex, value)) Refresh(false, 0); } }
    /// <summary>Whether dimension annotations are requested.</summary>
    public bool Dimensions { get => _dimensions; set { if (Set(ref _dimensions, value)) Refresh(false, 0); } }
    /// <summary>Whether the Le Corbusier scale figure is shown next to elevation views.</summary>
    public bool ShowScaleFigure { get => _showScaleFigure; set { if (Set(ref _showScaleFigure, value)) Refresh(false, 0); } }
    /// <summary>Hatch selector index; index 1 selects engraving, other values select dashed hatching.</summary>
    public int HatchStyleIndex { get => _hatchStyleIndex; set { if (Set(ref _hatchStyleIndex, value)) Refresh(false, 0); } }
    /// <summary>Lighting selector index; index 1 selects sun lighting, other values select drafting lighting.</summary>
    public int LightingIndex { get => _lightingIndex; set { if (Set(ref _lightingIndex, value)) Refresh(false, 0); } }
    /// <summary>Solid neutral-grey fills in the darkest shadow zones (screen, PNG and SVG; the DXF keeps the hatching only).</summary>
    public bool ShadowFills { get => _shadowFills; set { if (Set(ref _shadowFills, value)) Refresh(false, 0); } }
    /// <summary>Tone threshold passed to rendering for solid shadow fills.</summary>
    public double FillThreshold { get => _fillThreshold; set { if (Set(ref _fillThreshold, value)) Refresh(false); } }
    /// <summary>Sheet with the plan under the elevation, as the STANDARD plates.</summary>
    public bool StackedSheet { get => _stackedSheet; set { if (Set(ref _stackedSheet, value)) Refresh(false, 0); } }
    /// <summary>Stage of growth shown in the single views (1 = adult).</summary>
    public double Growth { get => _growth; set { if (Set(ref _growth, value)) Refresh(false, 150); } }

    // ------------------------------------------------------------------ output

    /// <summary>Current displayed plate, which may be an animation frame rather than the committed static plate.</summary>
    public Plate? CurrentPlate { get => _plate; private set => Set(ref _plate, value); }
    /// <summary>Plot playback fraction and drawing completion state.</summary>
    public double Progress { get => _progress; set => Set(ref _progress, value); }
    /// <summary>Whether the current foreground request is being processed.</summary>
    public bool IsBusy { get => _isBusy; private set => Set(ref _isBusy, value); }
    /// <summary>Whether stroke playback is active; changes also notify the play-button label.</summary>
    public bool IsPlaying { get => _isPlaying; private set { if (Set(ref _isPlaying, value)) OnPropertyChanged(nameof(PlayLabel)); } }
    /// <summary>Plot playback button caption for the current playback state.</summary>
    public string PlayLabel => IsPlaying ? "■  Stop" : "▶  Plot";
    /// <summary>Whether growth animation is active; changes also notify the growth-button label.</summary>
    public bool IsGrowing { get => _isGrowing; private set { if (Set(ref _isGrowing, value)) OnPropertyChanged(nameof(GrowLabel)); } }
    /// <summary>Growth animation button caption for the current animation state.</summary>
    public string GrowLabel => IsGrowing ? "■  Stop" : "▶  Grow";
    /// <summary>Current user-visible operation status or error message.</summary>
    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>Selected recent plate; a nonnull unsuspended selection restores its configuration and requests regeneration.</summary>
    public PlateThumbnail? SelectedHistory
    {
        get => _selectedHistory;
        set
        {
            if (!Set(ref _selectedHistory, value) || value is null || _suspend) return;
            Restore(value.Configuration);
            Refresh(true, 0);
        }
    }

    // ------------------------------------------------------------------ pipeline

    /// <summary>Captures the current generation controls in a settings object.</summary>
    /// <returns>New settings snapshot, with a nonempty seed.</returns>
    public GenerationSettings BuildSettings() => new()
    {
        Type = SelectedType,
        Seed = Seed.Trim().Length == 0 ? "seed" : Seed.Trim(),
        Variant = SelectedVariant,
        ClearTrunk = ClearTrunk,
        CrownWidth = CrownWidth,
        WoodThickness = WoodThickness,
        Foliage = Foliage,
        MassSize = MassSize,
        BranchDensity = BranchDensity,
        HarmonicBranches = HarmonicBranches,
        SmoothJunctions = SmoothJunctions,
        DevelopingOrgans = DevelopingOrgans,
        Architecture = (BranchArchitecture)ArchitectureIndex,
        MassEngine = _foliageEngine.Engine,
        HeightScale = HeightScale,
        LeafSizeScale = LeafSizeScale,
        Roughness = Roughness,
        Leafless = Leafless,
        Flowers = Flowers,
        Companions = (int)Companions,
        Irregularity = Irregularity,
    };

    /// <summary>Effective view obtained by clamping the requested view index.</summary>
    private ViewKind SelectedView => (ViewKind)Math.Clamp(ViewIndex, 0, Views.Count - 1);
    /// <summary>Captures the current drawing and lighting controls.</summary>
    /// <returns>New rendering options snapshot.</returns>
    private RenderOptions BuildRenderOptions() => new()
    {
        Shading = Shading,
        Shadows = Shadows,
        ShowGround = ShowGround,
        Leafless = Leafless,
        HatchSpacing = 1.1 / Math.Max(0.2, HatchDensity),
        TextureDensity = TextureDensity,
        LostEdges = LostEdges,
        OutlineStyle = (OutlineStyle)OutlineStyleIndex,
        DrawingStyle = (DrawingStyle)DrawingStyleIndex,
        PlanStyle = (PlanStyle)PlanStyleIndex,
        DetailLevel = (DetailLevel)DetailLevelIndex,
        LocalSurfaceDepth = LocalSurfaceDepth,
        Dimensions = Dimensions,
        ShowScaleFigure = ShowScaleFigure,
        Season = (Season)Math.Clamp(SeasonIndex, 0, Seasons.Count - 1),
        Growth = Growth,
        Hatch = HatchStyleIndex == 1 ? HatchStyle.Engraving : HatchStyle.Dashed,
        Lighting = LightingIndex == 1 ? LightMode.Sun : LightMode.Drafting,
        ShadowFills = ShadowFills,
        FillThreshold = FillThreshold,
        Layout = StackedSheet ? SheetLayout.Stacked : SheetLayout.SideBySide,
    };

    /// <summary>Requests a generation or render; only the newest revision may publish its result.</summary>
    /// <param name="regenerate">True if the geometry controls changed; an unfinished geometry change remains dirty.</param>
    /// <param name="debounceMs">Delay in milliseconds before starting the request.</param>
    public async void Refresh(bool regenerate, int debounceMs = 220)
    {
        if (_suspend || _closed) return;
        var request = _work.Begin(regenerate);
        var token = request.Token;
        long historyEpoch = _historyEpoch;
        IsBusy = true;
        StopPlay();
        StopGrow();
        try
        {
            if (debounceMs > 0) await Task.Delay(debounceMs, token);
            var configuration = new PlateConfiguration(BuildSettings(), SelectedView, Azimuth, BuildRenderOptions());
            var camera = Camera.For(configuration.View, configuration.Azimuth);
            var scene = _work.GeometryDirty ? null : _scene;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var (newScene, plate) = await RunExclusiveAsync(() =>
            {
                var sc = scene ?? FloraFactory.Create(configuration.Settings, token);
                token.ThrowIfCancellationRequested();
                var rendered = SceneRenderer.Render(sc, camera, configuration.EffectiveOptions, cancellationToken: token);
                return (sc, rendered);
            }, token);
            if (!_work.IsCurrent(request) || _closed) return;
            _scene = newScene;
            _work.MarkGeometryCurrent(request);
            _committedPlate = plate;
            _committedConfiguration = configuration;
            Progress = 1;
            CurrentPlate = plate;
            Status = $"{plate.Strokes.Count:N0} strokes · {sw.ElapsedMilliseconds} ms";
            if (historyEpoch == _historyEpoch) AddToHistory(plate, configuration);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (_work.IsCurrent(request) && !_closed)
            {
                Status = "Error: " + ex.Message;
            }
        }
        finally
        {
            if (_work.IsCurrent(request) && !_closed) IsBusy = false;
            _work.Finish(request);
        }
    }

    /// <summary>Serializes foreground workers so a cancelled render cannot overlap a new render of the same scene.</summary>
    /// <typeparam name="T">Worker result type.</typeparam>
    /// <param name="action">Synchronous CPU-bound worker, executed outside the UI thread.</param>
    /// <param name="token">Token that also cancels waiting for the worker slot.</param>
    /// <returns>Result of the completed worker.</returns>
    private async Task<T> RunExclusiveAsync<T>(Func<T> action, CancellationToken token)
    {
        await _renderGate.WaitAsync(token);
        try { return await Task.Run(action, token); }
        finally { _renderGate.Release(); }
    }

    /// <summary>Updates the authoritative history before saving, independent of pending thumbnail reconstruction.</summary>
    /// <param name="plate">Successfully committed foreground plate.</param>
    /// <param name="configuration">Complete configuration used for that plate.</param>
    private void AddToHistory(Plate plate, PlateConfiguration configuration)
    {
        PlateHistoryStore.Upsert(_historyEntries, configuration);
        PublishThumbnail(new PlateThumbnail(plate, configuration));
        for (int i = History.Count - 1; i >= 0; i--)
            if (!_historyEntries.Any(e => e.SameSlot(History[i].Configuration))) History.RemoveAt(i);
        SaveHistory();
    }

    /// <summary>Places a thumbnail in its authoritative slot if that exact configuration is still current.</summary>
    /// <param name="thumbnail">Newly rendered or restored thumbnail.</param>
    private void PublishThumbnail(PlateThumbnail thumbnail)
    {
        int slot = _historyEntries.FindIndex(e => ReferenceEquals(e, thumbnail.Configuration));
        if (slot < 0) return;
        var existing = History.FirstOrDefault(h => h.Configuration.SameSlot(thumbnail.Configuration));
        bool wasSuspended = _suspend;
        _suspend = true;
        try
        {
            if (existing is not null) History[History.IndexOf(existing)] = thumbnail;
            else
            {
                int preceding = History.Count(h => _historyEntries.Take(slot).Any(e => e.SameSlot(h.Configuration)));
                History.Insert(preceding, thumbnail);
            }
        }
        finally { _suspend = wasSuspended; }
    }

    // ------------------------------------------------------------------ persistent "latest plates"

    private static readonly string HistoryPath = ProceduralFlora.Export.ExportPaths.HistoryPath;

    /// <summary>Reads the small configuration file before any render can overwrite saved entries.</summary>
    private void InitializeHistory()
    {
        try
        {
            _historyEntries.AddRange(PlateHistoryStore.Read(HistoryPath, warning => _historyCompatibilityWarning = warning));
            if (_historyCompatibilityWarning is not null)
            {
                _historyWritable = false;
                Status = _historyCompatibilityWarning;
            }
            // Preserve the saved configuration for the default seed instead of overwriting it at startup.
            var initial = _historyEntries.FirstOrDefault(h => h.Settings.Type == SelectedType && h.Settings.Seed == Seed);
            if (initial is not null) Restore(initial);
        }
        catch (Exception ex)
        {
            _historyWritable = false; // Preserve corrupt or unsupported files until the user explicitly clears history.
            Status = "Could not read the latest plates: " + ex.Message;
        }
    }

    /// <summary>Atomically persists the complete history, including entries whose thumbnails are still pending.</summary>
    private void SaveHistory()
    {
        if (!_historyWritable)
        {
            Status += _historyCompatibilityWarning is null ? " · History not saved (invalid file; clear to reset)" :
                " · " + _historyCompatibilityWarning + " History saving paused; back up and clear history to resume.";
            return;
        }
        try { PlateHistoryStore.Write(HistoryPath, _historyEntries); }
        catch (Exception ex) { Status = "Could not save the latest plates: " + ex.Message; }
    }

    /// <summary>Rebuilds saved thumbnails sequentially without overwriting newer configurations or clearing busy state.</summary>
    private async void LoadHistory()
    {
        var source = _historyCancellation!;
        var token = source.Token;
        var snapshot = _historyEntries.ToArray();
        int unavailable = 0;
        try
        {
            foreach (var configuration in snapshot)
            {
                token.ThrowIfCancellationRequested();
                if (!_historyEntries.Any(e => ReferenceEquals(e, configuration))) continue;
                try
                {
                    var plate = await Task.Run(() => SceneRenderer.Render(
                        FloraFactory.Create(configuration.Settings, token), Camera.For(configuration.View, configuration.Azimuth),
                        configuration.EffectiveOptions, cancellationToken: token), token);
                    if (_closed || token.IsCancellationRequested) return;
                    PublishThumbnail(new PlateThumbnail(plate, configuration));
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                catch (Exception) { unavailable++; }
            }
            if (unavailable > 0 && !_closed && !IsBusy)
                Status = $"{unavailable} history entries retained; thumbnail rendering failed.";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!_closed && !IsBusy) Status = "Could not restore the latest plates: " + ex.Message;
        }
        finally
        {
            _historyCancellation = null;
            source.Dispose();
        }
    }

    /// <summary>Explicitly clears history and prevents pending requests or thumbnails from resurrecting old entries.</summary>
    private void ClearHistory()
    {
        _historyEpoch++;
        _historyCancellation?.Cancel();
        _historyEntries.Clear();
        History.Clear();
        _historyWritable = true;
        _historyCompatibilityWarning = null;
        SaveHistory();
    }

    /// <summary>Restores generation, view and drawing controls without intermediate requests.</summary>
    /// <param name="configuration">Saved plate configuration to restore.</param>
    private void Restore(PlateConfiguration configuration)
    {
        var s = configuration.Settings;
        FoliageMassPolicy.Validate(s);
        var o = configuration.Options;
        _suspend = true;
        try
        {
            TypeIndex = (int)s.Type;
            Seed = s.Seed;
            VariantIndex = Math.Max(0, Array.IndexOf(_variants, s.Variant));
            ClearTrunk = s.ClearTrunk;
            CrownWidth = s.CrownWidth;
            WoodThickness = s.WoodThickness;
            Foliage = s.Foliage;
            MassSize = s.MassSize;
            BranchDensity = s.BranchDensity;
            HarmonicBranches = s.HarmonicBranches;
            SmoothJunctions = s.SmoothJunctions;
            DevelopingOrgans = s.DevelopingOrgans;
            ArchitectureIndex = (int)s.Architecture;
            _foliageEngine.Restore(s);
            NotifyMassEngineControls();
            HeightScale = s.HeightScale;
            LeafSizeScale = s.LeafSizeScale;
            Roughness = s.Roughness;
            Leafless = s.Leafless;
            Flowers = s.Flowers;
            Companions = s.Companions;
            Irregularity = s.Irregularity;
            ViewIndex = (int)configuration.View;
            Azimuth = configuration.Azimuth;
            OutlineStyleIndex = (int)o.OutlineStyle;
            DrawingStyleIndex = (int)o.DrawingStyle;
            PlanStyleIndex = (int)o.PlanStyle;
            DetailLevelIndex = (int)o.DetailLevel;
            LocalSurfaceDepth = o.LocalSurfaceDepth;
            LostEdges = o.LostEdges;
            HatchDensity = 1.1 / o.HatchSpacing;
            TextureDensity = o.TextureDensity;
            Shading = o.Shading;
            Shadows = o.Shadows;
            ShowGround = o.ShowGround;
            Dimensions = o.Dimensions;
            ShowScaleFigure = o.ShowScaleFigure;
            HatchStyleIndex = (int)o.Hatch;
            LightingIndex = (int)o.Lighting;
            ShadowFills = o.ShadowFills;
            FillThreshold = o.FillThreshold;
            SeasonIndex = (int)o.Season;
            StackedSheet = o.Layout == SheetLayout.Stacked;
            Growth = o.Growth;
        }
        finally { _suspend = false; }
    }

    /// <summary>Resets generation and drawing controls to their defaults.</summary>
    private void ResetSliders()
    {
        _suspend = true;
        HeightScale = LeafSizeScale = 1;
        ClearTrunk = CrownWidth = WoodThickness = Foliage = MassSize = BranchDensity = 0.5;
        Roughness = Irregularity = LostEdges = 0.5;
        HarmonicBranches = false;
        SmoothJunctions = false;
        DevelopingOrgans = false;
        ArchitectureIndex = (int)BranchArchitecture.Colonization;
        _foliageEngine.Reset();
        NotifyMassEngineControls();
        OutlineStyleIndex = (int)OutlineStyle.ContinuousSilhouette;
        DrawingStyleIndex = (int)DrawingStyle.BotanicalDetailed;
        DetailLevelIndex = (int)DetailLevel.Illustrative;
        LocalSurfaceDepth = false;
        FillThreshold = 0.84;
        HatchDensity = TextureDensity = 1;
        Azimuth = 0;
        _suspend = false;
        Refresh(true, 0);
    }

    // ------------------------------------------------------------------ plotter animation

    /// <summary>Starts or stops the stroke-by-stroke plotter animation.</summary>
    private void TogglePlay()
    {
        if (IsPlaying) { StopPlay(); Progress = 1; return; }
        if (CurrentPlate is null || IsBusy || IsGrowing) return;
        Progress = 0;
        IsPlaying = true;
        _playTimer.Start();
    }

    /// <summary>Stops the plotter animation timer.</summary>
    private void StopPlay()
    {
        _playTimer.Stop();
        IsPlaying = false;
    }

    // ------------------------------------------------------------------ growth animation

    /// <summary>Pre-renders growth frames with bounded parallelism and the same latest-request guard as normal rendering.</summary>
    private async void ToggleGrow()
    {
        if (_closed) return;
        if (IsGrowing)
        {
            if (_preparingGrowth) { _work.Cancel(); IsBusy = false; Status = "Growth cancelled"; }
            StopGrow();
            return;
        }
        if (_scene is null || IsBusy || _work.GeometryDirty) return;
        StopPlay();
        var scene = _scene;
        var view = SelectedView is ViewKind.Sheet or ViewKind.GrowthSeries ? ViewKind.Elevation : SelectedView;
        var camera = Camera.For(view, Azimuth);
        var options = BuildRenderOptions() with { Dimensions = false };
        const int count = 28;
        var request = _work.Begin(false);
        var token = request.Token;
        IsBusy = true;
        IsGrowing = true;
        _preparingGrowth = true;
        Status = "Growing…";
        try
        {
            var frames = await RunExclusiveAsync(() =>
            {
                var adult = SceneRenderer.Render(scene, camera, options with { Growth = 1 }, cancellationToken: token);
                var result = new Plate[count];
                Parallel.For(0, count, new ParallelOptions { CancellationToken = token,
                    MaxDegreeOfParallelism = Math.Min(2, Environment.ProcessorCount) }, i =>
                {
                    double g = 0.05 + 0.95 * Math.Pow((i + 1.0) / count, 1.25);
                    result[i] = SceneRenderer.Render(scene, camera, options with { Growth = g }, adult.Bounds, token);
                });
                return result;
            }, token);
            if (!_work.IsCurrent(request) || _closed) return;
            _frames = frames;
            _frameIndex = 0;
            Progress = 1;
            _preparingGrowth = false;
            _growTimer.Start();
            Status = "";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (_work.IsCurrent(request) && !_closed)
            {
                StopGrow();
                Status = "Error: " + ex.Message;
            }
        }
        finally
        {
            if (_work.IsCurrent(request) && !_closed) IsBusy = false;
            _work.Finish(request);
        }
    }

    /// <summary>Stops growth playback and restores the last committed static plate.</summary>
    private void StopGrow()
    {
        _growTimer.Stop();
        _preparingGrowth = false;
        _frames = null;
        _frameIndex = 0;
        if (IsGrowing && _committedPlate is not null) CurrentPlate = _committedPlate;
        IsGrowing = false;
    }

    /// <summary>Cancels pending workers and stops timers when the desktop window closes.</summary>
    public void Close()
    {
        if (_closed) return;
        _closed = true;
        _work.Cancel();
        _exportCancellation?.Cancel();
        _historyCancellation?.Cancel();
        StopPlay();
        StopGrow();
    }

    // ------------------------------------------------------------------ export helpers

    /// <summary>Sanitized filename based on the displayed plate, not an uncommitted view selection.</summary>
    public string SuggestedFileName =>
        string.Concat((CurrentPlate?.Title ?? "flora").Select(c => char.IsLetterOrDigit(c) ? c : '_')) + "_" + (CurrentPlate?.View ?? SelectedView).ToString().ToLowerInvariant();

}
