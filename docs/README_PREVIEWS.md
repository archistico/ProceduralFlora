# Anteprime pubblicate

I sei SVG del README sono output originali R33A, non modificati. Sono il riferimento del linguaggio grafico classico, non una preview del motore Enhanced corrente. Seed comune `Quercolia ventosa`, azimut 31°, Custom, Illustrative, auto-fit; la scala fisica tra immagini non è necessariamente identica.

| SVG | Argomenti specifici | SHA-256 |
|---|---|---|
| `style-ArchitecturalOutline.svg` | `--type BroadleafTree --variant Spreading --view Elevation --drawingstyle ArchitecturalOutline` | `3f948992b7c387d791f5f8c0c9eee2de51b18e97ebe73c8960f0f45478cd8368` |
| `style-ArchitecturalEngraving.svg` | `--type BroadleafTree --variant Spreading --view Elevation --drawingstyle ArchitecturalEngraving` | `27944b9a4f2003592b11a2b32910b27d5a99f5350a1a59345b9eccbfb1c7a443` |
| `plan-CrownAndBranches.svg` | `--type BroadleafTree --variant Spreading --view Plan --planstyle CrownAndBranches` | `7dba6b29733b09a23b355b6256b2705b77a5ba6fc5ec184ae5f5864fb6440d60` |
| `wood-harmonic-junctions.svg` | `--type BroadleafTree --variant Spreading --view Elevation --leafless --harmonicbranches --smoothjunctions` | `48e3892f86c1386cc2f224b599bc0be12554d0f0cf3958d2d6e3254cb2679552` |
| `agave.svg` | `--type Agave --variant OpenRosette --view Elevation --developingorgans --growth 0.65` | `cb3cc12c38bb757689dec731a7289ac30c1a3b38d23ce73127b7ad9cd72f1831` |
| `flower.svg` | `--type FloweringHerb --variant Daisy --view Plan --developingorgans` | `0125c61dacc7ab9ee97710b72f0ec50d2973a68538b0406a32ab2c15c7a8b616` |

## Generare i candidati reali

Dalla radice del progetto corrente, con .NET 10 SDK e PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\refresh-readme-previews.ps1
```

Lo script verifica il manifest della distribuzione, acquisisce le informazioni SDK, ricompila la CLI una volta e genera 24 SVG direttamente dal Core di questa checkout. Seed `Quercolia ventosa`, azimut 31°, fit automatico, profilo Custom, LOD Illustrative, salvo i parametri specifici registrati. Sei stili in elevazione, sei planimetrie, profondità locale, fill grigi, conifera, scheletri originali e sperimentali, agave, felce, capolino, tavola con Modulor, composizione. Per le due immagini LocalDepth verifica la modalità effettivamente attiva nel JSON diagnostico. Il confronto non usa scale fisiche identiche.

Output `artifacts/readme-previews-r34f-d-r1-<stamp>-<id>/`: `index.html` offline, `previews/` con SVG, `previews.csv` con argomenti, hash, conteggi e tempi, manifest sorgente `SOURCE-MANIFEST.sha256`, SDK/build e log CLI, diagnostica, `status.json`, `MANIFEST.sha256`, `README-snippet.md` (solo dopo generazione completa). Se fallisce, conservare anche il report parziale. Nessuna immagine viene pubblicata automaticamente e nessun file della distribuzione viene alterato.

## Pubblicazione dopo revisione

Aprire `index.html`, controllare le immagini e inviare lo ZIP della cartella generata. Per la prossima release copiare solo gli SVG selezionati in `docs/previews/`, sostituire il blocco delimitato `BEGIN GENERATED PREVIEWS` / `END GENERATED PREVIEWS` nel README con lo snippet revisionato, aggiornare manifest e verificare i link. Il CSV e i log restano evidenze di lavorazione in artifacts, non in docs. Se una figura non è convincente, cambiare seed/parametri nel generatore e ripetere; non ritoccare a mano il disegno e chiamarlo rendering del motore. Non distribuire la figura Modulor senza verifica dei diritti. SVG è preferito al PNG per fedeltà vettoriale; animazioni/screenshot UI richiedono un collaudo dedicato e non sono generati in questa fase.

I 24 candidati R33A furono verificati da output, report e manifest; sei sono conservati nel pacchetto operativo. Gli altri non sono necessari al README. La rigenerazione corrente richiede il runtime e una nuova revisione visiva, non è stata effettuata in R34F-D-R1.
