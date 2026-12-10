# Procedural Flora

Procedural line drawings of **trees, shrubs and rocks** in C# / .NET 10, with an Avalonia desktop UI.
Port and extension of STANDARD's *Procedural Tree Generation* (treedraw), in the spirit of
Lingdong Huang's [fishdraw](https://github.com/LingDong-/fishdraw).

Every drawing is pure vector: polylines with hidden-line removal, ready for screen, SVG (plotter) and DXF (CAD).

![the nine variants of the STANDARD page](docs/variants.png)

![samples](docs/samples.png)

![sheets](docs/sheets.png)

![optional shadow fills](docs/fills.png)

![seasons](docs/seasons.png)

![growth](docs/growth.gif)

## R24 - independent plan symbols

Choose `--planstyle CrownOutline`, `CrownAndBranches`, `BranchSkeleton`, `Stippled`, `BotanicalTexture` or the default `Inherit`. The plan panel of a sheet is independent of its elevation drawing style. The woody symbols preserve the actual projected foliage boundaries; branch diagrams show generated axes rather than invented radial spokes. Other organ families retain their botanical outlines. R23 and R24 await cumulative validation (386 expected cases). See [R24 audit](docs/AUDIT_R24.md).

## R23 - faceted sketch

`FacetedSketch` adds three to five projected graphical facets to eligible foliage masses and sprays, keeping their original fine outline and depth order. Tone is sampled from the R22 lighting/contact model; hatch lines and selective seams are clipped to the actual organic polygon. Small/unsuitable regions fall back to engraving. The full requested texture density and optional neutral shadow fills remain available. Select `--drawingstyle FacetedSketch` or the desktop drawing-style selector. R22 tests passed per user confirmation (361 expected); R23 has 374 expected tests, pending execution. See [R23 audit](docs/AUDIT_R23.md).

## R22 - architectural engraving

`ArchitecturalEngraving` uses geometry-aligned local hatch layers, contact shading and the full requested texture density. Continuous silhouettes and individual visible mass boundaries are preserved. Select with `--drawingstyle ArchitecturalEngraving` or the desktop style selector. See [R22 audit](docs/AUDIT_R22.md). 361 cumulative cases expected and passed per user confirmation of R22 (no TRX supplied).

## R21 - organic sketch and grounded agaves

`OrganicSketch` retains R20 spatial grouping and continuous silhouettes, and adds selective tonal hatching with world-space contact proximity on colonization foliage and layered conifer sprays. Texture density is 75% of the requested value; shading, cast shadows and neutral solid fills remain user-controlled. Both agave variants now anchor every leaf at a common ground origin while preserving seeded tip positions. R20 tests passed per user confirmation; 348 cumulative cases expected in R21. See [R21 audit](docs/AUDIT_R21.md).

## R20 - architectural outline

`ArchitecturalOutline` groups nearby organic foliage masses in world space while preserving their individual projected polygons, depth keys and occluders. Only the internal seam against the immediately visible rear member of the same group is omitted. Continuous silhouette, no tonal shading or cast shadows, 45% of the requested texture density, retained structural detail. Independent organs and non-organic families are not grouped. Use `--drawingstyle ArchitecturalOutline` or select it in DRAWING. R19 tests passed per user confirmation; 334 cumulative tests expected in R20. See [R20 audit](docs/AUDIT_R20.md).

## R19 - drawing-style foundation and depth study

`BotanicalDetailed` remains the default. The opt-in `DepthStudy` preserves generated geometry and explicitly distinguishes visible internal foliage borders from silhouettes (SVG 0.28 vs 0.35 mm), and strengthens partial shadows computed in world/light space. It does not impose a depth-based darkening, merge masses or suppress fine texture. Preview, SVG, DXF and PNG use the shared semantic stroke policy; Plotter may override pen widths and CAD may disable shading. History and presets read older snapshots as BotanicalDetailed. `--drawingstyle DepthStudy` selects the experimental style; `tools/review-gallery.ps1 -DrawingStyle DepthStudy` creates its comparison gallery. See [R19 audit](docs/AUDIT_R19.md) and [style contracts](docs/DRAWING_STYLES.md). 322 expected test cases; tests passed per user confirmation, visual validation pending.

## R18 - accurate Modulor and architectural style study

The optional elevation figure now preserves the supplied SVG silhouette and its two holes at real scale (2.26 m to the raised hand). Preview/PNG and SVG use black; DXF exports its three closed contours. The Plotter profile omits it. Pre-R17 presets/history remain readable. See [R18 audit](docs/AUDIT_R18.md) and [architectural drawing style study](docs/DRAWING_STYLES.md). 311 expected test cases; runtime and visual validation pending.

## R17 - optional scale figure

R17 adds an optional black Le Corbusier / Modulor scale figure beside elevation views so the user can read the scale of the plant immediately. The control is exposed as a desktop checkbox and a `--figure` CLI flag and is persisted with history and library presets. It is ignored in plan and axonometric views and disabled in growth-series plates.

## R16 - neutral solid shadows

R16 changes only the visual treatment of solid shadows: fills remain below all linework and now use a dedicated neutral grey instead of ink black. The change is applied consistently to the Avalonia preview/PNG path and to SVG export. No geometry, hidden-line, seed or export-profile logic changes. Execution and visual approval remain pending.

## R15 - corrected baseline and validation logs

The user-corrected R14 baseline passed 303/303 tests, an XML documentation rebuild, and the 37-case standard vector gallery. R15 preserves all corrected C# files, pins the four direct Avalonia references to 11.3.23, and records native build and test output separately. R15 itself has not yet been executed. Visual quality, GUI and CAD import checks remain separate. See [status](docs/STATUS.md), [R15 audit](docs/AUDIT_R15.md) and [cumulative validation](docs/GATE_CUMULATIVO.md).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\validate.ps1 -XmlDocumentation
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-gallery.ps1
```

Optional `-AllViews -AllSeeds` expands the gallery. Historical evidence is preserved in `docs/evidence/R14_CORRETTO_B/`. The sample images above predate the current generator.

## R10 - individual botanical organs

New families: `Fern` (Arching, Upright), `FloweringHerb` (Daisy, Clustered), `Agave` (OpenRosette, CompactRosette), `Cactus` (Columnar, Paddle). All also support seed-selected Auto. Individual 3D organs project into the existing vector pipeline. The UI shows applicable form controls, and history, preset library and export profiles accept the new families. Original compositions retain their R09 family distribution. See [R10 contract](docs/PIANO_R10.md) and [testing](docs/TESTING.md). R05–R12 are covered by the corrected R14 cumulative test run; visual checks remain separate.

## R09 - export profiles

See [status](docs/STATUS.md), [roadmap](docs/ROADMAP.md), [testing](docs/TESTING.md),
[continuous silhouette plan](docs/PIANO_R02.md), [conifer redesign](docs/PIANO_R03.md), [R04 geometry contract](docs/PIANO_R04.md), [R05 broadleaf contract](docs/PIANO_R05.md) and [changelog](CHANGELOG.md).
Continuous silhouette remains the default. R03 replaces circular conifer tiers with individual curved branches. The original example images above are pre-R02 examples, not current renders. R02 and R03 tests passed according to the user; R03 conifer appearance was approved. R04 shares interval-based clipping throughout the Core and exports explicitly closed DXF polylines with group 70 bit 1. R04 tests passed according to user confirmation. R05 fits asymmetric lobed foliage to the branch-tip groups of broadleaf trees; conifer and other non-broadleaf generation paths are retained. R05 is covered by the corrected R14 automated gate; visual review remains open. R06 applies the organic forms to shrubs and improves rock morphology, protected outlines and layers. R07 adds latest-request ownership, cooperative cancellation, bounded growth rendering, versioned full plate history and further XML documentation. R08 adds a collapsible PRESET LIBRARY panel with named snapshots, family/favorite filters, explicit load/update/remove and JSON merge/export. R09 adds export-only Custom, CAD, Plotter, Illustration and ArchitecturalPlate profiles, ISO SVG paper choices and fixed print scale; PNG stays the current preview. R05–R12 are covered by the corrected R14 cumulative test run; visual checks remain separate. See [R09 contract](docs/PIANO_R09.md). Direct Avalonia references are pinned in R15; no new dependencies. See [R08 contract](docs/PIANO_R08.md). See [R07 contract](docs/PIANO_R07.md), [R06 contract](docs/PIANO_R06.md) and [XML documentation standard](docs/XML_DOCUMENTATION.md).

## Solution layout

| Project | Content | Dependencies |
|---|---|---|
| `ProceduralFlora.Core` | generators, geometry, hidden lines, SVG/DXF export | none |
| `ProceduralFlora.App` | Avalonia 11.3 desktop app | Avalonia, Core |
| `ProceduralFlora.Cli` | command line batch generator (`flora`) | Core |
| `ProceduralFlora.Tests` | geometry, deterministic generation, outlines and exports | xUnit, Core |

```
dotnet run --project src/ProceduralFlora.App
dotnet run --project src/ProceduralFlora.Cli -- --type Composition --view Plan --seed "Hortus amoenus" --out plate.svg --dxf plate.dxf
dotnet run --project src/ProceduralFlora.Cli -- --type ConiferTree --variant Tiered --view Sheet --stacked --foliage 0.3 --out cedar.svg
dotnet run --project src/ProceduralFlora.Cli -- --type PalmTree --variant Fan --view Sheet --stacked --fills --out fan.svg
dotnet run --project src/ProceduralFlora.Cli -- --type BroadleafTree --variant Round --profile ArchitecturalPlate --paper A3 --out sheet.svg
dotnet run --project src/ProceduralFlora.Cli -- --type Pebble --profile Cad --scale 50 --out stone.svg --dxf stone.dxf
dotnet run --project src/ProceduralFlora.Cli -- --help
```

## Elements

| Type | How it is built |
|---|---|
| **Broadleaf tree** | Skeleton grown by *space colonization* (3D attractors inside a noisy crown envelope: round, oval, columnar, plus spreading, conical, umbrella, weeping, irregular). Thickness by the *pipe model* (`r^n = Σ r_child^n`). Twig tips clustered with k-means into foliage masses. Each mass uses an oriented ellipsoidal frame and overlapping lobes fitted to the branch tips; projected leaf fringe and internal marks add fine detail. |
| **Conifer** | Individual curved radial branches with tapered lobed foliage sprays in irregular whorls. **Conical**: wide, overlapping, drooping sprays taper towards the top. **Spire**: narrow crown with short ascending sprays. **Tiered**: widely spaced asymmetric branches with visible tapered wood. All views project the same 3D spray surfaces, with fine grouped needle fringes and oriented needle marks. |
| **Pine** | Space colonization with a tall bare trunk and an umbrella or irregular crown of flat, jagged needle pads. |
| **Cypress** | Narrow pointed column of many small, vertically elongated masses. |
| **Palm** | **Coconut**: slender curved ringed trunk, long arching pinnate fronds, coconuts. **Date**: straight thick trunk covered by a lattice of leaf bases (offset zig-zag rows), dense sphere of stiff fronds. **Fan** (Washingtonia): very tall slender trunk, palmate fan leaves (segments, notches and ribs) and a hanging skirt of dead leaves. Pinnate fronds are drawn as in the STANDARD plates: a sawtooth running base → tip → next base, every leaflet being a tooth, with a sparse herringbone. |
| **Rounded / spreading / flowering shrub** | Same space-colonization engine with several stems, a low dome envelope, fine organic masses and optional flowers. |
| **Grass tuft** | Fan of arching tapered blades, optional feathery plumes. |
| **Boulder** | 3D convex hull of an asymmetrically weathered ellipsoid cut by random *fracture planes*: flat facets are hatched, rounded parts stippled, and facet-local cracks may branch. |
| **Pebble** | Smooth hull, stippling only. |
| **Stratified rock** | Boxy body with a flat top, strata lines (plane/facet intersections), hatching parallel to the beds. |
| **Rock cluster / Composition** | Several elements placed without overlap; a composition is a tree with shrubs, grass and rocks around it. |

### Variants and sliders (as on the STANDARD page)

| Type | Variants (`GenerationSettings.Variant`, CLI `--variant`) |
|---|---|
| Broadleaf tree | **Round, Oval, Columnar** (+ Spreading, Conical, Umbrella, Weeping, Irregular) |
| Conifer | **Conical, Spire, Tiered** |
| Palm | **Coconut, Date, Fan** |
| Pine / shrubs | Umbrella, Irregular / Round, Spreading |

`Auto` lets the seed choose. The seven sliders of the page are 0..1 values, 0.5 being the species as drawn by its seed:

| Slider | Broadleaf, shrubs, pine, cypress | Conifer | Palm | CLI |
|---|---|---|---|---|
| **Clear trunk** | height of the crown base | height of the lowest tier | trunk length vs fronds | `--cleartrunk` |
| **Crown width** | crown diameter | tier radius | frond / fan length | `--crownwidth` |
| **Wood thickness** | trunk and branch radius (pipe model base) | trunk and branch radius | trunk radius | `--wood` |
| **Foliage** | airy (masses left out, limbs visible) ↔ full | spray width and exposed branch bases | leaflets / fan segments | `--foliage` |
| **Mass size** | few big masses ↔ many small ones | spray thickness | leaflet length | `--masssize` |
| **Irregularity** | see below | wind, attachment and reach variation | S-curve, broken fronds | `--irregularity` |
| **Branch density** | attractors (more, finer branches) | number of tiers | number of fronds / fans | `--branches` |

Height and leaf-texture size remain as extra multipliers (`--height`, `--leaf`).

**Irregularity** (0..1) controls how far each individual departs from the textbook form of its species:
multi-lobed and asymmetric crown envelopes, pruned sides, leaning or forked trunks, lobed foliage masses with
uneven leaf clusters and notches (broadleaf, pine, cypress, shrubs); wind-swept sides, irregular whorl heights and rotations, asymmetric branch reach (conifers); S-curved trunks and broken fronds (palms); extreme proportions (rocks);
grouped companions (compositions).

All randomness is seeded: **the same seed and parameters reproduce the drawing within the same generator version** (R03 intentionally changes the conifer morphology; R04 may correct visible clipping fragments; R05 intentionally changes broadleaf foliage; R06 changes shrubs and rocks). Random seeds are invented
Latin binomials (they do not refer to real species).

## Views and plates

| View | Content |
|---|---|
| Elevation / Plan / Axonometric | single views at any azimuth; in plan the masses are spread over the crown disc with gaps that reveal the branches and the cast shadow, and lower masses read darker |
| **Elevation + plan (sheet)** | the classic architectural tree sheet: elevation and plan side by side with captions, or **stacked** as in the STANDARD plates (plan under the elevation, on the same vertical axis: `RenderOptions.Layout = SheetLayout.Stacked`, CLI `--stacked`) |
| **Growth series** | the same individual at 2–8 stages of growth (I, II, III...) on one ground line, with heights |

Dimensions (overall height, crown spread, plan extents), a graphic scale bar and a north arrow are added
automatically (`RenderOptions.Dimensions`). Texts are real text objects: `<text>` in SVG, `TEXT` entities in DXF.

**Growth** (`RenderOptions.Growth`, 0..1): space-colonization plants regrow from their own skeleton — the growth
front advances along the branches (distance from the root), the pipe model is recomputed on the young skeleton,
foliage masses bloom when the front reaches them, and the whole plant is scaled from a young size to the adult one.
Other elements are scaled around their base. The app animates it (▶ Grow, frames rendered in parallel);
the CLI exports frames with `--growframes`.

**Seasons** (`RenderOptions.Season`): deciduous plants get blossoms and airier crowns in spring, sparse crowns
with falling leaves and a litter of leaves on the ground in autumn, bare branches in winter. Pines, cypresses,
conifers, palms and about half of the shrubs are evergreen. Young plants have a juvenile form
(shorter clear bole, crown starting lower).

The app keeps the **latest plates** between sessions (only the settings are saved, in
`%AppData%/ProceduralFlora/latest-plates.json`; plates are regenerated from their seed).

## Rendering pipeline

1. Each element emits `DepthItem`s already projected by an orthographic `Camera`
   (elevation, plan, axonometric, any azimuth). An item = strokes + occluding outlines + depth.
2. `FoliageOutlines.Resolve` classifies the projected foliage edges per element in ContinuousSilhouette mode before growth scaling.
   External boundaries retain exact source geometry; internal edges can be styled. `Drawing.Compose` sorts items back to front; every item first clips away the existing strokes that fall
   inside its outlines (vector hidden-line removal, port of fishdraw's `clip`), then adds its own strokes.
3. Light and volume (`ShadowCasters`, `Shading.Hatch`):
   - **drafting light** (default, `LightMode.Drafting`): as in the STANDARD plates the light comes from the upper
     left at 45° in *every* view, so the lower right of every volume is in shadow, in elevation as in plan; plan
     shadows are cast by a steeper light, a short way towards the lower right. `LightMode.Sun` uses one physical
     sun (`RenderOptions.Light`) for all views;
   - every point of a foliage mass is lifted back onto its 3D sphere, every point of a trunk or limb onto its
     cylinder, every point of a conifer spray onto its needle mat; the normal is lit by Lambert's law;
   - all elements register soft, porous shadow casters (foliage spheres, branch capsules, sprays, rocks), indexed
     in light space: masses shade the masses below them, crowns shade trunks, shrubs and rocks standing underneath;
   - foliage deep inside the crown is darker, and a dense *crown core* placed at the depth of the crown centre
     shows only through the gaps between the masses;
   - the resulting tone (0 paper .. 1 black) is sampled once on a grid (`Hatching.ToneField`) and rendered in one
     of two styles: **dashed** (default, `HatchStyle.Dashed`, the STANDARD technique) — single-direction "/" lines
     broken into dashes whose share of the line grows with the tone, with interleaved extra lines in the deepest
     shadows — or **engraving** (`HatchStyle.Engraving`): single, doubled, crossed and doubled-crossed layers;
   - optional **shadow fills** (`RenderOptions.ShadowFills`, threshold `FillThreshold`): the zones whose tone
     exceeds the threshold are extracted as polygons (marching squares on the tone field) and filled with ink;
     cast shadows get a light grey fill. Strokes are hidden geometrically, fills by the painter's algorithm: each
     object paints its surface in paper colour over the fills behind it, and all strokes are drawn on top. Fills
     are written to SVG (a `Fills` layer under the pens), screen and PNG; the DXF keeps the hatching only;
   - rocks: Lambert hatching on fracture facets, stippling on rounded surfaces, plus cast shadows;
   - *lost edges*: in `ContinuousSilhouette` (default), only internal foliage outlines may be interrupted.
     `ClosedOutlines` disables artistic interruption; `ArtisticLostEdges` retains the R01 algorithm.
     All modes retain foreground occlusion. CLI: `--outline ContinuousSilhouette|ClosedOutlines|ArtisticLostEdges`,
     with `--lost 0.5` for intensity. For exact legacy behavior select ArtisticLostEdges explicitly.
4. Cast shadows (plan and axonometric): every element emits shadow polygons on the ground along the light direction;
   the union is hatched with a point predicate (fishdraw's `binclip`), so no polygon boolean is needed. With the
   dashed style plan shadows are hatched with horizontal lines, as in the STANDARD plates; plans also get the
   small centre cross that marks the trunk.
5. Hatch density is scaled with the scene size, so a pebble and a tree have the same density on paper.

Units: **1 world unit = 10 cm**. DXF is written at real scale in metres (R12, one layer per stroke kind);
SVG is an A4 plate in millimetres (turned to portrait for tall plates) with one Inkscape layer per pen and strokes
reordered to reduce plotter travel.

## Adding a new element

Derive from `SceneElement`, implement `Emit` (project with `ctx.Project`, put strokes and occluders in
`DepthItem`s) and `EmitShadows`, then register it in `FloraFactory`. Geometry helpers are in
`ProceduralFlora.Geometry` (`Clip`, `Hatching`, `Shapes.LeafyOutline`, `PolyOps.Tube`, `ConvexHull3D`, ...).

## App

- Element type, variant (the nine STANDARD variants and the extra crowns), seed (any text) and "Generate a new plant".
- View: elevation, plan, axonometric, elevation + plan sheet, growth series; rotation around the vertical axis;
  growth stage; dimensions on/off.
- Form: the seven STANDARD sliders (clear trunk, crown width, wood thickness, foliage, mass size, irregularity,
  branch density), height, leaf texture size, rock roughness, companions.
- Season (spring, summer, autumn, winter).
- Drawing: hatching style (dashed / engraving), light (drafting / sun), shading, solid shadow fills and their
  threshold, stacked sheet, shadows, ground line, outline style, lost edges intensity, hatch density, texture marks.
- ▶ Grow (growth animation) and ▶ Plot (strokes drawn one by one), zoom with the wheel, pan by dragging, double click to fit.
- Export SVG, DXF and PNG (A4 at 300 dpi); strip of the latest plates.

## Credits

See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md): geometry utilities adapted from fishdraw by
Lingdong Huang (MIT).
