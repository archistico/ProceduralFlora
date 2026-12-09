# R03 — Morfologia delle conifere

Feedback: dopo tutti i test R02 superati secondo l'utente, le conifere risultano esteticamente le meno soddisfacenti. La tavola `variants.png` originale mostra dischi sovrapposti (Conical/Spire) e palchi orizzontali poco sostenuti dal tronco (Tiered). Non è un render R02. L'ispezione del sorgente R02 conferma l'uso di anelli e lenti radiali. Il nuovo approccio è una proposta implementata, non un risultato estetico validato.

## Struttura

`LayeredConifer.Build` crea gruppi di 2–5 rami intorno al fusto. La posizione del ramo dipende da quota del palco, rotazione progressiva di circa 137.5°, variazione del seed e direzione dominante. Conical ha 3–4 rami per gruppo; Spire 3; Tiered 2–5. Lunghezza, spessore, larghezza, quota, curvatura e orientamento sono individuali. La curva tridimensionale parte dal tronco e determina la direzione del volume fogliare; le sezioni sono rastremate alle estremità e variate lateralmente. Tutte le viste utilizzano la stessa superficie campionata (25 × 12 campioni per ramo). Il renderer conserva il modello vettoriale 2.5D a profondità per massa, non una mesh né occlusione fisicamente esatta per ogni punto.

| Variante | Cambiamento | Obiettivo visivo |
|---|---|---|
| Conical | gruppi irregolari, rami più lunghi alla base, curvatura verso il basso | abete naturale, non pila di dischi |
| Spire | rami corti e ascendenti, meno palchi regolari | chioma affusolata, senza anelli orizzontali evidenti |
| Tiered | rami asimmetrici, inizio della massa più distante dal tronco, legno rastremato visibile | cedro stilizzato con supporti reali, non piattaforme sospese |

Le proiezioni usano l'inviluppo radiale preesistente con interpolazione circolare dei campioni mancanti. La frangia ha gruppi di aghi più fini e disomogenei, con limite di complessità nominale di circa 90 campioni prima della dentellatura per massa. La texture triangolare è sostituita da piccoli tratti con ramificazione orientata lungo il ramo. L'ombreggiatura usa ancora una normale approssimata e ombre a capsule; i contributi sono ridotti per evitare bande troppo scure.

Le nuove masse vengono registrate da `FoliageOutlines.Add`, risolte dal Core R02 e occultate secondo profondità. La modalità Continuous silhouette protegge le parti esposte; le modalità Closed e Artistic rimangono disponibili. Non si aggiungono ponti tra masse disgiunte. Nella vista in pianta non si saltano più palchi alterni. I rami visibili sono reali polilinee di supporto, non una nuova specie o parametri UI. Le ombre a terra conservano il metodo di inviluppo convesso per singola massa (non per silhouette della chioma).

## Collaudo

- `validate.ps1`: 79 casi cumulativi previsti, inclusi 16 nuovi R03.
- `compare-conifers.ps1`: tre seed per tre varianti, tre viste opzionali e baseline R02 opzionale. Conservare il pacchetto R02 per confronto, perché la geometria del seed cambia intenzionalmente tra release.
- Verificare a occhio: attacco dei rami, differenza tra le tre forme, vuoti naturali, apice, aghi non eccessivi, continuità del perimetro esposto, profondità e ombre. Controllare anche larghezza/foliage/ramificazione estremi e azimut diversi.
- Misurare tempi: più masse significano più lavoro di clipping R02, nonostante il limite di campioni della frangia. Nessuna garanzia prestazionale senza misure.

R03 non è ancora compilata o renderizzata nell'ambiente di preparazione; non si considera approvata graficamente. Non sono state introdotte dipendenze, nuovi controlli GUI o modifiche agli altri generatori. Il clipping generale e il flag DXF restano R04; latifoglie R05.
