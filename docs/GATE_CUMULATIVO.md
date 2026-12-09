# Gate cumulativo R18 — istruzioni operative

Ultima baseline confermata: R14 corretta B (303/303 test, build e XML riusciti; galleria standard 37/37). R15 conserva tutti i sorgenti corretti e fissa Avalonia 11.3.23; modifica la raccolta dei log. R18 richiede nuovo collaudo; non è necessario installare le release intermedie.

## 1. Build, test, XML

Estrarre il pacchetto in una directory nuova. Dalla radice del progetto, con .NET 10 SDK:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\validate.ps1 -XmlDocumentation
```

Ogni invocazione crea `artifacts/test-results/R18-<stamp>-<id>/`. Conservare `validation.txt` (transcript), `tests.trx`, `test-summary.json`, `resolved-packages.csv` (pacchetti risolti per progetto) e `gate-status.json` (esito e ultima fase raggiunta). I file delle fasi non raggiunte possono mancare. Sono inoltre prodotti `sdk.log`, `restore.log`, `build.log`, `tests.log` e, se richiesto, `build-xml.log` (output nativo stdout/stderr; le fasi non raggiunte possono mancare). La build ordinaria è una rebuild, per rendere visibili anche i warning di compilazione non incrementale. Il gate richiede total = executed = passed = 311, failed = 0 e codice di uscita zero. Un conteggio inatteso è un fallimento del gate, non necessariamente del codice; controllare discovery, filtri e runner prima di cambiare il valore atteso. Non distribuire transcript con percorsi personali senza revisione. Il passaggio XML può produrre CS1591 ancora attesi: distinguere commenti mancanti da riferimenti o parametri XML errati. Nessun warning è dichiarato risolto prima della compilazione.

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
- Esito estetico separato dai test. Verificare il Modulor R18 (nero, due aperture, 2,26 m alla mano, interamente visibile). Non implementare nuovi stili prima della revisione del gate.
