# LE11G — Consolidamento diagnostico e piano LE12

## Baseline e stato delle evidenze

LE11F1: «test ok, continuiamo», esito riportato dall'utente il 12/12/2026. Il report e gli SVG F1 sono stati ricevuti successivamente in LE11G R1, verificati e analizzati (vedere esito di acquisizione sotto). Non si attribuisce al messaggio utente una preferenza di variante o un nuovo gate cumulativo. Produzione e 575 test restano quelli LE11C2, gate e rollback parity 24/24 riportati superati. Il manifest F1 e gli originali E sono verificati direttamente; nessuna modifica al Core, App, Cli, test o laboratori precedenti in G.

| Elemento | Decisione / evidenza | Stato |
|---|---|---|
| Gerarchia LE10 | rollback autorizzato, A equivalente a LE09 negli export verificati, gate riportato OK | chiuso |
| Curvatura reale 3D | requisito esplicito, non deformazione a valle della camera | vincolante |
| D1/D2 | deformazione non affine e spline; studio comparativo, D2 esito Windows non acquisito | non scegliere automaticamente D2 |
| D3/D4 | O2 candidato; riscontri positivi generali, D4 test OK riportato | preferenza O1/O2 non esplicita |
| Illuminazione E | archivio E 74/74, quattro modelli, giudizio generale positivo | Crown candidato, non selezione definitiva |
| Segno F | contorni selettivi e archi Legacy, hatch indipendente | evidenze F mancanti; non selezionare entrambi per default |
| F1 | test OK riportato, yaw continuo elimina il vincolo a quadranti (ricostruzione indipendente E: 80/80) | confronto effettivo e audit acquisiti in G R1; preferenza specifica aperta |
| Profondità | painter diagnostico per centro; front root disponibile su mappa | audit F1 acquisito; F assente; non è correzione di visibilità |

I tre portamenti di E/F/F1 sono generati con lo stesso seed e non costituiscono un campionamento ampio. Le forme O1/O2 di D3 sono tre template sperimentali, non implementazioni delle cinque famiglie O/I/T/L/Delta. Non cancellare quota rara, controlli o configurazioni per sostituirli con assegnazione ciclica. Evitare sia il vincolo a quadranti sia un ordinamento radiale uniforme. Pitch dal terminale più vicino è un proxy, roll è rigido, non torsione della superficie.

## Raccolta senza rigenerazione

Da cartella ProceduralFlora eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11g-consolidation.ps1`. Usa le directory di output esistenti F1 e (se disponibile) F, accetta percorsi alternativi con `-OrientationDirectory` e `-InkDirectory`, non compila .NET, non genera alberi, non riesegue test o benchmark. Se F1 non è disponibile nella directory corrente indicare quella originale, oppure trasmettere direttamente l'archivio F1 originale. F è facoltativo: se assente la scelta isolata del segno resta aperta, non rigenerarlo solo per completare questo pacchetto.

Il tool controlla hash del pacchetto, manifest originali, matrice nominale di 120 SVG per laboratorio, corrispondenza report/hash e 48 audit F1 (12 per variante); se presente F controlla anche 12 audit. Copia gli originali senza modificarli. Produce `artifacts/le11g-consolidation/index.html`, `summary.json`, manifest esterno e `artifacts/le11g-consolidation.zip` (archivio di sole evidenze, non pacchetto software). Trasmettere l'archivio per completare la diagnosi. Non è un nuovo test di produzione. Se un output esiste, indicare un'altra `-OutDirectory`.

Il rapporto distingue campioni sovrapposti con hit (denominatore), discordanti, gap significativo >0.5 unità mondo (0.05 m), gap massimo e percentuale pesata per numero di campioni. Se nessuna sovrapposizione il rapporto è n/d. Non sommare percentuali per vista; non interpretarle come quota di inchiostro errato. F e F1 hanno risoluzioni diverse; non pretendere parità pixel/byte tra i due. Le proiezioni fisiche neutre Legacy/Enhanced non sono confronti con l'incisione produttiva: per la scelta finale serve anche una tavola originale dello stile classico.

## Criterio di selezione

Valutare le tavole Neutral per la forma complessiva e la distribuzione, poi Ink per la lettura botanica. Controllare nelle quattro viste: portamento, assi curvi, assenza di ortogonalità/rosetta eccessiva, concavità e vuoti, gerarchia visiva senza sfere indipendenti, leggibilità delle ramificazioni, dettagli fogliari e tratteggio non dominante. Scartare una scelta se un'unica vista nasconde un difetto evidente nelle altre. F consente di distinguere l'effetto del contorno, del dettaglio e del tratteggio ma con yaw storico; F1 confronta il pacchetto Ink insieme (Crown + Selective-Both) e non conferma ciascuno di quei fattori isolatamente con yaw continuo. Non scegliere in base ai soli contatori. Ipotesi di partenza: O2, yaw continuo, illuminazione più diffusa, segno botanico; pitch/roll, macro Crown e soppressione selettiva restano aperti. Il giudizio visivo dell'utente prevale.

## LE12 — sequenza proposta, nessuna implementazione produttiva in G

| Fase | Intervento limitato | Gate specifico prima di continuare |
|---|---|---|
| LE12A | Contratto volume 3D indipendente dalla camera: forma locale, supporti curvi raccordati, limiti conservativi, orientamento, associazione ai membri effettivi del cluster | determinismo, continuità, scala, quota terreno, crescita, supporto dei terminali; nessun cambio dei centri né RNG Legacy |
| LE12B | Proiezione e hit superficiale coerenti con il medesimo campo, anelli multipli/fori, normale e profondità locali; accelerazione con bound per lobo e riuso per richiesta | controlli di convergenza, confronto con D3/F1, front hit, tangenti, fori, rotazioni arbitrarie, assenza di clipping del volume |
| LE12C | Visibilità e occlusione vettoriale locale, prima su due/tre masse e rami sovrapposti | precedenze che si scambiano nello stesso overlap, contatti e aperture; clip coerente di linee e fill; valutare audit F1 prima di scegliere granularità |
| LE12D | Porting selettivo del linguaggio ArchitecturalEngraving con normali coerenti e segni Legacy | prova visiva contro Legacy completo, dettaglio/ombre separati; preservare microcontorno e altre opzioni |
| LE12E | Integrazione sperimentale Enhanced soltanto, famiglia BroadleafTree e albero broadleaf nella Composition, controlli esistenti | gate cumulativo, parità Legacy e altre famiglie; preset, scale, crescita, SVG/DXF/PNG, review su più seed; generazione <500 ms nel percorso concordato |

I nomi delle fasi sono proposte di pianificazione, non nuove release già approvate. Nessuna promozione del default. Non introdurre prima della selezione forme aggiuntive, nuovi controlli UI, nuove dipendenze o nuovi ciuffi. Il ramo produttivo resta LE11C2 fino a prova e autorizzazione. Il campionamento dei laboratori non è un algoritmo da trasferire direttamente: per F1 ogni massa può richiedere 64×64×128 valutazioni di profondità nel caso peggiore, prima delle bisezioni/normali e della proiezione; il costo reale è variabile. Non promettere il limite di 500 ms senza misurarlo dopo l'integrazione.

### Punti di innesto reali nel Core

- `ColonizationPlant.BuildMasses` conserva i membri `m` nel ciclo di fit, ma `Mass` contiene solo Center, Radius, Form. Il laboratorio usa reflection e nearest tip. Per il futuro, associare al volume i terminali del cluster prima che i membri siano scartati (senza cambiare KMeans, RNG o scheletro). Ricavare orientamento da direzioni effettive e variazione deterministica su stream separato. Calcolare il bound Y dopo deformazione; non riusare c.Y >= r*1.05 come prova di assenza di intersezione terreno. Non alterare Fullness, crescita, `FootprintRadius` o Composition senza verifica del contratto e test.
- `OrganicFoliageForm.Project` oggi produce contorni da forme analitiche; `EmitMasses` costruisce un solo `Polygon`, chiama `ToUnit`, `Details` e `TryFringeSurface`. Non basta sostituire `PhysicalOutline`: prevedere un contratto di proiezione compatibile con più anelli e una rappresentazione condivisa per contorno, radice, normale e texture. Le superfici classiche restano identiche.
- `DepthItem`, `LocalSurfaceDepth`, `MaterialRegion`, `SceneRenderer` costituiscono il confine del compositing. Il cap parabolico di R32 non equivale a front root implicito. Conservare semantica dei tratti e dei fill, ombre grigie #B8B8B8 dietro le linee, clipping dei fori e ramo Legacy. Il painter di F1 non sostituisce il renderer; nessun effetto di ordine risolto dal solo contorno selettivo. In particolare la vera occlusione legno-foglie e le ombre portate sono ancora da progettare/verificare.
- `Shapes.Mark` e la distribuzione produttiva in `EmitMasses`, `FoliageOutlines`, `MaterialEngravingHatch`, `DrawingStyles` sono i riferimenti per il segno. Non copiare le bande grigie del laboratorio come stile finale. Rispettare opzioni shading, texture, lost edges, hatch, stagioni, crescita e LOD; verificare la destinazione DXF lineare e preview/PNG oltre SVG.

### Accettazione

Priorità estetica e generazione sotto mezzo secondo; non reintrodurre guardrail arbitrario +10%. Mantenere invarianti Legacy (0) e Enhanced (2), perimetro di specie e compatibilità storica, test di Composition, parità del rollback e integrità del pacchetto. Nessun recupero di Catalog. Misurare solo quando una parte produttiva è implementata, distinguendo generazione, render con processo caldo e avvio CLI. Non certificare l'estetica con un gate automatico. Gli esiti Windows riportati non sono report acquisiti.

## Esito acquisizione LE11G R1 e vincoli LE12

Originale Windows: 125/125 hash esterni, 122/122 interni, 120/120 SVG verificati contro il report, 48/48 righe di depth riconciliate. Report F1: 80 masse, 3 layout, 80 calibrazioni, 320 rotazioni, 4.800 campioni di campo, 48 invarianti Neutral/Ink, 1.008 mappe normali e 268.238 campioni; variazione di area rappresentativa massima 0,4753%. Sono contatori riportati, non una nuova esecuzione .NET. F originale assente. Un seed, tre portamenti, quattro viste.

| Variante | Sovrapposizioni | Disaccordi | Significativi | % significativa | Gap max (m) |
|---|---:|---:|---:|---:|---:|
| Quadrant | 11128 | 1041 | 966 | 8.68 | 3.337 |
| Yaw | 11006 | 1054 | 983 | 8.93 | 3.364 |
| YawPitch | 11002 | 1007 | 942 | 8.56 | 2.984 |
| YawPitchRoll | 10983 | 992 | 917 | 8.35 | 3.595 |

Totale 44.119 campioni sovrapposti, 4.094 disaccordi, 3.808 significativi (8,63%, soglia >0,05 m); massimo per pannello Round/Axonometric/Quadrant 20,07%, massimo gap Round/Side/YawPitchRoll 3,595 m. Non è percentuale di superficie o inchiostro errato. Con l’orientamento completo persistono 917/10.983 disaccordi significativi. Yaw distinto 80/80, errore radiale nullo per costruzione (non un indice botanico). 33/80 pitch raggiungono il limite ±35°; roll effettivo tra −26,75° e +29,58°. I 120 SVG mostrano ortogonalità rimossa, ma persiste rosetta radiale e alcuni volumi sono molto allungati; Ink migliora la lettura locale, non dimostra l’accettazione finale. Opinione visiva dell’assistente, non preferenza attribuita all’utente.

**LE12A:** derivare frame e proporzioni dai membri effettivi del cluster prima che siano scartati, mantenendo scheletro, centri, RNG Legacy e quota rara O/I/T/L/Delta. Non copiare assegnazione ciclica di tre template, nearest tip come ramo portante o yaw obbligatoriamente radiale. Testare orientamento continuo, saturazione degli angoli, stabilità del frame nei cluster degeneri, proporzioni e copertura dei terminali; controllare ingombri reali e crescita senza reintrodurre scaling/traslazioni LE10. Confrontare prima i volumi, poi l’intera chioma a scala comune. Nessuna nuova famiglia o opzione UI. O2 resta candidato, non forma definitiva.

**LE12B/C:** profondità frontale locale, silhouette e normali devono riferirsi allo stesso campo 3D. Confrontare coppie di masse con inversione di precedenza nello stesso overlap; fori, contatti, profondità legno/foglie, segmenti e fill vettoriali. Estendere R32 consapevolmente: il cap parabolico e il fallback dei fill non risolvono il problema. Non alterare Legacy. Il campionamento del laboratorio è un riferimento numerico, non una pipeline da copiare integralmente.

**LE12D/E:** non assumere approvati Crown, contorno selettivo e tratteggio insieme: confrontare con l’ArchitecturalEngraving produttivo e mantenere il dettaglio botanico; validare più seed e proiezioni, output vettoriale e generazione sotto 500 ms. Nessuna promozione del default. Prima azione: LE12A se confermata la direzione; nessuna nuova raccolta F1 necessaria. Non richiedere F solo per completare il fascicolo.
