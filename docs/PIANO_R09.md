# R09 — Profili di esportazione

## Contratto

Core: `ExportProfiles.Resolve` produce una copia dei parametri generativi e opzioni di rendering/export, senza modificare la configurazione originale. `ExportPlan.Render` genera una tavola indipendente. La UI utilizza la configurazione dell'ultima tavola completata, non uno slider ancora in elaborazione. Custom mantiene l'esportazione della tavola visualizzata, anche durante l'animazione; gli altri profili richiedono una tavola statica completata. Nessun aggiornamento della cronologia o della libreria da un export. Il worker usa il gate esistente per evitare concorrenza con la rigenerazione e un token cancellato alla chiusura. Lo snapshot è congelato all'avvio dell'export; successive modifiche ai controlli non cambiano il documento già richiesto. I pulsanti SVG/DXF ignorano richieste concorrenti durante il picker.

| Profilo | Rendering | SVG | DXF |
|---|---|---|---|
| Custom | Vista e controlli originali | Default R08, salvo carta/scala esplicite | Originale R08 |
| CAD | ClosedOutlines; shading, shadows, shadow fills, ground, dimensions e texture fogliare disattivati | Trasparente, nero, senza titolo; penne semantiche | Metri, layer FLORA_*, niente titolo; eventuali caption intrinseche delle viste multiple rimangono |
| Plotter | ContinuousSilhouette, niente shadow fills e dimensioni; altre opzioni conservate | Trasparente, nero, senza testo/riempimenti/annotazioni; penna 0,25 mm; ottimizzazione separata per layer | Tratti senza testo/annotazioni, metri; ordinamento per percorso ottimizzato solo in SVG |
| Illustration | Engraving, shading e shadow fills attivati | Carta e inchiostro originali, titolo, fill; nessun ordinamento plotter | Solo tratti e testi, non riempimenti (R12) |
| ArchitecturalPlate | Sheet adulta, dimensioni, ground, ContinuousSilhouette, Dashed, senza shadow fills; layout precedente rispettato | A3, bianco/nero, cornice e titolo con scala | Tavola con due viste in metri; nessuna cornice di carta |

Le regole specificano le opzioni, non promettono che tutti i generatori eliminino ogni dettaglio con Shading=false. Non è stato modificato nessun algoritmo morfologico. I profili sono volutamente separati dai preset: i preset R08 memorizzano l'aspetto e la generazione, non le opzioni della sessione di export. PNG resta A4 landscape della tavola visualizzata, senza i profili vettoriali.

## Carta, unità e scala

A4 297×210, A3 420×297, A2 594×420 mm; orientamento automatico. Default A3 per ArchitecturalPlate, A4 per gli altri; margini 15 mm. Fit-to-page mantiene il criterio di orientamento precedente; scala esplicita usa l'orientamento con più spazio disponibile. Una unità mondo = 0,1 m, quindi scala SVG in mm/unità = 1000 / (10 × denominatore). Ad esempio 10 m = 100 unità mondo = 100 mm alla scala 1:100. Se i bounds della tavola (e dei fill in scala fissa) non entrano nello spazio utile, l'export SVG fallisce: scegliere carta maggiore o denominatore maggiore. Gli spessori penna sono in mm e indipendenti dalla scala; le coordinate SVG sono arrotondate a 0,001 mm. Le label usano bounds approssimati: controllare font e titolo nel visualizzatore; stampare al 100%, senza adattamento del driver. La scala di una vista assonometrica si riferisce al piano proiettato, non alla lunghezza reale di ogni segmento 3D. DXF R12 continua a usare metri e Y verso l'alto: niente $INSUNITS (non introdotto in R12), scegliere metri nel CAD se necessario. Carta/scala non cambiano il DXF. La CLI in export combinato serializza entrambi i documenti prima di scrivere; se la scala SVG non entra, non scrive neppure il DXF di quella tavola. Non è una transazione tra due file e un batch può lasciare risultati precedenti.

CLI: `--profile Custom|Cad|Plotter|Illustration|ArchitecturalPlate`, `--paper Default|A4|A3|A2`, `--scale fit|<denominatore>`; default Custom. Compatibile con batch e growframes; ArchitecturalPlate rifiutato per growframes. Custom CLI mantiene la semantica storica del rendering multi-view. UI: scelta profilo, carta e scala; questi controlli riguardano il prossimo export, non la preview. Il file name include il profilo non Custom e la vista effettiva.

## Accettazione

29 nuovi casi previsti; verifica statica non sostituisce build, xUnit, AXAML e UI. `tools/compare-export-profiles.ps1` produce 34 file; `-BaselineRoot` aggiunge 6 e controlla i 6 hash R08/Custom. Verificare che i DXF del ciottolo siano identici per le due scale, importare in CAD in metri, stampare SVG al 100% e controllare penne, dimensioni e label. Nessun benchmark o rendering R09 effettuato qui. Nessuna nuova dipendenza.
