# R05 — Organic broadleaf crowns

## Obiettivo

Ridurre l'aspetto a palloncini delle latifoglie senza riprogettare lo scheletro (space colonization, pipe model, crescita), senza alterare le conifere R03 e senza cambiare la classificazione/occlusione delle silhouette R02/R04. L'intervento riguarda le otto forme delle latifoglie, più Auto. Nelle composizioni cambiano le eventuali latifoglie e può cambiare la disposizione a causa dei nuovi ingombri.

## Contratto geometrico

`FloraFactory.BroadleafSpec` attiva `ColonizationSpec.OrganicFoliage`; il default della specifica è false. Pini, cipressi e arbusti rimangono sul percorso precedente. `BuildMasses` conserva il clustering delle estremità esistente, senza aggiungere masse o cambiare i nodi. La dimensione delle masse dipende anche dal numero di estremità del gruppo, rispetto alla media (esponente 0,20, fattore limitato a [0,73; 1,23] e variabilità seeded [0,88; 1,12]). Un fork del generatore casuale è dedicato a ogni forma, senza consumare il flusso della crescita o della selezione delle masse.

`OrganicFoliageForm.Fit` calcola l'asse maggiore orizzontale dalla matrice di dispersione XZ delle estremità, la proporzione verticale dalla dispersione Y e conserva gli assi nella geometria locale 3D. Le forme Spreading/Umbrella hanno masse più piatte; Columnar/Conical più verticali; Weeping conserva l'allungamento e la ricaduta. Le direzioni delle estremità più distinte guidano 2–4 lobi sovrapposti (fallback seeded per gruppi degeneri). Ogni lobo contiene il centro; non sono entità separate.

In proiezione ortografica, indicando con A i tre semiassi locali ruotati e con P la matrice della camera, C = (PA)(PA)^T è simmetrica definita positiva. S = (C + sqrt(det(C)) I) / sqrt(trace(C) + 2 sqrt(det(C))) è la radice positiva 2x2. Nel sistema normalizzato da S, i lobi sono dischi: l'offset di ciascuno è trasformato con S^-1 P. Per un raggio unitario u, il contributo radiale del disco di centro o e raggio rho è o·u + sqrt(rho² - |o|² + (o·u)²). Si prende il massimo fra i lobi e un supporto centrale di raggio 0,76. Non si applica un convex hull. Il profilo viene modulato con piccoli bordi fogliari, di ampiezza variabile, da 12 a 72 gruppi angolari e quattro campioni per gruppo; i raggi sono limitati a [0,58; 1,34]. Angoli strettamente crescenti, raggio positivo e trasformazione affine invertibile garantiscono una polilinea semplice con chiusura implicita. La geometria dettagliata resta vettoriale 2D; la silhouette ampia è coerente con la forma ellissoidale 3D, non un modello mesh.

## Rendering

- Forme e lobi deterministici indipendenti dalla camera; microfrangia costruita in proiezione, per leggibilità del disegno. Eliminato il fattore artificiale 0,84 in pianta per le nuove masse; il percorso legacy lo conserva.
- Dettagli interni brevi sui lobi, non archi concentrici ripetitivi; distribuzione e dimensione delle foglie leggermente variabili. I tratti vengono ritagliati dentro il poligono.
- Coordinate normalizzate dalla proiezione per l'illuminazione, normale ellissoidale approssimata, ombre ancora approssimate da sfere di raggio equivalente. Il nucleo scuro usa un cerchio inscritto nel poligono, non un cerchio arbitrario che può uscire dai nuovi inviluppi. Altezza/footprint conservativi, ricaduta Weeping applicata nello spazio 3D e masse sollevate se necessario sopra il terreno; tale variazione può influenzare inquadratura e densità del tratteggio.
- Le tre modalità di contorno, le stagioni, i fiori, i parametri esistenti, l'export SVG/DXF e il rendering Avalonia restano disponibili. Nessuna modifica di interfaccia o dipendenze.

## Accettazione

1. 133 casi xUnit previsti, di cui 24 nuovi; eseguire validate.ps1. La forma può cambiare con lo stesso seed fra R04 e R05, non fra due generazioni R05 identiche.
2. Confrontare le otto varianti con gli stessi seed nelle due versioni: maggiore differenza fra dimensioni, proporzioni e orientamenti delle masse; riduzione dell'effetto palloncino e della ripetitività della texture; mantenimento dei rami e dei vuoti naturali; Weeping riconoscibile e senza vegetazione sotto terra.
3. Verificare anche pianta e assonometria, crescita e stagioni, estremi di Foliage/Mass size/Leaf size e tutti gli stili di contorno. Non devono comparire interruzioni artistiche sul perimetro esposto in Continuous silhouette; le occlusioni effettive restano legittime.
4. Con baseline separata, `compare-broadleaf.ps1 -BaselineRoot ... -CheckUnaffected` confronta 28 coppie di export (14 casi, SVG/DXF) delle famiglie non interessate per un seed e in prospetto. Esclude Composition intenzionalmente. L'identità dei file non è ancora verificata in esecuzione.
5. Confrontare tempi CLI e qualità del tratteggio; la R05 non è un gate prestazionale. La R06 prosegue su arbusti e rocce solo dopo verifica visiva e test.
