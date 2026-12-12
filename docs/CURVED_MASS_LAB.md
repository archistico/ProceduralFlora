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
