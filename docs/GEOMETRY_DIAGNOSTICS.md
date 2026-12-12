# R27 — Geometry Diagnostics

## Scopo e utilizzo

La diagnostica è un osservatore opt-in della pipeline esistente, non uno stile grafico o un generatore parallelo. Serve a localizzare l'origine di difetti prima degli esperimenti R28–R32. La UI desktop, i preset, la cronologia, i default e le regole di rendering restano invariati. Non è stato aggiunto un nuovo campo persistente. La procedura è disponibile in CLI e in Core tramite `GeometryDiagnostics.Inspect`.

Dalla radice del progetto:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-diagnostics.ps1 -Type BroadleafTree -Variant Spreading -AllViews
```

Il report `artifacts/diagnostics-r32-<stamp>-<id>/index.html` collega JSON, HTML, SVG e DXF per ciascuna vista. Usare lo stesso seed e azimut nelle comparazioni. Il report è offline e non richiede librerie web. Il comando produce anche un manifest dei file della galleria (lo stato finale `status.json` è separato). `-Leafless`, `-NoShading`, `-Growth`, `-DrawingStyle`, `-Seed` e `-Azimuth` sono disponibili; nessuna vista composita. Verificare che il variant appartenga alla famiglia scelta.

CLI diretta (una sola vista, profilo Custom, senza batch/growframes):

```powershell
dotnet run --project .\src\ProceduralFlora.Cli -c Release -- --type BroadleafTree --variant Spreading --seed "Quercolia ventosa" --view Elevation --azimuth 31 --drawingstyle OrganicSketch --fills --out tree.svg --dxf tree.dxf --diagnostics tree-debug
```

`--diagnostics` richiede un prefisso, crea `tree-debug.json` e `tree-debug.html`. Tutte le destinazioni vengono controllate insieme contro duplicati e file dati riservati prima della generazione. La CLI prepara le serializzazioni prima di scrivere; le scritture multiple non sono una transazione filesystem. Il file SVG normale segue le opzioni di export richieste. L'SVG incorporato nell'HTML usa il normale serializer con fit automatico e senza riordino plotter, perciò può avere una scala su carta diversa dall'export CLI.

## Otto pannelli del report

| Pannello | Dato effettivo | Cosa non significa |
|---|---|---|
| Axes | Chaikin delle catene ColonizationPlant con raggi per punto; tronco, leader e assi campionati delle chiome LayeredConifer | Non mesh o scheletro completo di ogni famiglia |
| Foliage regions | Poligoni reali delle masse/pennacchi registrati dal generatore prima della composizione globale, con centro mondo | Non solidi esatti né inviluppi ricostruiti dall'export |
| Camera depth | Occluder reali ordinati dal fondo al primo piano, colori per rango | Non z-buffer per pixel; in R32 mostra ancora l’ordine nominale anche quando la visibilità locale è attiva |
| Shadow proxies | Caster registrati effettivi, sfere/capsule ricostruite dalla base della luce | Non heatmap di tono, né garanzia di inclusione nell'indice spaziale |
| Before global composition | Tratti già classificati, filtrati e localmente ritagliati; sfondo incluso | Non tutti i tratti grezzi prima delle occlusioni locali |
| After global composition | Tratti dopo `Drawing.Compose`, prima di Cleanup, overlay, annotazioni e LOD | Non export finale |
| Final solid shadow layers | Maschere riempite effettive e superfici carta nell'ordine di pittura | Nessun campionamento del tono continuo; vuoto senza riempimenti |
| Normal final plate | SVG del Plate realmente restituito da quella stessa renderizzazione | Non screenshot Avalonia |

I primi sette pannelli adottano lo stesso frame geometrico; l'ultimo è adattato al foglio. I poligoni sovrapposti possono essere ispezionati con i tooltip SVG. Il JSON conserva anche gli item nascosti dalla convenzione BranchSkeleton, con `PaintOrder=null`. Il report non li mostra nel pannello profondità/composizione.

## Contratto JSON v1

- Unità mondo: 10 unità/m; Y mondo verso l'alto, Y proiettata verso il basso. Base camera (Right, Up, Toward), azimut/elevazione, direzione di viaggio della luce, stile effettivo, LOD, crescita e seed. Gli stili indipendenti in pianta possono cambiare le opzioni effettive: lo snapshot le descrive dopo risoluzione. Non è un preset completo.
- `Elements`: ID intero in ordine di emissione; `Axes`: ID composto elemento/catena e parent, coordinate XYZ e XY, raggi (array vuoto dove non disponibili). Per le conifere l'asse spray è campionato in 9 punti; non è il tubo legnoso esatto. Le coordinate conifere rispettano la scala della crescita del disegno. I caster sono quelli realmente registrati dal motore, anche se la relativa approssimazione di crescita differisce.
- `FoliageMasses`: ID locale, centro XYZ, poligono XY, `GroupingRadius` nullable (presente solo per le masse per cui il generatore ha effettivamente costruito il proxy di raggruppamento). Altre famiglie hanno `DepthItems` e occluder, ma non una classificazione esplicita di ogni organo.
- `ShadowCasters`: ID di registrazione e owner ID del registro luce, endpoint XYZ, raggio e densità. Owner ID non è un ID di elemento. Nessun caster se il motore disabilita shading.
- `DepthItems`: ID di emissione, elemento, massa eventuale, profondità (maggiore = più vicino), rango effettivo (stabile sui pareggi, nullo se omesso), poligoni occludenti, tratti pre-composition, maschere solide candidate. Gli ID sono locali alla renderizzazione e non identificatori tra versioni/viste diverse.
- `OcclusionEvents`: per ciascun item composto, conteggi e lunghezza dei tratti già presenti prima/dopo che i suoi occluder agiscano, prima di aggiungere i suoi tratti. La differenza di lunghezza è il valore rimosso; il conteggio può crescere per frammentazione. Non attribuisce i frammenti a uno specifico ramo posteriore.
- `Background`, `ComposedStrokes`, `FinalStrokes`, `FinalFills`: copie numeriche indipendenti, comprese le aperture dei fill finali. Durata diagnostica in millisecondi, non benchmark della pipeline ordinaria.

Budget cumulativo di 1.000.000 vertici/valori contati e 50.000 record contabilizzati; al superamento si interrompe la cattura con un errore, senza restituire un report parziale. Cancellazione cooperativa. La serializzazione JSON finale non ha un token separato. Non è una modalità di render interattivo: le misure di lunghezza per item aggiungono costo.

## Protocollo visivo

1. Iniziare con latifoglia Spreading in tre viste, prima con chioma, poi `-Leafless`. Controllare radici, posizione dei rami e attacchi, continuità scheletro–chioma.
2. Ripetere per ConiferTree e azimut diversi. Confrontare asse, masse, profondità, caster e maschere. Distinguere il proxy ombra dalla superficie fogliare.
3. Se il difetto è nella forma dello scheletro, riferirsi a R28/R29; se nel passaggio pre/post compositing, a R32. Se esiste soltanto nell'ultimo pannello, verificare cleanup, LOD, penna e export.
4. Allegare JSON, HTML, SVG e DXF al report di difetto con seed, variante e vista. Ripetere con diagnostica disattivata: la tavola normale deve essere identica.

## Fasi non concluse

R27 non implementa ancora una UI diagnostica live, una mappa del tono campionato o un'attribuzione completa per ciascun frammento occluso; non migliora la profondità locale. La copertura di scheletri e masse specifiche è inizialmente ColonizationPlant e LayeredConifer. Il gate cumulativo R32 è confermato dall’utente; l’evidenza del collaudo grafico R26 rimane aperta. Nessuna approvazione visiva dedotta dal numero di tratti.

## Estensione R32

`-LocalDepth` attiva il nuovo compositore e omette `--fills`; per confronto tradizionale senza fill usare `-NoFills`. Directory `diagnostics-r32-*`. I campi JSON additivi v1 LocalDepthRequested, LocalDepthActive, LocalDepthReason, OcclusionMetric e DepthItems[].LocalCap descrivono il modo effettivo. Il pannello 03 resta ordinato per profondità nominale: non è una mappa locale. Gli eventi attivi misurano il linework di ogni sorgente prima e dopo tutti gli occluder, escludendo sfondo; quelli tradizionali misurano l’inchiostro già composto. Non confrontare direttamente i valori come percentuali omogenee.
