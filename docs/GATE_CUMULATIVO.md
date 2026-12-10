# Gate cumulativo R24 — istruzioni operative

Ultima baseline automatizzata confermata dall’utente: R22 (361 casi attesi; TRX non ricevuto). Ultima evidenza TRX disponibile: R14 corretta B (303/303). R23 e R24 richiedono nuovo collaudo; non è necessario installare le release intermedie.

## 1. Build, test, XML

Estrarre il pacchetto in una directory nuova. Dalla radice del progetto, con .NET 10 SDK:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\validate.ps1 -XmlDocumentation
```

Ogni invocazione crea `artifacts/test-results/R24-<stamp>-<id>/`. Conservare `validation.txt` (transcript), `tests.trx`, `test-summary.json`, `resolved-packages.csv` (pacchetti risolti per progetto) e `gate-status.json` (esito e ultima fase raggiunta). I file delle fasi non raggiunte possono mancare. Sono inoltre prodotti `sdk.log`, `restore.log`, `build.log`, `tests.log` e, se richiesto, `build-xml.log` (output nativo stdout/stderr; le fasi non raggiunte possono mancare). La build ordinaria è una rebuild, per rendere visibili anche i warning di compilazione non incrementale. Il gate richiede total = executed = passed = 386, failed = 0 e codice di uscita zero. Un conteggio inatteso è un fallimento del gate, non necessariamente del codice; controllare discovery, filtri e runner prima di cambiare il valore atteso. Non distribuire transcript con percorsi personali senza revisione. Il passaggio XML può produrre CS1591 ancora attesi: distinguere commenti mancanti da riferimenti o parametri XML errati. Nessun warning è dichiarato risolto prima della compilazione.

## 2. Galleria

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-gallery.ps1
```

37 configurazioni morfologiche, 74 file SVG/DXF, log e `gallery.csv` aggiornato dopo ogni caso riuscito. `gallery-status.json` registra esito, attesi, completati e ultimo caso/fase; il CSV può essere parziale. Per estendere il gate: `-AllViews` (111 tavole) e `-AllSeeds` (333 tavole con entrambe le opzioni). Una galleria valida sintatticamente non garantisce qualità visiva. R05: latifoglie, R06: arbusti/rocce, R10: felci/fiori/agavi/cactus; controllare anche la resa delle conifere già approvate. Aprire SVG e DXF in strumenti reali e verificare scala, contorni, cavità, testi e tratteggio.

## 3. Desktop

```powershell
dotnet run --project src/ProceduralFlora.App -c Release
```

Seguire le prove R05–R12 in TESTING.md. Prima di prove di persistenza, chiudere l'app e fare backup di `latest-plates.json` e `preset-library.json`. Non usare i file personali come destinazioni di test. Priorità: cambio seed e vista ravvicinato, Grow/Stop, preset round-trip, export su file esistente, profili e controlli contestuali botanici.

## 4. Prestazioni e diagnosi

Usare tempi di CLI e `gallery.csv` solo come screening (includono avvio processo). Per un confronto R04/R14, usare lo stesso PC, Release, stessi seed e impostazioni; le morfologie cambiate rendono il confronto non equivalente per alcune famiglie. Ripetere casi lenti; raccogliere tipo/variante/seed/vista, impostazioni, log, tempi e numero di tratti. Audit G01–G07 in AUDIT_R13.md: non cambiare le soglie o il clipping senza un caso riproducibile.

## 5. Evidenze da riportare

- Output di validate e TRX, anche in caso di fallimento; eventuale lista warning XML.
- CSV e file della galleria che mostrano anomalie; screenshot della UI se necessario.
- Per errori di persistenza usare dati sintetici o rimuovere dati personali.
- Esito estetico separato dai test. Verificare il Modulor R18 (nero, due aperture, 2,26 m alla mano, interamente visibile). Confrontare BotanicalDetailed e DepthStudy con la stessa geometria e gli stessi parametri; il nuovo stile è sperimentale. Prima di introdurre aggregazione delle masse, esaminare gate e confronto grafico.

## Confronto R20

Eseguire `tools/review-gallery.ps1 -DrawingStyle ArchitecturalOutline` e confrontare con `-DrawingStyle BotanicalDetailed` e `-DrawingStyle DepthStudy` a parità di vista, seed e scala fisica. Usare `-AllViews` per verificare le rotazioni/proiezioni; la galleria usa azimuth 31, provare 0/90/180 nella UI per verificare le sovrapposizioni.

## Confronto R21

`tools/review-gallery.ps1 -DrawingStyle OrganicSketch -AllViews` confrontato con ArchitecturalOutline e BotanicalDetailed. Controllare le agavi in entrambe le varianti, ruotando la camera, con terreno attivo e disattivo, e crescita parziale. Per le ombre provare luce Sun e Drafting, shading attivo/disattivo, fill neutri facoltativi.

## Confronto R22

`tools/review-gallery.ps1 -DrawingStyle ArchitecturalEngraving -AllViews` confrontato con OrganicSketch, DepthStudy e BotanicalDetailed. Controllare orientamento dei tratti per massa, legno e pennacchi, ombre di contatto, separazione dei bordi, zone bianche e densità. Ruotare camera e luce separatamente. La galleria è strutturale: verificare visivamente anche a scala fisica identica.

## Confronto R23

`tools/review-gallery.ps1 -DrawingStyle FacetedSketch -AllViews` confrontato con ArchitecturalEngraving. Verificare contrasto fra facce, aperture, silhouette, eventuali linee doppie, densità dei segni e leggibilità delle masse posteriori. Controllare anche tempi e numero di tratti; nessun benchmark R23 ancora disponibile.

## Confronto R24

`tools/review-gallery.ps1 -PlanOnly -PlanStyle CrownAndBranches` (37 casi); ripetere per CrownOutline, BranchSkeleton, Stippled, BotanicalTexture, Inherit. Controllare anche Sheet con stile FacetedSketch in elevazione. Confrontare SVG/DXF, assi reali, silhouette e vuoti; annotazioni misurano il contenuto vegetale anche in modalità scheletrica.
