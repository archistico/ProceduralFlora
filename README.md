# ProceduralFlora

**Draw nature with algorithms.** ProceduralFlora is a desktop application for creating architectural and botanical vector drawings of trees, shrubs, herbaceous plants and rocks. It brings the expressive linework of architectural landscape illustration into a reproducible procedural workflow: an editable three-dimensional plant, not a collection of pre-rendered tree symbols.

Inspired by [STANDARD Treedraw](https://standard.paris/en/projects/visualisation/treedraw/) and [fishdraw](https://github.com/LingDong-/fishdraw), the project aims to combine natural variation, coherent branch structure, delicate contours, selective hatching and the clarity of a hand-drawn architectural plate.

## A drawing language for landscape design

Choose a seed and a plant family, shape the crown and branches, and explore the result from different viewpoints. The same geometry supports elevation, plan and axonometric views; the drawing style determines how its surfaces are expressed. Growth, seasonal foliage and architectural scale figures help place a specimen in context. Vector output can be refined in CAD or illustration software without raster tracing.

<!-- BEGIN GENERATED PREVIEWS -->
| ArchitecturalOutline | ArchitecturalEngraving | CrownAndBranches |
| --- | --- | --- |
| ![Outline](docs/previews/style-ArchitecturalOutline.svg) | ![Engraving](docs/previews/style-ArchitecturalEngraving.svg) | ![Plan](docs/previews/plan-CrownAndBranches.svg) |

| Harmonic branches | Agave | Flower |
| --- | --- | --- |
| ![Branches](docs/previews/wood-harmonic-junctions.svg) | ![Agave](docs/previews/agave.svg) | ![Flower](docs/previews/flower.svg) |
<!-- END GENERATED PREVIEWS -->

*These six original R33A engine exports illustrate the classic drawing language. They are original classic engine examples. [Image provenance and regeneration](docs/README_PREVIEWS.md).*

## What you can create

| Family | Examples |
|---|---|
| Trees | Broadleaf crowns, conifers, cypress and palms |
| Shrubs and grasses | Rounded, spreading and flowering shrubs; grass blades and plumes |
| Botanical specimens | Ferns, flowering herbs, agave and cactus |
| Geological elements | Boulders, pebbles, stratified rocks and rock clusters |
| Landscape compositions | Trees combined with shrubs, grass and rocks |

The desktop editor offers seed-based variation, dimensions, branching, foliage, growth and seasonal controls, with presets and recent drawings. Drawing styles include ArchitecturalOutline, ArchitecturalEngraving, OrganicSketch, FacetedSketch, BotanicalDetailed and DepthStudy. Plan symbols and levels of detail support different drawing conventions. SVG and DXF are vector outputs; the desktop application also exports PNG.

## Two approaches to foliage

**Legacy** is the established classic engine and remains the default. **Legacy Enhanced** is opt-in for Broadleaf tree and the broadleaf tree in a composition: analytic O/I/T/L/Delta lobes fitted to the classic crown frame, using the original drawing pipeline and experimental analytic lobe illumination in Architectural Engraving. Select Foliage mass engine in the desktop FORM panel. Use Mass size and Foliage to tune the crown; Irregularity controls the proportion of non-oval masses. Enhanced remains an experimental option pending visual acceptance; the rejected LE10 dimensional hierarchy has been removed in LE11C2. See [handoff](docs/RIPRESA_NUOVA_CHAT.md) and [LE11C diagnostic review](docs/TESTING.md) for the isolated hierarchy ablation. The rollback is limited to the hierarchy method and its call; Windows validation and 24/24 rollback parity were reported passed. [LE11D1–F1 curved mass, crown, lighting, ink and orientation laboratories](docs/CURVED_MASS_LAB.md) are separate diagnostic tools, not a change to the production engine. LE11F1 was reported passed and its original 120 SVGs and diagnostic report were subsequently acquired and hash-verified in LE11G R1; [LE11G consolidation and staged integration plan](docs/LE11G_CONSOLIDAMENTO.md) separates verified evidence from visual decisions still open.

## Getting started

Built in C# on .NET 10 with Avalonia 11.3.23. The Core has no external package dependencies. Install the .NET 10 SDK and restore the solution's NuGet packages.

```powershell
dotnet run --project src/ProceduralFlora.App -c Release
```

Generate a vector drawing from the command line:

```powershell
dotnet run --project src/ProceduralFlora.Cli -c Release -- --type BroadleafTree --variant Spreading --seed "Quercolia ventosa" --view Sheet --drawingstyle ArchitecturalEngraving --planstyle CrownAndBranches --out tree.svg --dxf tree.dxf
dotnet run --project src/ProceduralFlora.Cli -- --help
```

## Project guide

| Topic | Documentation |
|---|---|
| Drawing language | [Styles and plan symbols](docs/DRAWING_STYLES.md) |
| Botanical geometry | [Enhanced geometry](docs/PIANO_LEGACY_ENHANCED.md), [branch morphology](docs/BRANCH_MORPHOLOGY.md), [leaf morphology](docs/LEAF_MORPHOLOGY_PLAN.md) |
| Technical design | [Architecture](docs/ARCHITECTURE.md), [local surface depth](docs/LOCAL_SURFACE_DEPTH.md), [diagnostics](docs/GEOMETRY_DIAGNOSTICS.md) |
| Current work | [Status](docs/STATUS.md), [roadmap](docs/ROADMAP.md), [audit](docs/AUDIT.md) |
| Reproducibility | [Testing and acceptance](docs/TESTING.md), [evidence](evidence/README.md), [research](docs/RESEARCH_R26.md) |

Generated drawings, galleries and validation logs belong in `artifacts/`. For attribution and redistribution considerations see [third-party notices](THIRD-PARTY-NOTICES.md). In particular, the supplied Modulor reference is retained for provenance; verify rights before public distribution.
