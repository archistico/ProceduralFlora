# Studio degli stili grafici architettonici — R18

Analisi qualitativa delle cinque tavole fornite dall'utente, nell'ordine di invio. I nomi inglesi sono classificazioni progettuali proposte, non denominazioni universali. Nessun algoritmo di stile nuovo in R18.

| Tavola | Evidenza visiva | Requisito candidato |
|---|---|---|
| 1 | Prospetti a grandi superfici spezzate, tratteggi paralleli e incrociati, tronchi semplici | Faceted Sketch: grandi regioni, angoli locali, tre livelli tonali |
| 2 | Masse sovrapposte, bordi dentellati, direzioni di tratteggio diverse, legno molto scuro | Architectural Engraving: densità per regione, contrasto controllato e ombre di contatto |
| 3 | Matrice 5×5 di simboli in pianta, contorni radiali, scheletri, texture e fronde | Plan Symbols: contorno, scheletro, texture o organi secondo famiglia |
| 4 | Poche chiome ondulate, ramificazione leggibile, segni interni radi, assenza di tratteggio | Architectural Outline: sintesi di forma e legno, non semplice rimozione dell'ombreggiatura |
| 5 | Chiome organiche prevalentemente bianche, tratteggio selettivo nelle zone di contatto, arbusti | Organic Sketch: ombre localizzate, spazio negativo, segni leggeri |

## Contratti candidati

- Separare morfologia, rappresentazione e destinazione di export. Conservare generazione e seed, silhouette e dimensioni fisiche; la sintesi grafica può semplificare il contorno, non cambiare arbitrariamente le proporzioni. Botanical Detailed rimane default.
- Introdurre gerarchia di pesi (silhouette > divisioni interne > tratteggio/texture); i BoundaryRole esistenti sono un punto di partenza. Definire pesi in mm per SVG, coerenti in preview e PNG; DXF per layer.
- Aggregare masse significative prima della classificazione dei contorni, con occlusione coerente; non usare un semplice filtro delle linee già renderizzate. Conservare il legno strutturale visibile e le cavità significative.
- Tratteggio locale deterministico per regione, non angolo casuale per singola riga; bianco nelle zone illuminate, tratteggio semplice in penombra, incrociato nelle zone scure. Ombre solide neutre dietro ai tratti quando richieste.
- Stili planimetrici indipendenti dal prospetto, sempre ancorati alla proiezione reale; niente circonferenze arbitrarie che sostituiscano le dimensioni della chioma.
- Differenziare astrazione da densità di dettaglio: evitare di applicare un unico modello di chioma a tutte le famiglie. Rosette, palme, felci e conifere richiedono organi riconoscibili.

## Accettazione

Confrontare lo stesso seed, variante, dimensioni e camera, a parità di scala di stampa, con default e nuovi stili; galleria per forme e famiglie, controllo silhouette/occlusioni, linework count e valutazione visiva dell'utente. Il rendering semplificato non deve modificare preset, storia o export quando lo stile resta Botanical Detailed. I pesi, numero di masse, soglie e algoritmi di aggregazione restano da definire con prototipi visivi, non dedotti quantitativamente dalle tavole.

Sequenza proposta: Outline, Organic Sketch, Engraving, Faceted, Plan Symbols, LOD. Prima validare R18. Le tavole sono riferimenti di studio, non asset da copiare o distribuire.
