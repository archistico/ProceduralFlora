using ProceduralFlora.Geometry;

namespace ProceduralFlora.Rendering;

/// <summary>Available orthographic projections and multi-view plate arrangements.</summary>
public enum ViewKind
{
    /// <summary>Side view (architectural elevation).</summary>
    Elevation,
    /// <summary>Top view (architectural plan).</summary>
    Plan,
    /// <summary>Oblique parallel projection from above.</summary>
    Axonometric,
    /// <summary>Architectural sheet: elevation and plan side by side, with dimensions.</summary>
    Sheet,
    /// <summary>The same plant drawn at several stages of growth.</summary>
    GrowthSeries,
}

/// <summary>
/// Orthographic camera. World: X right, Y up, Z towards the default viewer.
/// Screen: X right, Y down (same convention as SVG).
/// </summary>
public sealed class Camera
{
    /// <summary>Constructs an orthographic camera basis from azimuth and elevation.</summary>
    /// <param name="kind">Requested view kind.</param>
    /// <param name="azimuthDeg">Rotation around vertical axis, in degrees.</param>
    /// <param name="elevationDeg">Elevation in degrees, clamped to 0 through 90 for the basis.</param>
    public Camera(ViewKind kind, double azimuthDeg, double elevationDeg)
    {
        Kind = kind;
        AzimuthDeg = azimuthDeg;
        ElevationDeg = elevationDeg;
        double th = azimuthDeg * Math.PI / 180;
        double ph = Math.Clamp(elevationDeg, 0, 90) * Math.PI / 180;
        Toward = new Vec3(Math.Sin(th) * Math.Cos(ph), Math.Sin(ph), Math.Cos(th) * Math.Cos(ph)).Normalized();
        Right = new Vec3(Math.Cos(th), 0, -Math.Sin(th));
        Up = Toward.Cross(Right).Normalized();
    }

    /// <summary>Creates the conventional camera for a view kind.</summary>
    /// <param name="kind">View kind.</param>
    /// <param name="azimuthDeg">Azimuth in degrees.</param>
    /// <param name="axoElevationDeg">Elevation used for axonometric view, in degrees.</param>
    /// <returns>Orthographic camera configured for the requested view.</returns>
    public static Camera For(ViewKind kind, double azimuthDeg = 0, double axoElevationDeg = 32) => kind switch
    {
        ViewKind.Plan => new Camera(kind, azimuthDeg, 90),
        ViewKind.Axonometric => new Camera(kind, azimuthDeg, axoElevationDeg),
        _ => new Camera(kind, azimuthDeg, 0),
    };

    /// <summary>Requested projection or composite view kind.</summary>
    public ViewKind Kind { get; }
    /// <summary>Horizontal camera angle in degrees.</summary>
    public double AzimuthDeg { get; }
    /// <summary>Requested elevation in degrees; the projection basis clamps it to zero through ninety.</summary>
    public double ElevationDeg { get; }

    /// <summary>Unit vector pointing from the scene towards the viewer.</summary>
    public Vec3 Toward { get; }
    /// <summary>Unit vector pointing to the right of the projected view.</summary>
    public Vec3 Right { get; }
    /// <summary>Unit vector pointing upward in the projected view before screen Y inversion.</summary>
    public Vec3 Up { get; }

    /// <summary>Projects a world point onto the camera plane.</summary>
    /// <param name="p">World-space position.</param>
    /// <returns>Screen coordinate with Y increasing downward.</returns>
    public Vec2 Project(Vec3 p) => new(p.Dot(Right), -p.Dot(Up));
    /// <summary>Larger is closer to the viewer.</summary>
    /// <param name="p">World-space position.</param>
    /// <returns>Depth in world units; larger is closer.</returns>
    public double Depth(Vec3 p) => p.Dot(Toward);
    /// <summary>Projects a vector onto the camera plane.</summary>
    /// <param name="d">World-space vector.</param>
    /// <returns>Screen-space direction without normalization.</returns>
    public Vec2 ProjectDirection(Vec3 d) => new(d.Dot(Right), -d.Dot(Up));
}

/// <summary>Season: only deciduous plants change (evergreens, palms and rocks do not).</summary>
public enum Season
{
    /// <summary>Full foliage (default).</summary>
    Summer,
    /// <summary>Lighter, airier foliage with blossoms.</summary>
    Spring,
    /// <summary>Sparse crowns, falling leaves and leaves on the ground.</summary>
    Autumn,
    /// <summary>Bare branches.</summary>
    Winter,
}

/// <summary>How the light is set up.</summary>
public enum LightMode
{
    /// <summary>
    /// Drawing convention of the STANDARD plates: in every view the light comes from the upper left at 45°, so the
    /// lower right of every volume is in shadow; plan shadows are cast a short way towards the lower right.
    /// </summary>
    Drafting,
    /// <summary>One physical sun (<see cref="RenderOptions.Light"/>) shared by all views.</summary>
    Sun,
}

/// <summary>Hatching technique.</summary>
public enum HatchStyle
{
    /// <summary>Single-direction lines broken into dashes, denser in the shadows (STANDARD plates).</summary>
    Dashed,
    /// <summary>Engraving: single, doubled and crossed hatching layers.</summary>
    Engraving,
}

/// <summary>Arrangement of the elevation and the plan on a sheet.</summary>
public enum SheetLayout
{
    /// <summary>Plan to the right of the elevation (landscape page).</summary>
    SideBySide,
    /// <summary>Plan under the elevation, on the same vertical axis (portrait page, as the STANDARD plates).</summary>
    Stacked,
}

/// <summary>Controls artistic interruption of foliage outlines, independently of occlusion.</summary>
public enum OutlineStyle
{
    /// <summary>Preserves the visible exterior of overlapping foliage masses.</summary>
    ContinuousSilhouette,
    /// <summary>Draws complete outlines around individual foliage masses before occlusion.</summary>
    ClosedOutlines,
    /// <summary>Breaks foliage outlines according to the lost-edge settings.</summary>
    ArtisticLostEdges,
}

/// <summary>Immutable drawing controls captured before paper-scale and camera-specific lighting adjustments.</summary>
public sealed record RenderOptions
{
    /// <summary>Graphical interpretation of the generated geometry; defaults to the original botanical style.</summary>
    public DrawingStyle DrawingStyle { get; init; } = DrawingStyle.BotanicalDetailed;
    /// <summary>Independent graphic convention for plan views; ignored in other projections.</summary>
    public PlanStyle PlanStyle { get; init; } = PlanStyle.Inherit;
    /// <summary>Manual vector detail level; Illustrative preserves the full drawing-style output.</summary>
    public DetailLevel DetailLevel { get; init; } = DetailLevel.Illustrative;
    /// <summary>Experimental local camera-depth clipping of vector linework; inactive with effective solid fills or independent plan symbols.</summary>
    public bool LocalSurfaceDepth { get; init; }
    /// <summary>Arrangement of the elevation and plan when rendering a sheet.</summary>
    public SheetLayout Layout { get; init; } = SheetLayout.SideBySide;
    /// <summary>Direction the light travels (from the sun towards the ground). Used as is in <see cref="LightMode.Sun"/>.</summary>
    public Vec3 Light { get; init; } = new Vec3(0.55, -1.0, -0.45).Normalized();
    /// <summary>Drafting light relative to the camera or a common world-space sun.</summary>
    public LightMode Lighting { get; init; } = LightMode.Drafting;
    /// <summary>Line pattern used for tonal hatching.</summary>
    public HatchStyle Hatch { get; init; } = HatchStyle.Dashed;
    /// <summary>Screen angle of the dashed hatching (radians, y down): -45° draws "/" lines.</summary>
    public double HatchAngle { get; init; } = -Math.PI / 4;
    /// <summary>Solid neutral-grey fills in the darkest shadow zones (not plotter friendly: off by default).</summary>
    public bool ShadowFills { get; init; }
    /// <summary>Tone above which a zone is filled when <see cref="ShadowFills"/> is on (0..1, lower fills more).</summary>
    public double FillThreshold { get; init; } = 0.84;
    /// <summary>Whether to calculate tonal surface shading and the scene caster index.</summary>
    public bool Shading { get; init; } = true;
    /// <summary>Whether to draw cast ground shadows in elevated views.</summary>
    public bool Shadows { get; init; } = true;
    /// <summary>
    /// Hatch spacing for a scene about 11 m tall (110 units). The renderer scales it with the size of the scene,
    /// so a pebble and a tree get the same density on paper. Smaller is darker.
    /// </summary>
    public double HatchSpacing { get; init; } = 1.1;
    /// <summary>Multiplier of the density of leaf texture marks (0 disables them).</summary>
    public double TextureDensity { get; init; } = 1.0;
    /// <summary>Requests bare branches for generators that support leafless rendering.</summary>
    public bool Leafless { get; init; }
    /// <summary>Seasonal treatment of deciduous foliage.</summary>
    public Season Season { get; init; } = Season.Summer;
    /// <summary>0..1: how much of the outlines facing the light is left open ("lost edges").</summary>
    public double LostEdges { get; init; } = 0.5;
    /// <summary>Policy for artistic interruptions of foliage contours.</summary>
    public OutlineStyle OutlineStyle { get; init; } = OutlineStyle.ContinuousSilhouette;
    /// <summary>Whether to include the architectural ground-line decoration.</summary>
    public bool ShowGround { get; init; } = true;
    /// <summary>Whether to add the Le Corbusier scale figure next to the plant in elevation views.</summary>
    public bool ShowScaleFigure { get; init; }
    /// <summary>Dimension lines (height, crown spread), scale bar and north arrow.</summary>
    public bool Dimensions { get; init; } = true;
    /// <summary>0..1 stage of growth (1 = adult). Space-colonization plants regrow along their skeleton, other elements are scaled.</summary>
    public double Growth { get; init; } = 1;
    /// <summary>Number of stages of a growth series plate.</summary>
    public int SeriesStages { get; init; } = 5;
}

/// <summary>Per-view projection and lighting context shared by element emitters.</summary>
public sealed class RenderContext
{
    /// <summary>Creates the rendering context and resolves the effective lighting convention.</summary>
    /// <param name="camera">Camera for the current drawing.</param>
    /// <param name="options">Requested render options.</param>
    public RenderContext(Camera camera, RenderOptions options)
    {
        Camera = camera;
        Options = options;
        var l = camera.ProjectDirection(options.Light);
        // direction on screen pointing towards the light source
        TowardLight = l.Length < 1e-6 ? new Vec2(-0.6, -0.8) : (-l).Normalized();
        LightGrazing = l.Length;
    }

    /// <summary>Projection basis used by all element emitters for this view.</summary>
    public Camera Camera { get; }
    /// <summary>Effective drawing options after camera and paper-scale adjustments.</summary>
    public RenderOptions Options { get; }

    /// <summary>Scene-wide shadow occluders; null when shading is disabled.</summary>
    public ShadowCasters? Casters { get; init; }
    /// <summary>Optional per-render diagnostic observer; absent for normal drawing.</summary>
    internal DiagnosticCapture? Diagnostics { get; init; }

    /// <summary>
    /// Light of the drafting convention for a camera: from the upper left of the drawing, 45° towards the viewer.
    /// <paramref name="steepness"/> raises it (used for the short plan shadows).
    /// </summary>
    /// <param name="camera">Camera defining screen axes.</param>
    /// <param name="steepness">Multiplier for the component toward the viewer.</param>
    /// <returns>World-space direction in which light travels.</returns>
    public static Vec3 DraftingLight(Camera camera, double steepness = 1)
    {
        var toward = (camera.Right * -1 + camera.Up + camera.Toward * (0.9 * steepness)).Normalized();
        return -toward;
    }

    /// <summary>Unit vector pointing towards the light.</summary>
    public Vec3 ToLight => (-Options.Light).Normalized();

    /// <summary>Cast shadow at a world point (0 lit .. 1 dark), ignoring the caster (element, index) itself.</summary>
    /// <param name="p">World position to sample.</param>
    /// <param name="element">Owner of the sampling point.</param>
    /// <param name="index">Owner sub-element identifier to exclude self-shadowing.</param>
    /// <returns>Shadow strength, or zero when no caster registry is present.</returns>
    public double ShadowAt(Vec3 p, object element, int index) =>
        DrawingStyles.ShadowStrength(Options.DrawingStyle, Casters?.Shadow(p, element, index) ?? 0);

    /// <summary>Local world-space proximity to other registered caster volumes in the contact-enabled drawing styles.</summary>
    /// <param name="p">Receiver surface point.</param>
    /// <param name="element">Owner of the receiver.</param>
    /// <param name="index">Sub-element identifier to exclude.</param>
    /// <returns>Contact strength, or zero when unavailable or disabled.</returns>
    public double ContactAt(Vec3 p, object element, int index) =>
        DrawingStyles.UsesContact(Options.DrawingStyle) ? Casters?.Contact(p, element, index) ?? 0 : 0;

    /// <summary>World direction of a screen-space vector (screen y points down).</summary>
    /// <param name="d">Screen-space offset with Y increasing downward.</param>
    /// <returns>World vector without a depth component.</returns>
    public Vec3 Unproject(Vec2 d) => Camera.Right * d.X - Camera.Up * d.Y;
    /// <summary>Normalized projected direction toward the light source; falls back to upper-left when the projection is degenerate.</summary>
    public Vec2 TowardLight { get; }
    /// <summary>Length of the projected light direction: near 0 when the light is parallel to the view axis.</summary>
    public double LightGrazing { get; }

    /// <summary>Projects a point through the context camera.</summary>
    /// <param name="p">World-space position.</param>
    /// <returns>Screen-space position.</returns>
    public Vec2 Project(Vec3 p) => Camera.Project(p);
    /// <summary>Computes depth through the context camera.</summary>
    /// <param name="p">World-space position.</param>
    /// <returns>Depth in world units.</returns>
    public double Depth(Vec3 p) => Camera.Depth(p);
}
