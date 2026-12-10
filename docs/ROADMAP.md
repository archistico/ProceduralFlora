# Roadmap ProceduralFlora

Obiettivo: migliorare le tavole procedurali di alberi, arbusti, erba e rocce senza perdere leggibilità, natura vettoriale, seed deterministici, interoperabilità CAD/plotter e separazione Core/App/CLI. Evitare una riscrittura generale del progetto. Ogni incremento avrà un numero progressivo R01, R02, ... e un pacchetto completo.

| Fase | Oggetto | Stato / criterio di uscita |
|---|---|---|
| R01 | Baseline e test | Build R01 riuscita; R01A corregge due avvisi; test cumulativi R02 superati |
| R02 | Continuous Silhouette | Test cumulativi superati secondo conferma utente; valutazione estetica delle conifere negativa |
| R03 | Conifere | Anticipata per feedback utente: rami curvi 3D, vegetazione distinta, aghi e illuminazione; test superati e resa estetica approvata dall’utente |
| R04 | Robustezza geometrica | Clipping condiviso e DXF; 109 casi previsti superati secondo conferma utente (TRX non disponibile) |
| R05 | Chiome delle latifoglie | Build/test cumulativi confermati in R14 corretta (303/303); collaudo visivo/GUI specifico da completare |
| R06 | Arbusti, rocce e documentazione XML | Build/test cumulativi confermati in R14 corretta (303/303); collaudo visivo/GUI specifico da completare |
| R07 | Stabilità applicazione | Build/test cumulativi confermati in R14 corretta (303/303); collaudo visivo/GUI specifico da completare |
| R08 | Preset e libreria | Build/test cumulativi confermati in R14 corretta (303/303); collaudo visivo/GUI specifico da completare |
| R09 | Export | Build/test cumulativi confermati in R14 corretta (303/303); collaudo visivo/GUI specifico da completare |
| R10 | Nuove famiglie | Build/test cumulativi confermati in R14 corretta (303/303); collaudo visivo/GUI specifico da completare |
| R11 | Consolidamento | Build/test cumulativi confermati in R14 corretta (303/303); collaudo visivo/GUI specifico da completare |
| R12 | Consolidamento pre-collaudo | Build/test cumulativi confermati in R14 corretta (303/303); collaudo visivo/GUI specifico da completare |
| R13 | Contratti XML e audit pre-collaudo | Build/test cumulativi confermati in R14 corretta (303/303); collaudo visivo/GUI specifico da completare |
| R14 | Affidabilità del gate e contratti XML | Build/test cumulativi confermati in R14 corretta (303/303); collaudo visivo/GUI specifico da completare |
| R15 | Stabilizzazione post-collaudo | Acquisita R14 corretta; Avalonia 11.3.23 fissata, log nativi separati; collaudo R15 pendente |
| R16 | Ombre solide neutre | Fill delle ombre sotto ai tratti e in grigio neutro in preview/PNG e SVG; collaudo visivo e funzionale pendente |
| R17 | Figura di scala opzionale | Aggiunta uomo di scala tipo Le Corbusier nelle elevazioni con checkbox/UI, persistenza e CLI; collaudo pendente |
| R18 | Modulor fedele e studio grafico | Correzione figura, compatibilità, otto test; studio stili, collaudo pendente |
| R19 | Gate e contratto Drawing Styles | Fondazione implementata; DepthStudy sperimentale, gerarchia dei bordi e risposta tonale; 322 test attesi, superati secondo conferma utente (TRX non ricevuto) |
| R20 | Architectural Outline | Implementata sintesi grafica mediante gruppi 3D, senza fondere i volumi; 334 casi attesi, test superati secondo utente; confronto visivo pendente |
| R21 | Organic Sketch e appoggio agavi | Prossimità 3D, ombre selettive, dettaglio fine, base agavi a quota zero; 348 casi attesi, coperti dalla conferma cumulativa R22 |
| R22 | Architectural Engraving | Implementato orientamento locale, stratificazione tonale e contatto; 361 test attesi, superati secondo conferma utente (TRX non ricevuto) |
| R23 | Faceted Sketch | Celle grafiche proiettate, tono locale R22, bordi e occlusioni conservati; 374 casi attesi, collaudo pendente |
| R24 | Plan Symbols | Cinque convenzioni più Inherit, proiezioni reali, 386 test attesi; collaudo pendente |
| R25 | Livelli di dettaglio | Scala architettonica e confronto fra viste |
| R26 | Collaudo grafico comparativo | Valutazione delle 18 famiglie; benchmark mirati |

## Vincoli

- Conservare lo stile esistente e la pipeline vettoriale. Nessuna rasterizzazione per ricavare i contorni.
- Il Core resta indipendente da Avalonia; le regole geometriche devono avere effetto su tutte le viste e tutti gli export.
- Non aggiungere specie prima della qualità grafica di quelle presenti.
- Non modificare la generazione nelle fasi dedicate esclusivamente ai contorni. Nelle fasi morfologiche il disegno può cambiare a parità di seed tra release; determinismo obbligatorio nella stessa versione.
- Conservare i riferimenti e le attribuzioni esistenti in `THIRD-PARTY-NOTICES.md`.
- Controllare le prestazioni e la parità fra modalità con lo stesso seed. Distinguere verifiche statiche, test effettivamente eseguiti e giudizio visivo dell'utente.

- Direttiva R06: aggiungere e mantenere commenti XML ai sorgenti, secondo `XML_DOCUMENTATION.md`; completare progressivamente la copertura, senza descrizioni generiche o inventate.

- R19: priorità utente a tridimensionalità mediante posizione relativa delle masse, ombre/occlusioni coerenti, qualità del dettaglio fine e del bordo. Non confondere profondità camera con direzione della luce, non appiattire le masse in fase di astrazione.
