# R30 — ABOP: architetture arboree

## Fonti e perimetro

Prusinkiewicz e Lindenmayer, *The Algorithmic Beauty of Plants* (1990), indice ufficiale https://algorithmicbotany.org/papers/#abop. Consultati cap. 1 (sezioni 1.1–1.3, 1.5, 1.6.1, 1.10 introduttiva) e cap. 2 (pp. 51–62), versione PDF a bassa risoluzione:
- https://algorithmicbotany.org/papers/abop/abop-ch1.lowquality.pdf
- https://www.algorithmicbotany.org/papers/abop/abop-ch2.lowquality.pdf
Verificate visivamente le figure 2.6, 2.7 e 2.9 e la p. 3 del cap. 1. Non è una trascrizione del libro; non si dichiara completato lo studio integrale del cap. 1 né dei capitoli successivi.

## Schede applicative

| Riferimento | Principio | Situazione R29 | Decisione R30 |
|---|---|---|---|
| Cap. 1 §§1.1–1.3 | Riscrittura simultanea, interpretazione geometrica | Crescita verso attrattori | Espansione diretta per generazioni di apici; nessun parser |
| Cap. 1 §§1.5–1.6.1 | Orientamento 3D e assi botanici | Catene selezionate in base ai raggi | Prosecuzione esplicita per i nuovi assi monopodiali, piano locale delle biforcazioni |
| Cap. 2 pp. 51–55 | Modelli geometrici e stocastici | Seed e nuvola di attrattori | Mantenere generatore originale; no simulazione di mortalità/dormienza |
| Cap. 2 fig. 2.6 | Modello monopodiale | Leader dedotto dalla geometria | Apice persistente con laterale |
| Cap. 2 fig. 2.7 | Modello simpodiale | Gerarchia non prescritta | Due successori inclinati, senza prosecuzione botanica dichiarata |
| Cap. 2 p. 57 | Rapporto fra sezioni delle ramificazioni | PipeExponent variabile, raggi minimi e flare | Conservare il pipe model; non imporre esponente 2 o uguaglianza delle sezioni |
| Cap. 2 pp. 58, 61 | Correzione angolare per tropismo | Somma di bias a direzione attrattore | Rotazione limitata del vettore di direzione nei due nuovi modelli |
| Cap. 2 p. 62 | Forme generiche, non specie calibrate | Famiglie morfologiche procedurali | Nessuna identificazione scientifica per specie |

## Prototipo C# (scelte autonome, non costanti del libro)

`TreeArchitecture.Build` genera un grafo parent-first. `ArchitectureNode` contiene posizione, genitore, iterazione e indicatore di prosecuzione. `BranchArchitecture` ha valori Colonization=0, Monopodial=1, Sympodial=2. `ColonizationPlant.CompleteGrowth` riusa raggi, catene, deformazione R28, chiome, crescita e bounds. Con il default il codice della crescita e il consumo del RNG sono conservati; la parità byte degli output deve comunque essere confermata eseguendo il motore.

Un solo fusto verticale iniziale, otto segmenti, seguito da 6–8 derivazioni (in funzione del numero di attrattori richiesto come proxy di densità). Ogni internodo viene campionato in tre segmenti. Numero totale di nodi: 9 + 3*(2^n-1), cioè 198, 390 o 774. Non si tratta di una simulazione cronologica biologica: il motore Growth continua a visualizzare lo scheletro adulto secondo il suo meccanismo esistente.

Nel modello monopodiale il successore che prosegue l'asse ha rapporto lunghezza 0,86; quello laterale ha rapporto 0,50–0,82. L'azimut del leader avanza di circa 137,5° (riferimento ABOP fig. 2.6, non regola universale delle specie). Nel modello simpodiale entrambi i successori sono inclinati, con rapporti 0,82 e 0,73. Per il disegno a tubi il ramo più spesso continua comunque una catena quando non esiste prosecuzione dichiarata: la catena di rendering non equivale allora a un asse botanico. L'angolo è funzione della larghezza richiesta, con perturbazione deterministica in funzione dell'irregolarità. R28/R29 restano opt-in e indipendenti.

Per H unitario, T vettore preferenziale, la correzione è ispirata a fig. 2.9: alpha = e*|H x T|. In R30 e=0,30 rad per unità di intensità; si limita alpha a 0,35 rad e all'angolo residuo verso T. La componente tangente T-H(H·T) determina il verso. Caso T nullo, parallelo o antiparallelo: nessuna rotazione. Esempio H=(1,0,0), T=(0,1,0), e=0,2: H'=(cos(0,2),sin(0,2),0), correzione di circa 11,46°. In seguito la guardia verticale del prototipo esclude assi discendenti; il fitting uniforme della parte sopra la base conserva gli angoli prima delle deformazioni R28. La quota massima dello scheletro non deformato è l'altezza nominale; la chioma può estendersi oltre.

## Interfacce e compatibilità

Selettore Branch architecture per latifoglie e composizioni quando il componente arboreo è una latifoglia. Altre famiglie ignorano il parametro. CLI `--architecture Colonization|Monopodial|Sympodial`; script diagnostica `-Architecture`. Cronologia e preset v1: campo aggiuntivo opzionale in lettura; assenza = Colonization. Le versioni precedenti del programma possono rifiutare i nuovi snapshot. Nessun pacchetto esterno.

## Collaudo e limiti

12 nuovi Fact: formule, degenerazioni, topologia, numero nodi, determinismo, dispatch, diagnostica delle chiome, combinazione R28/R29, agave invariata, persistenza. Gate atteso 454. Confrontare stesso seed, variante e azimut nelle tre viste, prima spoglio poi frondoso, prima senza e poi con flag R28/R29. Non assumere che il numero di nodi o la forma finale siano equivalenti a space colonization.

Il prototipo non occupa l'inviluppo originale mediante attrattori; non usa CrownDepthRatio, Gaps, ShapeNoise, RootSpread, TrunkLean o Roots per costruire gli assi. La larghezza è un controllo indiretto, non una misura imposta. Il fusto iniziale non è multifusto; la prima biforcazione è sopra CrownBase. Non garantisce assenza di collisioni, non replica le piante pendule (guardia di crescita verso l'alto), non simula l'attività fisiologica delle gemme, né applica le 23 architetture botaniche richiamate nel libro. L'illuminazione, la profondità e il rendering usano i dati della nuova geometria con gli algoritmi esistenti, incluse le loro approssimazioni. I valori sono iniziali, da valutare visivamente e non calibrazioni botaniche. Gate cumulativo R32 confermato dall’utente; confronto grafico e calibrazione ancora aperti.
