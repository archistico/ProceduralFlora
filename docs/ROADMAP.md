# Roadmap ProceduralFlora

Obiettivo: migliorare le tavole procedurali di alberi, arbusti, erba e rocce senza perdere leggibilità, natura vettoriale, seed deterministici, interoperabilità CAD/plotter e separazione Core/App/CLI. Evitare una riscrittura generale del progetto. Ogni incremento avrà un numero progressivo R01, R02, ... e un pacchetto completo.

| Fase | Oggetto | Stato / criterio di uscita |
|---|---|---|
| R01 | Baseline e test | Build R01 riuscita; R01A corregge due avvisi; test cumulativi R02 superati |
| R02 | Continuous Silhouette | Test cumulativi superati secondo conferma utente; valutazione estetica delle conifere negativa |
| R03 | Conifere | Anticipata per feedback utente: rami curvi 3D, vegetazione distinta, aghi e illuminazione; test superati e resa estetica approvata dall’utente |
| R04 | Robustezza geometrica | Clipping condiviso e DXF; 109 casi previsti superati secondo conferma utente (TRX non disponibile) |
| R05 | Chiome delle latifoglie | Implementata: masse orientate sulle estremità, lobi 3D, gerarchia, dettagli interni e proiezioni; 133 casi previsti; collaudo e giudizio visivo pendenti |
| R06 | Arbusti, rocce e documentazione XML | Implementata, 152 casi cumulativi previsti; collaudo R05/R06 differito su richiesta utente |
| R07 | Stabilità applicazione | Implementata: richieste revisionate, cancellazione cooperativa, crescita, cronologia completa, XML; 177 casi previsti; collaudo cumulativo R05–R07 pendente |
| R08 | Preset e libreria | Implementata: libreria permanente, preferiti, filtri, gestione e import/export JSON; 204 casi previsti; collaudo cumulativo R05–R08 pendente |
| R09 | Export | Implementata: profili vettoriali, formati carta, scala SVG fissa/fit, CLI e UI; 233 casi previsti; collaudo cumulativo R05–R09 pendente |
| R10 | Nuove famiglie | Implementata: felci, erbacee fiorite, agavi, cactus; 282 casi cumulativi previsti, collaudo R05–R10 pendente |
| R11 | Consolidamento | Audit statico parziale, hardening export e cronologia, StrokeSorter, XML e gate unico; 289 test previsti; esecuzione e revisione visiva pendenti |
| R12 | Consolidamento pre-collaudo | Controllo destinazioni CLI/App e schema history, documentazione XML, 303 casi previsti; collaudo differito |
| R13 | Contratti XML e audit pre-collaudo | Solo documentazione, rischi G01–G07, gate cumulativo; 303 casi invariati |
| R14 | Affidabilità del gate e contratti XML | Strumenti di collaudo e documentazione; 303 casi invariati, nessuna modifica eseguibile C#; esecuzione pendente |
| R15 | Stabilizzazione post-collaudo | Solo dopo evidenze R14: correzioni dei risultati, documentazione XML residua e ottimizzazioni misurate; nessuna nuova funzionalità prima del gate |

## Vincoli

- Conservare lo stile esistente e la pipeline vettoriale. Nessuna rasterizzazione per ricavare i contorni.
- Il Core resta indipendente da Avalonia; le regole geometriche devono avere effetto su tutte le viste e tutti gli export.
- Non aggiungere specie prima della qualità grafica di quelle presenti.
- Non modificare la generazione nelle fasi dedicate esclusivamente ai contorni. Nelle fasi morfologiche il disegno può cambiare a parità di seed tra release; determinismo obbligatorio nella stessa versione.
- Conservare i riferimenti e le attribuzioni esistenti in `THIRD-PARTY-NOTICES.md`.
- Controllare le prestazioni e la parità fra modalità con lo stesso seed. Distinguere verifiche statiche, test effettivamente eseguiti e giudizio visivo dell'utente.

- Direttiva R06: aggiungere e mantenere commenti XML ai sorgenti, secondo `XML_DOCUMENTATION.md`; completare progressivamente la copertura, senza descrizioni generiche o inventate.
