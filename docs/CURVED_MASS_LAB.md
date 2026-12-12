# LE11D1 — Laboratorio di deformazione volumetrica

**Perimetro:** strumento C#/.NET 10 separato dalla soluzione produttiva, senza nuove dipendenze; legge Camera e Vec2/Vec3 dal Core. Nessun cambiamento a FloraFactory, OrganicFoliageForm, stili, occlusione, default, preset o test. LE11C2 è il checkpoint produttivo: gate completo, zero warning XML e parità 24/24 riportati dall'utente il 12/12/2026; non sono stati acquisiti TRX/log di questa esecuzione. Il laboratorio non modifica e non sostituisce quel gate.

## Modello

Si parte da un ellissoide con semiassi A=10, B=5.5, C=4.5 unità mondo (10 unità/m); lunghezza 2 m. Con t=x/A, la trasformazione è F(x,y,z)=(x, By*t²+sy(t)*y, Bz*t²+sz(t)*z). La curva dei centri è C(t)=(A*t,By*t²,Bz*t²). G0 è l'identità. G1 deforma il volume senza alterare la sezione o il volume integrale (determinante Jacobiano 1). G2 usa sy=sz=1-.28*t. G3 moltiplica questi fattori rispettivamente per 1+.17*sin(3πt+.6) e 1+.12*sin(3πt-.8). Sono modulazioni illustrative, non parametri approvati, né fusione di lobi. Il determinante del Jacobiano è sy*sz, strettamente positivo per i parametri adottati, e l'inversa sottrae il centro e divide per i due fattori. Le sezioni sono perpendicolari a X, NON al frame tangente alla curva: la spline con frame mobile è LE11D2. Il modello non produce fori veri né connessioni fra masse.

| Caso | By | Bz | Scopo |
|---|---:|---:|---|
| V30 | 3 | 1 | Curvatura prevalentemente verticale |
| V50 | 5 | 5/3 | Stessa direzione, curvatura maggiore |
| H30 | 1 | 3 | Stessa ampiezza totale di V30, prevalente in pianta |

I quattro campioni di ciascun caso condividono semiassi e camera. Non sono lobi estratti dal fit di un albero reale. G0 è un controllo geometrico ideale, non un export completo di Legacy o Enhanced.

## Proiezione e diagnostica

Camera ortografica esistente: elevazione 0°, pianta 90°, assonometria azimut 31° e elevazione 32°, end-on azimut 90° in elevazione. Ogni massa è definita una sola volta nel mondo. Si campionano anelli superficiali, poi si approssima la proiezione dell'unione dei volumi fra anelli adiacenti con hull locali. NON si calcola l'hull globale della massa. Il contorno campionato è l'unione degli intervalli verticali su 385 colonne; se un campione ha intervalli disgiunti il programma si arresta, non riempie il vuoto. Questo è un algoritmo diagnostico approssimato: non è un solutore esatto di superficie, non certifica la topologia fra colonne, non produce un cap di profondità o normali. Confronto 64/32/192 contro 128/64/384 (latitudini, angoli, colonne); errore di area fra risoluzioni <1.5%, riferimento ellissoide G0 <1%. Questi limiti sono numerici, non estetici.

SVG a scala 1:25, frame identico di 34×28 unità, 136×112 mm, linework nero su carta, nessuna illuminazione/texture/ombreggiatura. La pagina HTML ridimensiona tutte le celle ugualmente; scala fisica nei singoli SVG. Checkbox per visualizzare gli assi, solo in HTML; non è dettaglio botanico. Nessun DXF di questo laboratorio: la pipeline produttiva SVG/DXF resta invariata. L'esempio indipendente in `evidence/le11d1-independent-math.json` verifica le formule e le unioni di slab con librerie matematiche esterne all'applicazione (non necessarie per eseguire il progetto). 48/48 proiezioni, max differenza area coarse/fine 0.6684%, max errore G0 rispetto all'area analitica 0.1647%. Non è esecuzione .NET. La prima lettura suggerisce che G1 genera ancora forme compatte con un lato relativamente piatto; G3 introduce ondulazioni piuttosto periodiche. Non considerarli già risolutivi del problema ciottoli.

## Esecuzione

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11d1-curvature.ps1
```

Aprire `artifacts/le11d1-curvature-review/index.html`. Per ripetere usare `-OutDirectory artifacts/le11d1-curvature-review-2` (nessuna sovrascrittura). Attesi 48 SVG, index.html, report.json e manifest con 50 voci. Il programma controlla 24.768 round-trip dell'inversa, 1.548 positività delle scale, 6 volumi G0/G1, convergenza di 48 proiezioni, 12 riferimenti analitici G0, identità G0 fra i tre casi e contenimento nel frame. Gli esiti sono attesi fino a esecuzione Windows. Nessun benchmark o gate cumulativo richiesto per il solo laboratorio; src/tests invariati. Inviare lo ZIP della directory di output se eseguito; eventuali errori vanno risolti prima di procedere. Solo dopo un confronto visivo decidere se proseguire con spline, sezioni trasportate, curvatura più significativa e profili non periodici. Non integrare queste formule nel renderer automaticamente.

## LE11D2 — Sezioni orientate lungo una spline cubica

LE11D1: esecuzione e apertura di index.html riportate OK dall'utente, 12/12/2026; non ricevuti report/hash originali e nessuna preferenza estetica esplicita. LE11D2 è un secondo laboratorio isolato (`tools/SplineMassLab`), senza dipendenze aggiuntive; riusa il proiettore LE11D1 mediante overload a delegati (wrapper originale invariato semanticamente). Il motore produttivo e tutti i test restano byte-identici. Il laboratorio non è inserito nella solution produttiva.

Asse cubico C(t)=A*t*X + Bend*t²*E + Skew*t³*F, t in [-1,1], A=10, B=5.5, C=4.5 unità mondo (10 unità/m). E,F ortogonali nel piano YZ, ruotati di Orientation; curva cubica non planare quando Bend e Skew sono non nulli. Il frame tangente ha T=C'/|C'|, U=normalize(Z×T), V=T×U. T.X>0 e Z×T non nullo; non è un frame a trasporto parallelo o a rotazione minima. La superficie campionata è C(cos(phi)) + B*sin(phi)*su(t)*cos(theta)*U + C*sin(phi)*sv(t)*sin(theta)*V; i poli sono chiusi. Parametri sperimentali, non impostazioni produttive.

| Variante | Asse | Frame | Profilo |
|---|---|---|---|
| S0 | diritto | tangente | ellittico originale |
| D | cubico | X/Y/Z fisso | ellittico originale |
| S1 | identico a D | tangente | ellittico originale |
| S2 | identico | tangente | taper 0.22 |
| S3 | identico | tangente | taper 0.22, modulazione 0.15 |

S3 usa picchi gaussiani locali non periodici: su=(1-.22t)*(1+.15*(.65 exp(-((t+.42)/.25)^2)-.35 exp(-((t-.28)/.18)^2))); sv=(1-.22t)*(1+.15*(.7 exp(-((t-.12)/.33)^2)-.3 exp(-((t+.58)/.22)^2))). Non è fusione di lobi. Casi V30 (Bend 3, Skew .65, angolo 0), V47 (4.7,.5,0), H35 (3.5,.9,.42π); S0 identico fra casi. D riprende il principio LE11D1 a sezioni fisse, ma con lo stesso asse cubico di S1; non è un replay storico G1. Volume D e S0 conservato, S1–S3 no: integrale della sezione per la velocità dell'asse (termini lineari nella sezione centrata si annullano). Non confondere uguali semiassi nominali con uguali ingombri o volumi finali.

**Guardia di non-intersezione specifica per questi cubici:** M=sqrt(4 Bend²+9 Skew²) limita la velocità trasversale, K=sqrt(4 Bend²+36 Skew²) limita l'accelerazione; R=max(B,C)*(1+Taper²/2)*(1+abs(Modulation)) limita il raggio. Per ogni coppia t<u almeno un estremo ha il prodotto scalare fra la velocità trasversale e la corda trasversale non negativo: per il quadratico scegliere il segno di t+u, per il cubico la derivata ha sempre il segno della secante; E e F ortogonali. In tale estremo, la componente della corda lungo la tangente è almeno A²/sqrt(A²+M²)*(u-t). Se le sezioni si incontrassero, la stessa componente sarebbe al massimo R*K/A*(u-t), usando |T'|<=K/A. La differenza positiva delle due costanti è condizione sufficiente per sezioni disgiunte. Implica anche assenza di piega locale (A-R*K/A>0). Per D basta X monotono. La guardia non si generalizza a spline arbitrarie o fusioni fra masse.

**Normali e proiezioni:** prodotto vettoriale delle derivate centrali numeriche della superficie, 127 latitudini interne ×16 angoli per massa; controllo norma finita, non nulla e dot radiale positivo; i poli sono esclusi. Non è un risolutore del fronte né una certificazione dell'illuminazione. Stesso algoritmo di slab di D1, risoluzioni identiche, rifiuto intervalli disgiunti, 4 camere, frame 34×28 unità, scala 1:25. Controllo area S0 analitica e identità S0 intra-caso. Nel browser assi e sezioni (anche nascoste) attivabili soltanto in HTML; SVG puliti. Nessun DXF nel laboratorio.

Verifica indipendente delle formule, delle unioni di intervalli campionate e delle normali: 60 proiezioni, 1935 campioni di frame/scale, 30480 normali, 15 margini positivi; max variazione area .5012%, max errore S0 .1647%, minimo margine .85116 unità/t, minimo dot radiale .24253. Vedere `evidence/le11d2-independent-math.json`. Non è compilazione o esecuzione .NET. La vista V47 suggerisce ancora masse compatte, anche con vera curvatura; nessuna promozione estetica. Prima di aumentare la curvatura studiare un raccordo reale di lobi subordinati con spessori/direzioni indipendenti (LE11D3), evitando semplici perle sovrapposte e preservando concavità.

Eseguire da root `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11d2-spline.ps1` e aprire `artifacts/le11d2-spline-review/index.html`. Attesi 60 SVG, index.html, report.json e manifest 62/62; 1935 frame/scale, 30480 normali, 15 margini, 12 riferimenti analitici. Per ripetere scegliere `-OutDirectory artifacts/le11d2-spline-review-2`. Nessuna necessità di gate 575 o benchmark; inviare il report o archivio di output se necessario, non interpretare il successo di esecuzione come giudizio estetico. Nessuna integrazione produttiva.

## LE11D3 — Raccordo volumetrico implicito

Laboratorio isolato C# `tools/OrganicMassLab`, non inserito nella solution, nessuna dipendenza aggiuntiva né modifica produttiva. LE11D2 non ha ancora un esito Windows acquisito; la richiesta di continuare non equivale a validazione estetica o tecnica.

Tre casi fissi Arch, Asymmetric, Branching: ciascuno ha un lobo principale e due subordinati con centro, semiassi, yaw/pitch, curvatura quadratica, skew cubico e taper indipendenti. Si riprende il principio invertibile a sezioni fisse di D1, non il frame tangente di D2: una scelta sperimentale per rendere economica la valutazione implicita. Nel frame locale ortonormale (u,v,w), t=x/a, q=clamp(t,-1,1), s=1-taper*q. Campo f=min(a,b,c)*(1-sqrt(t²+((y-bend*q²)/(b*s))²+((z-skew*q³)/(c*s))²)). L'interno ha f>=0. Non è una signed distance esatta. La curvatura è 3D; nessuna deformazione a valle della camera.

| Variante | Campo |
|---|---|
| O0 | Solo lobo principale |
| O1 | max(f,g,h), unione netta |
| O2 | smoothMax(smoothMax(f,g,.65),h,.65) |
| O3 | Stessa composizione, k=1.3 |

SmoothMax(a,b,k)=max(a,b)+k/4*max(1-abs(a-b)/k,0)^2. Il raccordo è locale nel campo, non nel vero spazio metrico; non conserva volume, dipende dall'ordine (principale, subordinato 1, subordinato 2) e non certifica regolarità o assenza di singolarità. La geometria netta è connessa per costruzione: ciascun supporto è un'immagine continua invertibile dell'ellissoide e i centri dei subordinati sono interni al principale (6 controlli). La fusione contiene l'unione netta; non è una dimostrazione di assenza di eventuali componenti ulteriori. Nove limiti conservativi verificano l'inclusione in una sfera di raggio 18: due smoothMax possono alzare il max originario al massimo di k/2, quindi almeno un campo originale è >=-k/2 in ogni punto interno.

Proiezione: campo massimo lungo raggi ortografici campionati in cubo camera [-18,18]^3, griglie 96 e 160 intervalli per asse, 4 viste come D2. Interpolazione lineare su triangoli della griglia proiettata, segmenti ricuciti per chiave di spigolo condivisa; anelli multipli e fori con fill-rule evenodd, nessun hull o riempimento di intervalli disgiunti. Area integrata esattamente sul campo lineare a tratti, non sul volume originale continuo; variazione coarse/fine <3.5%, bordi esterni negativi, anelli chiusi, area non decrescente O0–O3 (36 controlli). Non certifica la topologia continua; piccole concavità o fori possono sfuggire al campionamento. Non produce profondità o normali; nessuna luce, texture o DXF. SVG frame 36x36 unità, scala 1:25. Non confrontare direttamente i tempi di questo campionamento diagnostico con il renderer produttivo.

Verifica indipendente delle formule e integrazione per triangoli in `evidence/le11d3-independent-math.json`: 48/48 proiezioni, max differenza area 0.2623%, 6 intersezioni dei centri, 9 bound, 36 monotonicità. Contorni chiusi verificati con un estrattore indipendente, non esecuzione del codice C#. O2 candidato preliminare, O3 rischia di smussare troppo; Arch e Asymmetric restano molto compatti, Branching più articolato. Nessuna approvazione estetica.

Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11d3-organic.ps1`; aprire `artifacts/le11d3-organic-review/index.html`. Attesi 48 SVG, index.html, report.json e manifest 50/50; checkbox assi proiettati anche nascosti. Ripetizione con -OutDirectory diverso. Non occorre gate produttivo o benchmark. Prossimo: verificare gli esiti D2/D3 e confrontare nella chioma in laboratorio (D4), senza adottare il campo implicito in produzione prima di scegliere le forme e la strategia di proiezione/occlusione.

## LE11D4 — Geometria nella chioma reale

L’utente ha espresso un riscontro positivo su D3 e ha chiesto di continuare; non ha specificato una variante preferita e non ha inviato report originali D2/D3. Nuovo tool isolato `tools/CrownMassLab` (fuori solution), con link ai due sorgenti geometrici D3, nessuna dipendenza aggiuntiva. Non cambia Core, CLI, GUI, preset, test o laboratori precedenti. Il modello O2 resta candidato, non è promosso.

Tre alberi effettivi dalla factory BroadleafTree, seed Quercolia ventosa, Round/Spreading/Irregular con impostazioni di default. Snapshot in sola lettura tramite reflection dei campi privati `_p`, `_parent`, `_radius`, `_masses` e proprietà Center/Radius/Form. Fallisce se contratto non rispettato o se Legacy/Enhanced differiscono per nodi, parentela, raggi legnosi, centri grezzi o raggi nominali (tre confronti attesi). Nessuna nuova API produttiva. I centri grezzi sono deliberatamente comuni, non MassCenter del renderer (che può rialzare/abbassare per forma e stagione). Scheletro adulto estivo, assi con spessori illustrativi, non contorni/raccordi legnosi produttivi.

Cinque pannelli: Skeleton, Legacy, Enhanced, O1, O2. Legacy ed Enhanced usano `PhysicalOutline(192)` dei loro form effettivi, senza fringe. O1/O2 riusano D3 invariato con template Arch/Asymmetric/Branching assegnati ciclicamente per indice; yaw quantizzato a quattro quadranti in base al vettore orizzontale dal centro medio delle masse al centro della massa. È una collocazione diagnostica, non fit botanico o raccordo ai terminali. Ogni template ha un solo fattore di scala uniforme positivo per ogni massa, sqrt(somma delle tre aree ortogonali Legacy / somma delle tre aree O1); O2 mantiene lo stesso fattore. Questa calibrazione è fissata in spazio 3D prima del confronto e non cambia con la camera; non preserva volume, singole aree, ingombri o ancoraggi. O2 raccorda i lobi della stessa massa, non masse adiacenti. O3 omesso deliberatamente per limitare la prova al raccordo locale.

Proiezioni template a 64/96 intervalli (cache per template/yaw/vista), stesso campo e Trace D3, controllo convergenza <3.5%, monotonia area O1/O2. Camera locale con azimut = azimut camera - yaw, esattamente la rotazione Y inversa. Traslazione proiettata e scala uniforme applicate ai contorni ottenuti, equivalenti alla trasformazione 3D ortografica. Quattro viste (elevazione 0, laterale 90, pianta 0, assonometria azimut 31 elevazione 32), un solo frame globale e 1:100 (1 unità mondo = 100 mm, 1 mm su carta). Per tutte le varianti ordine painter per profondità del centro grezzo; legno dietro alle masse. Non è risoluzione di occlusione vera, né geometria del renderer produttivo. Checkbox silhouette fogliame rimuove bordi interni e legno nella pagina HTML, conserva il contorno globale e vuoti proiettati nei limiti del campionamento; SVG singoli mantengono gli elementi. Somma delle aree individuali NON è area unione della chioma.

Verifica numerica indipendente dei template (non snapshot reali, non .NET): 3 template ×4 yaw ×4 camere ×2 varianti = 96 confronti coarse/fine; differenza massima 0.6841%, monotonia e margini del frame verificati. `evidence/le11d4-independent-templates.json`. Nessuna tavola reale di D4 acquisita in ambiente corrente.

Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11d4-crown.ps1`; aprire `artifacts/le11d4-crown-review/index.html`. Attesi 60 SVG, index.html, report.json e manifest 62/62; 3 confronti layout, una calibrazione per massa, controlli convergenza per ogni template/yaw/vista effettivamente usato. Report include scala, centri, aree, template, orientamento e hash. Nessun gate produttivo o benchmark da ripetere; inviare ZIP output per analisi. Costi di questo tool di campionamento diagnostico non sono misura di generazione produttiva (<500 ms). Verificare insieme qualità dell'insieme e vuoti; se O2 promettente, LE11E deve studiare normali/illuminazione e profondità prima di integrare nel renderer.

## LE11E — Illuminazione della stessa chioma

D4 test riportati passati dall’utente; report e tavole originali non acquisiti. Il nuovo progetto `tools/CrownLightLab` è fuori solution, riutilizza Snapshot D4 e i due sorgenti D3 senza modificarli. Identici seed, tre portamenti, quattro viste, calibrazione, assegnazione ciclica e yaw, centri grezzi, frame comune 1:100. Sei pannelli: Legacy e Enhanced neutri, O2 Flat, Direct, Wrap e Crown. 12 controlli di identità di punti proiettati e somme aree fra i quattro pannelli O2. Nessun nuovo motore o modifica produttiva.

Campo O2 originale: smooth max con k=.65. Per ogni template/yaw/vista effettivo si campionano 96×96 raggi ortografici dal lato camera, 192 intervalli in profondità [-18,18]; prima transizione campionata verso campo positivo, 20 bisezioni. Normale esterna = gradiente negativo con differenze centrate passo .002, normalizzato. Controlli: residuo <=1e-5, norma unitaria, prodotto normale/vista >=-.03; possibile perdita di intersezioni sottili fra campioni. Luce fissa verso sorgente normalize(-.55,1,.45) nello spazio mondo, rotazione inversa yaw per confronto con normali locali. Nessuna luce relativa alla camera.

Flat grigio 216; Direct = max(0,N·L), Wrap = clamp((N·L+.6)/1.6,0,1). Sette livelli grigi da 104 a 244; strisce SVG orizzontali per banda, clip al contorno O2 del D4. I raggi non risolti mantengono fondo uniforme. Crown sovrappone al Wrap il tono macro con opacità .55, macro = clamp((normalize(centro massa - centro medio chioma)·L+1)/2,0,1). Coefficienti ipotetici, non parametri approvati. Nessun modello fisico di diffusione vegetale; il termine macro è una convenzione grafica. Tutti i contorni e spessori dei quattro pannelli sono identici; nessuna texture/tratteggio, nessuna ombra portata. Profondità locale soltanto per ricavare le normali; painter order per centro come D4, non occlusione reale.

Verifica numerica indipendente in `evidence/le11e-independent-light.json`: 48 mappe (3 template ×4 yaw ×4 viste), 28.009 campioni validi, residuo max 8.90e-8, facing min .01296, errore norma quadrata max 4.45e-16. Non è esecuzione C#, né export reale degli alberi; non è garanzia di tutte le intersezioni.

Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11e-light.ps1`; aprire `artifacts/le11e-light-review/index.html`. Attesi 72 SVG, report e index, manifest 74/74. 12 confronti geometria, 3 layout, calibrazioni e controlli template; mappe/campioni effettivi dipendono dagli orientamenti usati. Valutare se il tono locale enfatizza i ciottoli e se il macro riduce eccessivamente la profondità. Nessun benchmark del laboratorio (campionamento deliberatamente costoso). Vincolo produzione <500 ms, ancora da verificare quando si integrerà.

## LE11F — Contorni selettivi, dettaglio e tratteggio

E riscontro positivo generale utente, non report originale o scelta esplicita di Crown. F è un progetto isolato `tools/CrownInkLab` fuori solution. Stessi tre seed/portamenti e quattro camere di E, centri/raggi grezzi, calibrazione, yaw, campionamento e tono Crown. La copia locale di Lighting.cs aggiunge soltanto la coordinata del root frontale al record Sample; E resta immutato. Legacy/Enhanced sono due riferimenti fisici neutri, non render ArchitecturalEngraving di produzione. O2/Crown Full-None è il controllo; 2×2×2: Full/Selective, None/Detail/Hatch/Both. 10 pannelli per vista e portamento, 120 SVG in scala 1:100 e frame comune.

### Contorni

Full usa il contorno completo O2. Selective spezza ciascun arco poligonale in tratti <=0.45 unità mondo (mm in tavola 1:100); un tratto è candidato alla soppressione solo se i tre campioni inizio, metà e fine appartengono allo stesso altro supporto proiettato, con even-odd per i fori. Intervalli deterministici di lunghezza nominale 0.8–2.4 unità e probabilità quiet=.55 interrompono soltanto candidati, mantenendo la larghezza .18 e il colore del controllo. Non equivale a una silhouette unione esatta: fra campioni possono passare contorni molto sottili. Non tutti i bordi interni sono soppressi. Non modifica il poligono fisico, clip o base tonale.

### Dettaglio e tratteggio

Dettaglio: usa `Shapes.Mark(LeafMark.Arc,...)` e Rng esistenti, passo nominale 2.65 unità, jitter ±44%, dimensione 2.25×[.74,1.18], spessore .13 mm. Probabilità sperimentale in mezzitoni ispirata a Legacy, modulata da una funzione spaziale lenta. Tone usato per selezione = .45×Wrap + .55×macro non quantizzato; il fondo mantiene esattamente il tono a bande E. Tratteggio: passo 1.55 unità, jitter ±40%, lunghezza .9–2.3, angolo -45° ±.12 rad, spessore .10, probabilità clamp((dark-.43)*1.5,0,.8). È un tratteggio diagnostico 2D, non implementazione produttiva del tratteggio di incisione. I due flussi Rng sono separati, seed per caso/vista/massa, stessi segni a parità di fattore. Tutti i segni sono clip-path SVG even-odd, conservano i vuoti nei limiti del campionamento. Non foglie 3D, non nuove ramificazioni, non ciuffi. Conteggi e lunghezze si riferiscono ai candidati prima del clipping e dell'occlusione del painter, non al segno finale visibile.

### Profondità

Aggiunta di un audit a griglia 2 unità nel bounding box proiettato della chioma. Per ogni punto coperto da più mappe O2 con hit, stima front depth = depth(centro)+scale×depth root locale, usando cella più vicina. Confronta indice frontale e indice che sarebbe in primo piano nel painter per centri limitatamente alle masse con hit; misura divergenze, divergenze con gap >.5 unità e gap massimo. È una stima campionata, ignora i punti senza root e non risolve la visibilità. Mantiene ordine painter E, niente ombre portate. L'audit serve a decidere se la profondità reale debba precedere l'integrazione.

### Verifica ed esecuzione

Il programma confronta per ciascun caso/vista i punti e le somme aree O2 delle otto varianti. Analizza anche gli XML dei frammenti SVG: sequenze base/tono identiche, contorno indipendente da dettaglio/tratteggio, ogni livello di dettaglio/tratteggio identico quando attivo e assente quando inattivo. Questi sono controlli previsti, non eseguiti .NET in ambiente corrente. Verifica indipendente sintetica su quadrati: nessuna soppressione di contorno esposto o nel foro, soppressione limitata ai candidati in sovrapposizione piena o parziale, determinismo; esempio aritmetico di front depth discordante (gap 1.8 unità). Vedere `evidence/le11f-independent-ink.json`. Nessun risultato sugli alberi effettivi ancora acquisito.

Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11f-ink.ps1`; aprire `artifacts/le11f-ink-review/index.html`. Attesi 120 SVG e manifest 122/122, 3 layout, 12 controlli geometria, 12 gruppi di controllo livelli, 12 audit ink e 12 depth. La pagina mostra due righe a quattro combinazioni più riferimento per vista, e le metriche campionate. Non ripetere benchmark o gate cumulativo. Il vincolo produttivo sotto 500 ms resta, non applicarlo al laboratorio volumetrico campionato. Dopo il confronto, LE11G consolida evidenze e scelta; non promuovere automaticamente O2/Crown.

## LE11F1 — orientamento continuo nella chioma

L’osservazione dell’utente sulla pianta è confermata dall’archivio E originale (74/74 hash): 80 masse, solo quattro yaw. Il codice `Round(atan2(-Z,X)/(π/2))*90` di D4/E/F quantizza a quarti di giro. Non alterare retroattivamente i laboratori storici. Il progetto isolato `tools/CrownOrientationLab` conserva O2 e i template ciclici, lo scheletro vero, la parità Legacy/Enhanced, centri e raggi. Calibra una sola volta O1 sulle tre aree Legacy con yaw a quadranti e risoluzione 96, riusa quella scala per tutte le varianti. Non ricalibrare le aree dopo la rotazione: è naturale che cambino.

| Variante | Yaw | Pitch | Roll |
|---|---|---|---|
| Quadrant | arrotondato a 90° | 0 | 0 |
| Yaw | atan2 radiale continuo | 0 | 0 |
| YawPitch | come Yaw | inclinazione terminale più vicino, clamp ±35° | 0 |
| YawPitchRoll | come Yaw | come YawPitch | RNG deterministico ±30° |

La rotazione è RY(yaw) RZ(pitch) RX(roll), dove il roll è intorno all'asse X locale di riferimento, non una torsione differenziale dell'asse curvo. Ruota centri e frame dei tre lobi attorno al centro della massa; il campo e tutti i coefficienti restano invariati. Direzione del terminale come fallback per radialità orizzontale quasi nulla. Pitch usa l'elevazione del segmento finale più vicino, orientato verso l'esterno; non dispone della vera associazione terminali/gruppi. Roll dipende da seed, caso e indice, non dalla camera. Le quattro rotazioni sono applicate prima di ogni proiezione.

Per ciascuna variante due tavole: Neutral (riempimento uniforme e contorni completi) e Ink (Crown, contorno selettivo, archi e tratteggio F). Stessa luce fisica, RNG del segno, scala e parametri grafici in tutte le tavole Ink; i segni effettivi cambiano al cambiare della superficie e del tono. Due riferimenti fisici Legacy/Enhanced neutri. 3 portamenti × 4 viste × (4×2+2) = 120 SVG. Frame globale, scala 1:100. Griglia 64 per proiezione/luce, 128 passi ray march; convergenza rappresentativa 64/96. Risoluzione comune ridotta per contenere il costo del laboratorio con orientamenti non riutilizzabili. Non byte-parità con SVG F. Audit profondità ancora solo diagnostico, nessuna nuova occlusione.

Verifica indipendente: 80/80 angoli non cardinali sui centri reali E; 384 campioni di invarianza del campo e 48 proiezioni sintetiche, max differenza area 0,4838%. [Anteprima indipendente in pianta](../evidence/le11f1-plan-reconstruction.png): contorni sovrapposti senza occlusione o scheletro; non export C#. L'effetto ortogonale sparisce ma compare rischio di rosetta radiale. Non prova qualità o prestazioni del prodotto.

Eseguire `review-le11f1-orientation.ps1` e confrontare `artifacts/le11f1-orientation-review/index.html`. Gate produttivo e benchmark non necessari, esecuzione C# OK riportata dall’utente il 12/12/2026; report e SVG originali acquisiti in LE11G R1. LE11G deve ancora acquisire una preferenza esplicita, F originale facoltativo assente; nessuna integrazione automatica.

## LE11G — consolidamento

Vedere [LE11G_CONSOLIDAMENTO](LE11G_CONSOLIDAMENTO.md): raccolta degli output già generati, scelta visiva aperta, confronto e piano di integrazione a gate separati. Nessun nuovo algoritmo geometrico.

**LE11G R1:** gli output reali confermano la rimozione dell’ortogonalità ma mostrano radialità eccessiva e masse allungate; pitch saturo in 33/80 masse. L’audit di profondità conferma inversioni significative in tutte le varianti. Non trasferire ciclicità dei template, nearest tip o yaw radiale obbligatorio nella produzione. Il contratto LE12A dovrà lavorare sui membri effettivi del cluster. Dati, limiti e gate in LE11G_CONSOLIDAMENTO.
