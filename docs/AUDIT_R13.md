# R13 — Contratti XML e audit geometrico pre-collaudo

## Perimetro

R12: 123 file, 122 checksum verificati. R04 ultima conferma utente (109 casi previsti; TRX non disponibile). R05–R12 restano non collaudate. R13 non modifica il comportamento applicativo: documentazione e piano di verifica. La stabilizzazione post-collaudo, prima prevista in R13, passa a R14.

## Mappa delle responsabilità

| Componente | Responsabilità | Contratto da preservare |
|---|---|---|
| FloraFactory / Elements | Geometria locale e parametri generativi | Seed riproducibile nella stessa release; niente dipendenze Avalonia |
| ColonizationPlant.SpatialHash | Vicinato della colonizzazione | Celle cubiche, ricerca nelle 27 celle adiacenti; raggio non superiore alla cella |
| SceneRenderer / Camera | Proiezione e composizione | Proiezioni e ruoli dei tratti; risoluzione dei bordi prima del ridimensionamento |
| FoliageOutlines / BoundaryGeometry | Partizione e classificazione dei bordi | Silhouette protetta, proprietà del bordo e ordine di profondità |
| Clip / Drawing | Occlusioni dei tratti | Non ricongiungere tratti realmente separati; poligoni semplici e finiti |
| Hatching / ShadowCasters | Campi tonali e ombre | Campionamento, limiti di densità, proprietà dei caster |
| PlatePainter / Export | Rappresentazione finale | Stessa geometria di origine, formati e unità distinti |
| MainViewModel / Processing | Richieste, snapshot, persistenza | Solo la revisione corrente pubblica; dati salvati separati dalla vista |

## Evidenze statiche e rischi

| ID | Evidenza | Conseguenza / verifica proposta | Stato |
|---|---|---|---|
| G01 | `Hatching.Tone(ToneField, ...)` accede a `layers[0]` dopo il fallback null; un array esplicitamente vuoto non è gestito. | Chiamata pubblica con array vuoto: IndexOutOfRangeException per ispezione; decidere contratto (rifiuto esplicito o nessun tratto), testare poi. Non è dimostrato che la UI lo produca. | Difetto del contratto API, non modificato |
| G02 | `Hatching.Tone` interrompe il ciclo alla prima soglia superiore a `field.Max`. | L'ordine crescente delle soglie è precondizione; verificare layer personalizzati e ordine. | Precondizione ora documentata |
| G03 | `ShadowCasters.Build` salta i caster con più di 4000 celle proiettate. | Possibili ombre mancanti nei casi di capsule lunghe o raggi molto eterogenei. Misurare la frequenza e la resa su composizioni; non rimuovere il limite alla cieca. | Limite deliberato, non regressione dimostrata |
| G04 | `Hatching.Lines` restituisce una lista vuota quando `k1-k0 > 4000`. | Un input estremamente denso può produrre assenza di tratteggio invece di tratteggio ridotto; verificare le configurazioni effettivamente raggiungibili. | Limite deliberato |
| G05 | `SpatialHash.Nearest` visita 27 celle e usa confronto di distanza strettamente minore. L'unico call site usa `s.Influence` sia per cella sia per raggio. | Corretto per il contratto attuale; generalizzazione a raggio maggiore può perdere candidati. Verificare anche la politica di parità se si cambia l'indice. | Precondizione documentata, nessun bug dimostrato nel call site |
| G06 | `FoliageOutlines.Resolve` filtra tutte le masse per ogni massa e partiziona ogni lato contro i poligoni candidati. | Possibile costo elevato per chiome dense e molti overlap; misurare prima di indicizzare o cambiare tolleranze. | Analisi di complessità, non benchmark |
| G07 | `Clip.Split` raccoglie tagli, li ordina e classifica ogni intervallo mediante test di appartenenza/bordo. | Casi ad alta intersezione costosi. Preservare i test R02/R04 e confrontare gli export prima di modificare algoritmo o tolleranza. | Analisi di complessità |

## Complessità teorica

Per una polilinea di L segmenti, un poligono di M lati e K tagli per segmento, `Clip.Split` può costare O(L × (M + K log K + (K+1)M)), trascurando costi di output e filtri. I bounding box riducono il lavoro effettivo. Poiché K è O(M) per un poligono semplice, il limite pessimistico è quadratico in M per segmento. Per N masse, il solo filtro delle coppie in `FoliageOutlines.Resolve` è O(N²); il costo successivo dipende da lati, candidati e tagli. Non si può dedurre un tempo in millisecondi da queste stime. Misurare con densità e seed controllati. Evitare ottimizzazioni che cambiano l'ownership dei bordi, il winding o il determinismo.

## Decisioni e verifiche

- Nessun cambiamento a codice eseguibile, dipendenze, markup, test o geometria; solo commenti XML nei sorgenti e aggiornamenti documentali/identificativi degli strumenti.
- Tutti i 303 casi previsti restano da eseguire cumulativamente. Nessun nuovo caso xUnit R13.
- Controllo XML sintattico dei blocchi, confronto dei sorgenti al netto delle sole righe `///`, confronto byte per byte dei test e di tutti gli asset. Binding, qualità documentale completa e copertura delle dichiarazioni private restano aperti.
- Non è disponibile dotnet o PowerShell. Le evidenze sono statiche; non si attribuiscono prestazioni o rendering alla R13.
- Usare `GATE_CUMULATIVO.md` come punto di ingresso. Le correzioni funzionali dei rischi qui elencati sono differite alla R14 dopo le evidenze reali.

Controlli finali: 64/64 sorgenti C# identici al netto delle righe XML; 16/16 sorgenti di test byte-identici; 925/925 blocchi XML ben formati (R12: 847, incremento 78). Asset storici invariati.
