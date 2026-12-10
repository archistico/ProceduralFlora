# Collaudo R24

Punto di ingresso: `GATE_CUMULATIVO.md`. R14 corretta B ha superato 303/303 test, build XML e galleria standard; R15 conserva i sorgenti C# corretti, fissa le versioni dirette Avalonia e migliora la raccolta dei log. R18 aggiunge otto casi Modulor ai 303 precedenti; R19 aggiunge 11 Fact DrawingStyleTests: 322 attesi, test R19 superati secondo utente (TRX non ricevuto). R20 aggiunge 12 Fact, 334 attesi, test superati secondo utente; TRX non ricevuto. R21 aggiunge 10 Fact e 4 righe Theory, 348 attesi. R22 aggiunge 10 Fact e 3 righe Theory, 361 attesi, superati secondo conferma utente (TRX non ricevuto). R23 aggiunge 13 Fact, 374 attesi. R24 aggiunge 12 Fact, 386 attesi.

Prerequisiti: .NET 10 SDK e accesso a NuGet per restore iniziale. Dalla radice:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\validate.ps1
```

Verifica manifest, restore/build Release, esecuzione xUnit e TRX, transcript, inventario NuGet e stato in `artifacts/test-results/R24-<stamp>-<id>/`. Il gate richiede esattamente 386 test totali, eseguiti e superati, nessun fallimento e codice di uscita zero. Per modifiche future alla suite aggiornare il conteggio atteso esplicitamente. Usare `-SkipManifest` solo dopo modifiche locali consapevoli.

303 casi precedenti: 14 R12 + 7 R11 + 36 R01 + 27 R02 + 16 R03 + 30 R04 (22 clipping, 8 DXF) + 24 R05 + 19 R06 + 25 R07 + 27 R08 + 29 R09 + 45 R10 + 4 nuove righe di AllTypes R01. R02/R03/R04 passati secondo conferma utente, R03 approvata esteticamente. Il gate cumulativo R14 corretta B è stato eseguito dall’utente: 303/303. Le note di fase sottostanti sono storiche; non equivalgono a verifiche grafiche o GUI già effettuate.

## Gate R12 — preflight e consolidamento

- 14 nuovi casi in `PreflightTests.cs`: campi mancanti nel JSON versionato (6), luce senza proprietà calcolate, chiavi duplicate, coda legacy invalida, eccesso capacità versione 1, destinazioni duplicate, protezione dei due file dati (2), percorsi ordinari distinti.
- Dopo build, da una directory temporanea, eseguire CLI con `--out drawing.svg --dxf ./drawing.svg`: deve terminare con errore prima di generare o scrivere, anche con file preesistente (verificarne hash). Ripetere con destinazioni distinte: entrambi i documenti devono essere validi. Non usare dati personali per prove distruttive.
- La cronologia versionata deve contenere tutti i campi. Le proprietà calcolate `Length` e `LengthSquared` della luce rimangono facoltative per compatibilità con versioni precedenti; gli array legacy possono ancora usare valori predefiniti. Validare il round-trip dei file salvati a partire dalla R07. Il file incompleto deve rimanere intatto e la UI deve segnalare l'errore.
- Eseguire `validate.ps1 -XmlDocumentation`, poi `review-gallery.ps1` (opzionalmente `-AllViews -AllSeeds`). Riferirsi ai gate sottostanti per i test UI e grafici; nessuna modifica ai generatori.
- I controlli statici non sostituiscono né compilazione né esecuzione. Dettagli in `AUDIT_R12.md`.

## Gate R11 — consolidamento

- Eseguire validate.ps1; conservare console e TRX. Con `-XmlDocumentation` si aggiunge una rebuild documentale con warning visibili: non è un gate di copertura totale.
- Eseguire `tools/review-gallery.ps1` per 37 prospetti delle 18 famiglie e relative varianti (74 file vettoriali). Con `-AllViews` sono 111 tavole, con anche `-AllSeeds` 333 tavole, 666 file vettoriali. CSV dei tempi complessivi, hash e log; i tempi includono startup CLI e non sono benchmark isolati.
- In desktop verificare tutti i flussi delle sezioni R05–R10 qui sotto. Per R11, dopo backup dei JSON, verificare rifiuto delle destinazioni di export coincidenti con i file attivi; sovrascrivere SVG/DXF/PNG con file più brevi e controllarne l'apertura; provare errori di permesso, annullamento picker, seed con caratteri di controllo, riapertura di cronologia legacy e cronologia oltre 8 MiB. Il test di alias filesystem non è coperto dalla guard locale.
- 7 nuovi casi in `ConsolidationTests.cs`; dettagli e rischi residui in `AUDIT_R11.md`. Gate non ancora eseguito.

## Gate R10 — nuove famiglie botaniche

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\compare-botanical.ps1
```

48 file (8 forme × 3 viste × 2 formati); `-AllSeeds` produce 144 file. `-BaselineRoot` punta alla R09 separata e verifica 28 coppie byte-identiche di SVG/DXF delle 14 famiglie precedenti. In desktop controllare ciascuna variante, Auto, cambio famiglia, controlli visibili, crescita, rotazione, shading, profili SVG/DXF e ripristino preset. I nuovi generatori mantengono contorni protetti, anche in modalità artistica, e non implementano stagioni o sviluppo biologico. Verificare visivamente occlusioni e dettagli delle parti più sottili; misurare i tempi delle felci ad alta densità. Vedere `PIANO_R10.md`.

## Gate R09 — export profiles

29 casi: configurazione sorgente immutata, policy dei quattro profili e Custom, penna e assenza di testo/fill Plotter, dimensioni carta, scala fisica, rotazione, capienza, argomenti non validi, metri DXF, titolo/scala, determinismo e cancellazione. Per confrontare i profili:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\compare-export-profiles.ps1
```

34 file in `artifacts/export-profiles-r09`; con `-BaselineRoot` puntato a una R08 estratta separatamente, 40 file e gate 6 coppie byte-identiche Custom/R08. Verifica anche due DXF identici a differenti scale SVG. Aprire gli SVG e DXF; controllare 1 m = 10 mm in scala 1:100 e coordinate CAD in metri. Scala fuori formato: errore, nessun ridimensionamento. Nel desktop provare tutte le combinazioni carta/scala, modifiche dei parametri durante export, click ripetuti, chiusura e annullamento picker; verificare che la preview, i preset e la cronologia non cambino. Verificare testo, frame, orientamento, font e penne. PNG deve rimanere invariato, indipendente dai profili. Vedere `PIANO_R09.md`.

## Gate R08 — preset e libreria

27 casi xUnit: round-trip completo con Unicode, ID indipendenti, copia delle impostazioni mutabili, nomi, filtri, merge, duplicati, capacità, schema, documenti incompleti e corrotti, limiti, BOM, scrittura senza distruggere il file precedente, indipendenza della cronologia e riproduzione SVG. Test Core in directory temporanee. In Avalonia:

1. Aprire PRESET LIBRARY, cambiare seed, forma, stagione, vista, azimut e tratteggio; salvare con Save new. Salvare due configurazioni con lo stesso seed e nomi anche uguali: devono essere indipendenti. La selezione non rigenera; Load selected deve ripristinare i controlli e generare una sola richiesta.
2. Rinominare, impostare preferito, usare filtri famiglia/preferiti; Update settings deve cambiare soltanto il preset selezionato, Remove selected soltanto l'ID scelto. Salvare oltre 12 preset; Clear nella cronologia non deve intaccarli. Chiudere e riaprire l'app.
3. Esportare un singolo preset e la libreria completa (anche con un filtro attivo); importare nuovamente senza duplicare gli ID e senza sovrascrivere versioni locali. Importare un documento malformato o incompleto: nessuna modifica. Testare annullamento dei picker, accesso negato e nomi lunghi. Non scegliere il file locale della libreria o della cronologia come destinazione export.
4. Dopo backup e con app chiusa, corrompere `preset-library.json`: all'avvio i pulsanti di modifica devono essere disattivati e il file conservato. Ripristinare il backup e riavviare. Verificare che il pannello espandibile sia leggibile anche alla dimensione minima della finestra.
5. Confrontare due export con stessi seed, release e controlli, prima e dopo salvataggio/caricamento; la prova Core richiede parità SVG, il round-trip desktop va verificato anche per l'inversione della densità di hatch. I preset non incorporano immagini o polilinee e non congelano gli algoritmi tra release.

## Gate R07 — stabilità e cronologia

25 casi: 14 ownership/cancellazione e 11 persistenza. I test Core non richiedono Avalonia né la directory personale: usano cartelle temporanee. Per la verifica desktop, avviare l'app dopo build e:

1. Modificare seed e immediatamente vista, azimut o tratteggio durante il debounce: verificare che la tavola corrisponda al nuovo seed e alle ultime opzioni. Ripetere durante una generazione costosa di una composizione; nessun risultato precedente deve sostituire l'ultimo.
2. Premere Grow, poi Stop durante la preparazione; ripetere cambiando vista o seed. Non devono comparire frame tardivi, né un vecchio errore. Verificare che il busy non sparisca a causa di un lavoro superato. Terminata la crescita, ricompare la tavola statica precedente.
3. Usare più seed e modificare una tavola già salvata (pianta, azimut 72°, stagione autunnale, contorni chiusi, hatch engraving, crescita 0.55). Chiudere e riaprire, selezionare la miniatura e verificare tutte le opzioni. Il file è `%APPDATA%/ProceduralFlora/latest-plates.json`; fare una copia prima dei test di migrazione e corruzione. Le vecchie liste di soli GenerationSettings sono leggibili; i dati grafici assenti usano impostazioni di default (prospetto senza quote).
4. Cancellare la cronologia durante la ricostruzione delle miniature; nessuna miniatura pendente deve ricomparire. Con un JSON deliberatamente corrotto, verificare che non venga sovrascritto senza il comando di cancellazione esplicito (conservare backup). Chiudere la finestra durante un render e durante Grow.
5. Confrontare tavole R06/R07 con stessi seed, opzioni e viste (SVG/DXF). Usare `compare-shrubs-rocks.ps1 -BaselineRoot` per verificare parità, tenendo conto che i nomi dello script sono storici. Controllare i tempi; il parallelismo è limitato a due worker per serie/crescita e le miniature sono ricostruite sequenzialmente. Non è stato misurato un guadagno di tempo assoluto.

R04 verifica tangenza e attraversamento di vertici con entrambi i winding, coincidenza parziale con bordi, estremi sulla frontiera, poligoni concavi, duplicati, giunzione di un anello, attraversamento quasi parallelo, intervalli piccoli, degenerazioni, ruoli dei contorni, inversione del percorso. Verifica inoltre il flag DXF, numero di vertici, scala in metri, asse Y, gap reali, percorsi ripercorsi, chiusura dopo traslazione e ordinamento. Restano tutti i test precedenti di generazione, export, silhouette e conifere.

## Confronto R05/R06 — arbusti e rocce

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\compare-shrubs-rocks.ps1
```

7 elementi, 14 file SVG/DXF in `artifacts/shrub-rock-r06`. `-BaselineRoot` aggiunge la R05 originale; `-AllViews` e `-AllSeeds` ampliano il confronto. `-CheckUnaffected` con baseline controlla altre 18 coppie SVG/DXF. R06 conserva i precedenti casi, aggiornando quello di attivazione per includere gli arbusti. Gli script di confronto storici devono essere eseguiti dalle rispettive release originali per evitare di attribuire a R05 le modifiche R06; il gate R05 `-CheckUnaffected` include arbusti e rocce ora intenzionalmente diversi.

## Confronto latifoglie R04/R05

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\compare-broadleaf.ps1
```

Output `artifacts/broadleaf-r05`: 8 prospetti, 16 file SVG/DXF. Con `-BaselineRoot "C:\percorso\R04\ProceduralFlora"` vengono prodotti anche i file originali (32 totali); con `-AllViews` e baseline: 96 file; con anche `-AllSeeds`: 288 file. Usare `-CheckUnaffected` con baseline per produrre e confrontare ulteriori 56 file (28 coppie SVG/DXF) di conifere, pini, cipressi, arbusti, palme, erba e rocce. Gli script storici generano le tavole dalla release effettivamente in esecuzione e conservano le proprie etichette: per un confronto esatto R03/R04 eseguirli dal pacchetto R04 originale.

R05: 24 nuovi casi relativi a inversione del frame proiettato, semplicità del contorno, seed, rotazione e asse delle masse, limiti geometrici, gruppi degeneri, risoluzione fogliare, attivazione esclusiva broadleaf, identità dello scheletro senza foglie in prospetto, tutte le varianti, tre viste, stagioni, crescita, protezione dei bordi e formati di esportazione. Collaudo estetico separato: confrontare forma, dimensione e sovrapposizione delle masse, vuoti naturali, rami e tratteggio. Vedere `PIANO_R05.md` per criteri dettagliati e limiti.

## Confronto R03/R04

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\compare-geometry.ps1 -BaselineRoot "C:\percorso\R03\ProceduralFlora" -AllViews
```

Con baseline: sei elementi x tre viste x due revisioni x due formati = 72 file. Senza `-AllViews`: 24 file; senza `-BaselineRoot`: solo R04 (36 o 12 file). Output `artifacts/geometry-r04`. Confrontare forma dei rami, silhouette, dettagli in prossimità delle occlusioni, tempi CLI; aprire DXF nel CAD in metri e controllare proprietà aperta/chiusa. Gli SVG si adattano al foglio indipendentemente, quindi non sono un confronto metrico. Un perimetro complessivo visivamente continuo può ancora essere formato da più entità aperte: non forzare la chiusura di ciascuna.

## Confronto conifere (script R03 conservato e revisionato)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\compare-conifers.ps1
```

Genera 9 prospetti (3 varianti x 3 seed), SVG e DXF, 18 file in `artifacts/conifers-r04`. Con `-AllViews`: 27 tavole, 54 file. Per produrre anche le stesse tavole dalla R02 estratta separatamente (confronto R02/R04):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\compare-conifers.ps1 -BaselineRoot "C:\percorso\R02\ProceduralFlora" -AllViews
```

Risultano 108 file per il confronto completo. Non usare la stessa cartella per le due release. Per ogni seed confrontare morfologia, attacchi al tronco, densità di dettaglio, vuoti naturali, silhouette e tempi indicati dalla CLI; testare più azimut e slider estremi nell'app. I seed mantengono parametri identici ma la geometria delle conifere è volutamente diversa tra R02 e R03/R04. Per il confronto R03/R04 usare compare-geometry.ps1. Accettazione visuale separata.

## Confronti grafici R02 (script conservato)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\compare-outlines.ps1
```

Produce sei terne di SVG e DXF nella cartella `artifacts/outline-r02`, 36 file. Con `-AllViews` produce 18 terne, 108 file. Ogni terna mantiene identici seed, geometria, vista e intensità 0.5, cambia esclusivamente `--outline`. I nomi riportano elemento, variante, vista e modalità. La CLI indica tempi di generazione e rendering. Le inquadrature SVG vengono calcolate indipendentemente; usare DXF per confronto metrico. Per PNG e test UI:

```powershell
dotnet run --project src/ProceduralFlora.App -c Release
```

Sezione DRAWING, selezionare `Outline style`. Controllare Continuous silhouette con slider a 0, 0.5, 1: non devono apparire aperture artistiche sul perimetro esposto. Closed outlines disabilita lo slider; Artistic lost edges deve riprodurre lo stile originario. Verificare anche la pianta, assonometria, crescita (conifere scalate e latifoglie con crescita propria), vuoti interni, fiori, ombre, export SVG/DXF/PNG e composizioni con oggetti in primo piano. Una silhouette può essere composta da più polilinee contigue e può essere interrotta da occlusioni reali. Confrontare tempi e qualità con R01A.

Stato: R02 e R03 test superati secondo conferma utente; R03 approvata esteticamente. R04 test ok su conferma utente. R05–R12 da compilare e collaudare cumulativamente. In caso di problemi inviare console, TRX e possibilmente SVG con seed e parametri. Lo script compare-outlines genera tavole dalla release effettivamente in esecuzione (la cartella conserva il nome storico outline-r02).

## R18

Otto nuovi Fact in ModulorTests: geometria/scala/aperture, bounds/traslazione, viste e checkbox, SVG, DXF, preset legacy, history legacy e Plotter. Verificare a schermo anche con ShadowFills attivo e disattivo, con una pianta bassa e in Sheet.

## R19

11 Fact nuovi: default e tabella layer DXF, monotonia ed estremi della curva, caster e direzione luce, profondità e sovrapposizione, preservazione dettaglio e silhouette, render senza shading a parità di vertici, gerarchia SVG/DXF/Plotter, roundtrip e compatibilità preset, roundtrip e compatibilità history, export profiles, enum invalido. Nessun test precedente modificato.

Per confronto: `tools/review-gallery.ps1 -DrawingStyle BotanicalDetailed` e `tools/review-gallery.ps1 -DrawingStyle DepthStudy`; stessi seed, azimuth 31, 37 tavole ciascuno, opzioni `-AllViews` e `-AllSeeds` indipendenti. Aprire le coppie SVG alla stessa scala; confrontare il default R18/R19 con stessi argomenti e versioni. Il confronto non è stato eseguito qui. Per provare l'effetto con shading attivo e fill opzionale selezionare DepthStudy nella UI, provare luce Sun e Drafting, ruotare la pianta, verificare silhouette e dettaglio. In CAD il profilo disabilita shading; Plotter può uniformare la penna.

## R20

12 Fact in `ArchitecturalOutlineTests.cs`: policy immutabile e identità stili precedenti; distanza 3D, complete-link, rapporto di scala e metadati assenti; cucitura interna soppressa, cambio profondità, massa interposta, clipping del dettaglio; silhouette reale elevazione/pianta; felce deterministica SVG/DXF; round-trip preset/history e profili. Verifiche runtime pendenti.

## R21

`OrganicSketchTests.cs`: 10 Fact e 4 casi Theory; policy, tono selettivo, prossimità sferica/capsulare, indipendenza dalla luce e owner, caster grandi, silhouette, determinismo SVG/DXF, persistenza, appoggio delle due agavi in elevazione (due seed, quattro azimuth e due stadi). Test da eseguire.

## R22

`ArchitecturalEngravingTests.cs`: 13 casi per asse locale (rotazione, suddivisione, inversione, traslazione, fallback), soglie e clipping, policy, contatto, silhouette, determinismo SVG/DXF, persistenza. Da eseguire.

## R23

`FacetedSketchTests`: 13 Fact — partizione, fallback, campioni interni, rotazione, layer tonali, clipping di hatch e separazioni, unicità dei bordi, occlusione, policy, silhouette, persistenza ed export ripetibili.

Confrontare `review-gallery.ps1 -DrawingStyle FacetedSketch -AllViews` con ArchitecturalEngraving usando lo stesso seed e azimuth. Ingrandire i margini della chioma: verificare che nessuna campitura attraversi aperture e che i bordi fini restino leggibili. Controllare che le facce piccole non diventino una griglia e che la rotazione della luce modifichi i toni. Provare Shading e ShadowFills separatamente e verificare le agavi a terra. R23 non ancora eseguita.

## R24

12 Fact in `PlanSymbolTests.cs`. Provare le cinque convenzioni e Inherit su Plan e Sheet, mantenendo stile di elevazione e seed. Verificare assi reali, cavità, rotazione, crescita, sovrapposizioni, agavi e palme. `review-gallery.ps1 -PlanOnly -PlanStyle CrownAndBranches` produce 37 casi; ripetere per le altre convenzioni. La modalità scheletrica è diagrammatica, non hidden-line. Verificare preset precedenti e nuovi, CAD e Plotter. Esecuzione pendente.
