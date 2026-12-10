# Changelog

## R24 — 2026-12-10

- Independent plan conventions: Inherit, CrownOutline, CrownAndBranches, BranchSkeleton, Stippled, BotanicalTexture. Actual projected organic boundaries, structural branch axes for colonization plants and layered conifers, clipped stipple strokes, original organs for unsupported skeletons. Plan-only, including Sheet plan panel; no morphology changes.
- Desktop selector, CLI `--planstyle`, optional version-one JSON field, export policy and plan-only gallery. 12 new Fact tests, 386 expected; R23/R24 execution pending.

## R23 — 2026-12-10

- R22 automated tests passed per user confirmation (361 expected; TRX not supplied). Add FacetedSketch: projected Voronoi support cells inside the original foliage boundary, sampled lighting/contact, local hatch directions and selective seams. Preserve botanical geometry, depth ownership, original occluders and requested texture density. Small/unsuitable foliage and other regions retain engraving treatment.
- Add 13 Fact tests (374 expected), UI/CLI/gallery integration and XML contracts. No dependency or persistence schema changes. Build, automated tests and visual approval pending.

## R22 — 2026-12-10

- Add ArchitecturalEngraving: geometry-aligned hatch orientation, four tonal layers, contact shading and full requested texture density. Preserve individual volumes, existing occlusion and classified boundaries. UI/CLI/gallery integration, no new persistence fields or dependencies.
- Add 13 cases (361 expected), XML contracts and visual review instructions. R21 and R22 execution pending.

## R21 — 2026-12-10

- R20 tests passed per user confirmation (334 expected; no TRX). Add OrganicSketch with grouped foliage, continuous fine boundaries, selective tone mapping and world-space proximity to other porous casters. Preserve prior style policies and user shading switches.
- Anchor agave leaves to ground in both variants, retain seeded tips, clamp sampled leaf geometry below ground. Applies to every style.
- Fourteen new regression cases (348 expected), UI/CLI/gallery and XML contracts updated. Build, tests and visual validation pending.

## R20 — 2026-12-10

- R19 tests passed per user confirmation (322 expected; TRX not supplied).
- Add ArchitecturalOutline: complete-link world-space grouping of organic foliage and omission of same-group visible internal seams; preserve occluders, depths, silhouettes and morphology. No tonal shading, sparse adjustable texture, UI/CLI/gallery integration. 12 new Fact, 334 expected; R20 execution pending.

## R19 — 2026-12-10

- Add independent drawing-style selection (BotanicalDetailed default, experimental DepthStudy), shared shadow contrast curve and classified internal-boundary pen category. Preserve morphology, existing occlusion and generator code. Older snapshots default to BotanicalDetailed; CLI/UI/export profiles share style selection.
- Add 11 xUnit cases (322 expected), gallery style parameter and depth/realism design contract. Static checks only; R14 corrected B remains the last executed gate.

## R18 — 2026-12-10

- Replace R17 approximate scale figure with the exact polygon rings from the supplied SVG (one exterior, two apertures). Calibrate raised-hand height to 2.26 m; ground, black fill, bounds, sheet placement, PNG/SVG and DXF contours. Preserve old v1 histories and presets lacking ShowScaleFigure (defaults off). Plotter omits the figure.
- Add eight regression cases (311 expected), synchronize validation release labels and record architectural drawing style design requirements. No botanical generator or shading algorithm changes. Runtime and visual validation pending.

## R17 — 2026-12-09

- Add an optional Le Corbusier / Modulor scale figure beside elevation views to give a human reference for tree height. The figure is toggled by a desktop checkbox, persisted in history and presets, and exposed in the CLI through `--figure`.
- The figure is emitted as a dedicated black fill and appears only in elevation views and sheets; growth-series plates explicitly disable it to avoid repetition.
- No changes to geometry generation, dimensions, clipping or export profiles.

## R16 — 2026-12-09

- Visual-shadow adjustment only: keep every solid shadow fill under the linework and render it with a neutral grey instead of ink black. Apply the change consistently to the Avalonia preview/PNG path and to the SVG exporter.
- No geometry, hidden-line, seed, export-profile or test changes. Execution and visual approval pending.

## R15 — 2026-12-09

- Adopt user-corrected R14 B source and preserve original validation evidence (303/303 tests, XML build, 37 gallery cases and 74 verified vector hashes). Preserve all corrected C# source bytes, including the JSON exception test and XML documentation additions.
- Pin the four direct Avalonia references to resolved version 11.3.23. Capture native SDK, restore, rebuild, test and XML rebuild logs separately from the transcript. No new tests or generator changes. R15 execution pending; warning-free status and visual review not established.

## R14 — 2026-12-09

- Pre-validation only: strict TRX counter gate, per-run transcript and package-version inventory, incremental gallery CSV and final status; additional XML contracts for internal geometry records and small helpers. No executable C# or xUnit changes, 303 expected cases. PowerShell/.NET execution pending. Post-validation stabilization moves to R15.

## R13 — 2026-12-09

- Documentation-only consolidation: XML contracts for palm generation, spatial hash, shadows, annotations, hatching and view-model bindings. Static geometric audit G01–G07 and consolidated local gate. No executable source or test changes; 303 expected cases, cumulative execution pending. R14 reserved for post-validation stabilization.

## R12 — 2026-12-09

- Share lexical export path validation across desktop and CLI; reject duplicate SVG/DXF targets and active data files. Reject incomplete or duplicate-key version-one history snapshots; validate legacy entries before applying the existing display cap. Preserve the history schema and legacy defaults.
- Extend XML documentation for the preview control, MVVM commands, startup, vector operators and preflight tests. Fourteen new regression cases (303 expected); R05–R12 cumulative validation pending. No new dependencies or generator changes.

## R11 — 2026-12-09

- Harden DXF group-value text and SVG XML escaping; bound history reads/writes; protect active data paths and handle desktop export overwrite/error cases. Perimeter-only plotter grid traversal with identical visitation order.
- Extend XML documentation; add optional compiler XML audit and 37-configuration gallery with structural checks, hashes and timing logs. Seven new regression cases (289 expected); R05–R11 cumulative validation pending. No botanical morphology changes.

## R10 — 2026-12-09

- Four individual-organ botanical families: fern, flowering herb, agave and cactus; two explicit variants each. Three-dimensional organ geometry, protected projected outlines, vector details, shading and ground shadows. Existing enum ordinals and composition sampling preserved.
- Factory, CLI help, desktop family filters and context-sensitive form controls; no new dependencies or persistence schema. XML documentation, 45 explicit new test cases and four additional existing AllTypes rows (282 expected). R05–R10 cumulative build and visual validation pending.

## R09 — 2026-12-09

- Shared export-only Custom, CAD, Plotter, Illustration and ArchitecturalPlate policies, ISO SVG page sizes, optional fixed print scale with overflow rejection, scale caption and per-pen plotter sorting. DXF remains real-scale R12; PNG unchanged.
- CLI, batch, desktop export controls and snapshot-based asynchronous vector export, independent of history/presets. Cooperative cancellation during serialization.
- XML documentation extended; 29 new xUnit cases (233 expected), comparison script and Custom/R08 hash gate. R05–R09 cumulative build, test, rendering and UI validation pending. No morphology changes.

## R08 — 2026-12-09

- Permanent named preset library with independent GUIDs, favorites, family filters, explicit save/load/update/rename/remove and a collapsible desktop panel.
- Version-one portable JSON, complete field validation, bounded imports, merge without overwriting existing IDs, selected/all export, independent on-disk file and temporary-file replacement.
- Extended XML documentation; 27 additional xUnit cases (204 expected). R05–R08 cumulative build, test and UI validation pending. No changes to geometry or rendering algorithms.

## R07 — 2026-12-09

- Latest-request-wins coordinator preserves pending geometry invalidation across drawing-only requests; cancellation checkpoints in Core and guarded UI commits. Foreground workers serialized, growth/series parallelism capped at two.
- Versioned history stores generation, camera and drawing settings; legacy read, atomic replacement, update existing slots, pending-thumbnail guard, clear/close cancellation. No new layout or generator morphology.
- Extended XML documentation; 25 additional cases (177 expected), R05–R07 cumulative validation pending.

## R06 — 2026-12-09

- R05 collaudo differito su richiesta utente; R04 ultima baseline con test confermati.
- Organic foliage for three shrub families, smaller leaf marks and varied proportions. Weathered asymmetric rock hulls, protected projected outlines, secondary fractures and continuous per-facet strata.
- XML documentation standard and first tranche across Core and App; no executable UI changes.
- 19 additional xUnit cases (152 expected); one R05 activation assertion revised for shrub support. Cumulative build/tests, visual and performance checks pending.

## R05 — 2026-12-09

- R04 test ok secondo conferma utente (109 previsti).
- Fit of broadleaf foliage from branch-tip groups: oriented ellipsoidal frames, asymmetric lobes, hierarchical size, varied leaf fringe, internal detail and projected shading. Skeleton and R02/R04 geometry engine retained.
- New form enabled only for broadleaf factory; conifer R03 preserved. Broadleaf seed morphology changes across R04/R05; compositions containing broadleaf trees may change.
- 24 new xUnit cases (133 expected), added comparison script and optional unchanged-family export hash gate. Build, tests, visual and performance checks pending.

## R04 — 2026-12-09

- R03 tests and conifer appearance approved by user.
- Share interval-based clipping between ordinary strokes and classified foliage boundaries; resolve tangencies, collinear overlap, repeated vertices, near-parallel crossings and closed-path seam.
- DXF R12 exports explicit closed paths with group 70 bit 1, omitting duplicate closing vertex; retain real gaps and increase coordinate precision to nine decimals in metres.
- 30 new xUnit cases, 109 expected cumulatively. Added R03/R04 comparison script. No generator, UI or dependency changes. Local build, tests, visual and performance checks pending.

## R03 — 2026-12-09

- R02 tests all passed according to user confirmation. Prioritize conifer morphology after user visual feedback.
- Replace ring tiers with curved 3D radial branches, lobed sprays, finer needles and visible supporting wood where exposed. All outline modes retained; other generators unchanged.
- Add 16 xUnit cases (79 expected total) and a reproducible R02/R03 comparison script. R03 tests and visual approval subsequently confirmed by user.
- Reorder roadmap: robustness/DXF R04, broadleaf crowns R05. Conifer seed geometry intentionally changes across R02/R03.

## R02 — 2026-12-09

- Implemented ContinuousSilhouette (default), ClosedOutlines and ArtisticLostEdges in Core/App/CLI.
- Exact-edge foliage union boundary classification and robust occlusion for classified strokes only; no convex hull or rasterization.
- Added 27 cases (63 expected overall), updated validation and three-style comparison script.
- Original examples, generation settings and dependencies retained; build, xUnit, visual and performance validation pending.

## R01A — 2026-12-09

- Corretti due avvisi xUnit2031 usando Assert.Single con predicato; stessi criteri di verifica e 36 casi previsti.
- Build R01 riuscita sul PC utente (2 avvisi, nessun errore); esito test non comunicato. R01A da ricompilare e collaudare.

## R01 — 2026-12-09

- Aggiunta suite xUnit con 36 casi previsti, integrata nella soluzione.
- Aggiunti script PowerShell per integrità, build, test e confronti grafici originali.
- Definita roadmap e specifica della modalità Continuous Silhouette.
- Conservati integralmente i sorgenti applicativi e gli asset originali.
- Collaudo .NET e visuale pendente; nessuna modifica al rendering o alle dipendenze Avalonia.
