# R28 — Branch Morphology: contratto sperimentale

## Obiettivo e fonte

Applicare le tre componenti di orientamento (curvatura dominante, deviazioni angolari, oscillazioni armoniche) studiate nel paper *A Procedural Model for Diverse Tree Species*, Hoetzlein 2022, §2.2 (vedere RESEARCH_R26.md). R28 è un adattamento autonomo, non una traduzione del sorgente o una replica dell'algoritmo di gemmazione del paper. Non sostituisce lo space colonization.

## Pipeline

1. Crescita space colonization originale e calcolo dei raggi adulti con pipe model.
2. Costruzione delle catene parent-before-child secondo i raggi originali.
3. Solo con `HarmonicBranches=true`: deformazione dei nodi in `BranchMorphology.Deform`, usando `rng.Fork("harmonic-branches")`. Le catene conservano gli indici e condividono il nodo d'attacco. Il ramo figlio parte dalla coordinata già deformata del genitore. I raggi adulti e le iterazioni restano quelli originali.
4. Fitting delle masse sui nuovi apici, ordine di crescita ricalcolato, altezza e footprint ricalcolati.
5. Proiezione, tubi, caster, occlusioni, stili e LOD già esistenti, sulle coordinate aggiornate.

Non si spostano soltanto i tratti del disegno. I caster e le forme organiche vengono costruiti dalle nuove posizioni. Le catene non sono ruotate rigidamente con il frame locale del genitore: ereditano il punto d'attacco e modificano i propri segmenti; il trasporto orientazionale completo è una futura estensione. Il renderer usa Chaikin e il trattamento originale delle giunzioni quando SmoothJunctions è false; vedere BRANCH_JUNCTIONS.md per la variante R29.

## Algoritmo

Per ogni catena si calcola lunghezza d'arco originale L, in unità interne (10 unità/m). Il punto di campionamento è il centro del segmento: t = (lunghezza già percorsa + metà lunghezza del segmento)/L. Un riferimento 3D pseudo-casuale stabile per catena viene proiettato sul piano normale alla tangente originale, con fallback ortogonale nei casi degeneri. Si ottiene una base locale normale/binormale.

- Curvatura dominante: A sin(pi t), con segno deterministico per catena; A=0,14 rad sui leader, 0,23 rad sui laterali.
- Deviazione angolare: onda triangolare continua a tratti, fase per catena, ampiezza 0,065 / 0,12 rad.
- Oscillazione armonica: seno con fase indipendente, ampiezza 0,045 / 0,095 rad.

Le componenti sono pesate da sin(pi t) e attenuate per catene con pochi segmenti. Curvatura e armonica agiscono lungo la normale, deviazione lungo la binormale. Il numero di cicli varia con il livello della catena (1,5 + 0,35 per livello fino al quarto), limitato per evitare oscillazioni troppo rapide su catene corte (max(0,25, segmenti/5)). Le fasi sono parametrizzate in lunghezza d'arco; la scelta del numero di cicli e dell'attenuazione dipende anche dal campionamento della catena, non è ancora indipendente dalla discretizzazione.

Il vettore angolare locale v definisce angolo |v|, in radianti; la nuova tangente è d cos(|v|) + v/|v| sin(|v|). L'integrazione procede dal nodo genitore già aggiornato, conservando la lunghezza di ogni segmento prima della protezione finale. Radici fisse. Si misura lo spostamento massimo dei nodi e, se necessario, si interpola globalmente fra scheletro originale e proposta per limitarlo al 6% dell'altezza nominale della specie. Si limita la quota Y a min(0,Y originale) per non introdurre o aggravare nodi sotterranei. Dopo questi due vincoli le lunghezze non sono più esatte. Il 6% vale per i nodi, non è una garanzia sull'estensione della chioma ricalcolata. Non si verifica ancora l'auto-intersezione dei tubi.

## Accesso e compatibilità

`HarmonicBranches` è un parametro di generazione, non di DrawingStyle/LOD. Default false. Checkbox `Harmonic branches (experimental)` nelle famiglie supportate; `--harmonicbranches` CLI (flag di presenza). Copertura: latifoglie, arbusti legnosi, pini, cipressi e componenti ColonizationPlant delle composizioni. LayeredConifer, palme, erbacee, agavi, rocce e cactus non vengono deformati. In una composizione può cambiare il posizionamento degli elementi per il footprint ricalcolato. I documenti v1 pre-R28 rimangono leggibili; l'assenza del campo equivale a false. Le versioni precedenti del software non sono garantite in lettura di documenti R28. La cronologia conserva l'identità seed/tipo: usare preset separati o due report per confrontare le varianti.

## Revisione differita

Eseguire dalla radice dopo collaudo cumulativo:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-diagnostics.ps1 -Type BroadleafTree -Variant Spreading -AllViews -Leafless
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-diagnostics.ps1 -Type BroadleafTree -Variant Spreading -AllViews -Leafless -HarmonicBranches
```

Ripetere senza Leafless; usare seed e azimut identici, confrontare `index.html`, JSON e disegni vettoriali. Confrontare almeno Round, Spreading, Weeping, Umbrella, pino, cipresso e arbusti multi-fusto; crescita 0,5 e 1. Guardare prima gli assi, poi appoggio, attacchi, silhouette, ombre e corrispondenza delle masse. I rapporti R27 mostrano gli assi smussati: un nodo condiviso nello scheletro non garantisce ancora che la linea centrale smussata del genitore passi esattamente sul nodo d'attacco. Con SmoothJunctions la R29 conserva gli attacchi e raccorda i raggi; confrontare i quattro abbinamenti. La protezione del terreno riguarda i nodi, non una prova di collisione di tutta la superficie legnosa. Nessuna approvazione estetica o misura di prestazioni prima dei report reali.
