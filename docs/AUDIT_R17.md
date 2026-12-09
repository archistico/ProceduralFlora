# Audit R17

Incremento mirato alla leggibilità della scala nelle viste in elevazione.

## Obiettivo

- aggiungere una figura umana opzionale vicino alla pianta per fornire una scala immediata;
- renderla attivabile/disattivabile da checkbox;
- mantenerla persistente in cronologia e preset e disponibile in CLI;
- limitarla alle elevazioni e ai sheet, evitando le growth series.

## Ambito applicativo

File applicativi modificati:

- `src/ProceduralFlora.Core/Rendering/Camera.cs`
- `src/ProceduralFlora.Core/Rendering/Drawing.cs`
- `src/ProceduralFlora.Core/Scene/Annotations.cs`
- `src/ProceduralFlora.Core/Scene/Scene.cs`
- `src/ProceduralFlora.Core/Export/SvgExporter.cs`
- `src/ProceduralFlora.Core/Processing/PresetLibraryStore.cs`
- `src/ProceduralFlora.App/Controls/PlatePainter.cs`
- `src/ProceduralFlora.App/ViewModels/MainViewModel.cs`
- `src/ProceduralFlora.App/Views/MainWindow.axaml`
- `src/ProceduralFlora.Cli/Program.cs`

File di test/documentazione aggiornati:

- `tests/ProceduralFlora.Tests/PresetLibraryTests.cs`
- `tests/ProceduralFlora.Tests/PlateHistoryTests.cs`
- `CHANGELOG.md`
- `README.md`
- `docs/STATUS.md`
- `docs/ROADMAP.md`

## Note

- Nessuna modifica ai generatori botanici o alla geometria delle piante.
- Nessuna modifica all'algoritmo delle ombre o alle annotazioni di quota esistenti.
- La silhouette umana è una costruzione vettoriale interna semplificata, ispirata alla posa del Modulor, non una rasterizzazione dell'immagine di riferimento.
