# R02 — Continuous Silhouette

## Problema verificato nel codice di origine

`Shapes.OpenOutline` resample-a il contorno, applica una funzione Keep legata alla luce e al rumore, usa `Clip.ByPredicate` e scarta frammenti corti. Non distingue contorno della silhouette e bordo interno. È chiamato da `ColonizationPlant` (masse fogliari) e `LayeredConifer` (frange dei palchi). `LostEdges = 0` restituisce il contorno originale, ma l'occlusione continua a eliminare le linee nascoste.

## Proposta tecnica (non implementata in R01)

Tre modalità: `ClosedOutlines`, `ContinuousSilhouette` (nuovo default proposto), `ArtisticLostEdges` (comportamento originale). Mantenere `LostEdges` come intensità interna e compatibilità esplicita con la modalità artistica. Verificare anche la CLI e Avalonia.

1. Identificare i poligoni di occlusione cui è associata una stilizzazione Lost Edges; non dedurre le masse da StrokeKind.Outline, usato anche per rami, rocce, ecc. Conservare poligono sorgente e contorno stilizzato fino a classificazione completa.
2. Dopo proiezione e scaling, classificare ogni tratto del bordo poligonale rispetto all'unione delle masse del singolo elemento. Separare le intersezioni esatte e conservare i frammenti di bordo affacciati sullo sfondo (incluse cavità); non usare convex hull. Il confine dell'unione può essere calcolato anche mediante segmentazione dei bordi e classificazione dei due lati, senza costruire un poligono monolitico. Considerare i punti tangenti e coincidenti e deduplicare secondo una tolleranza documentata.
3. Per ContinuousSilhouette, utilizzare il bordo originale per gli intervalli esterni; applicare Lost Edges ai tratti interni visibili. Evitare doppio disegno dovuto alla sovrapposizione di contorno originale e stilizzato. Conservare l'ordine di profondità nel `DepthItem` originale, così altri elementi e rami in primo piano continuano a occultare correttamente. Non aggiungere un contorno globale dopo `Drawing.Compose`, che potrebbe attraversare oggetti più vicini.
4. Portare i metadati dei contorni attraverso `SceneRenderer.Scale`, per la crescita; gestire clipping del terreno. Tenere conto della semplificazione finale e delle soglie di lunghezza: i frammenti esterni protetti non devono essere eliminati per ragioni puramente artistiche. Distinguere interruzione per occlusione reale da interruzione per illuminazione. Prima di introdurre un'unione generale, verificare la robustezza delle operazioni necessarie; le correzioni geometriche indispensabili possono essere anticipate da R03 con test specifici.
5. Mappare modalità e intensità nelle opzioni di rendering, CLI e UI. Conservare la modalità artistica per riproducibilità delle tavole precedenti. Confrontare i tempi di rendering.

## Test da aggiungere in R02

- Poligono singolo: perimetro protetto con intensità 0, 0.5, 1.
- Due poligoni sovrapposti: silhouette esterna completa, bordo interno stilizzabile, nessun bordo occultato aggiunto e nessun tratto doppio.
- Poligoni disgiunti, tangenze, bordi coincidenti, contenimento, cavità con rami visibili.
- Occlusore non fogliare davanti a una chioma; nessuna linea della chioma attraverso l'occlusore.
- Scale di crescita e inquadrature diverse; latifoglie, conifere, pini, cipressi, arbusti.
- Modalità ArtisticLostEdges: regressione rispetto alla baseline con gli stessi parametri; ClosedOutlines: comportamento equivalente a LostEdges=0.
- Verificare i segmenti esportati e la corrispondenza visiva Avalonia/SVG/DXF/PNG. Non confondere continuità del perimetro visibile e chiusura semantica DXF (R03).

## Collaudo di riferimento

`tools/compare-outlines.ps1` produce sei coppie con `LostEdges` 0.5 e 0. Aggiungere `-AllViews` per prospetto, pianta e assonometria (18 coppie). Ogni coppia ha seed, variante e vista uguali; genera SVG e DXF. Il confronto non rappresenta ancora il nuovo stile intermedio. I due SVG sono impaginati indipendentemente dal software originale: per sovrapposizioni metriche usare i DXF o un'inquadratura condivisa in un futuro test. Nessun risultato grafico nuovo è stato generato in R01.

## Implementazione R02

Il piano precedente è stato realizzato con classificazione dei bordi, senza costruire un singolo anello booleano globale. `FoliageOutlines.Add` registra il poligono sorgente e la funzione di stilizzazione; `Resolve` classifica i bordi delle masse dello stesso elemento dopo la proiezione, prima della scalatura uniforme di crescita (la classificazione è invariante a tale trasformazione). `ColonizationPlant` conserva esplicitamente l'indice della massa catturato dal predicato Tone. Il renderer risolve i contorni prima del clipping del terreno e di Compose; eventuali occlusori locali dei fiori sono conservati e riapplicati ai nuovi tratti. Gli utilizzatori diretti di `SceneElement.Emit` devono chiamare `FoliageOutlines.Resolve` per ciascun elemento, come fa SceneRenderer.

Per ogni segmento si raccolgono intersezioni e estremi delle sovrapposizioni collineari con i poligoni candidati (prefiltro per bounding box). I tratti fra eventi sono classificati al punto medio: un bordo interno a una massa posteriore è interno; un bordo coperto da una massa anteriore non viene emesso. Per bordi coincidenti, il proprietario è il più vicino, a parità di profondità l'ultimo nell'ordine stabile di composizione. Le normali orientate dal winding distinguono coincidenze sullo stesso lato (silhouette) e su lati opposti (bordo interno). Cavità e componenti disgiunte non vengono riempite.

I tratti esterni sono conservati sulla geometria sorgente, senza campionare il predicato artistico. I tratti interni sono campionati mantenendo tutti i vertici originali, poi filtrati dal medesimo predicato Lost Edges e dalla soglia originale di lunghezza. `Stroke.Boundary` distingue `Silhouette`, `Internal`, `None`. I tratti classificati non subiscono semplificazione o rimozione per lunghezza durante Cleanup. La classificazione è preservata da Scale, Translate e StrokeSorter. Il clipping dei soli tratti classificati usa `BoundaryGeometry.Outside`: intervalli classificati indipendentemente, senza inversioni automatiche di parità; il primo piano possiede i tratti coincidenti. Il clipping preesistente per tutti gli altri tratti è immutato. Tolleranza di distanza 1e-8 unità di disegno, parallelismo relativo 1e-12; ipotesi: poligoni semplici e non degeneri. Non è un risolutore booleano generale per poligoni auto-intersecanti. I segmenti minori della tolleranza sono degenerazioni numeriche. Non vengono ricongiunti anelli tra DepthItem diversi: la continuità è geometrica, non necessariamente una singola entità DXF chiusa. Le occlusioni reali possono interrompere una silhouette; non sono interruzioni artistiche.

Modalità: `ContinuousSilhouette` nuova predefinita (LostEdges agisce solo all'interno); `ClosedOutlines` usa il percorso originale con amount 0; `ArtisticLostEdges` usa il percorso originale con amount impostato. Il percorso legacy non attiva la nuova classificazione né il nuovo clipping. La parità del rendering legacy con R01A è attesa dalla conservazione del codice, da verificare in esecuzione. Le famiglie non coinvolte dai Lost Edges non sono modificate. La selezione App è sotto DRAWING; reset riporta il default e l'intensità 0.5. CLI: `--outline ContinuousSilhouette|ClosedOutlines|ArtisticLostEdges`; `--lost` mantiene la funzione di intensità; per replicare comandi R01 aggiungere `--outline ArtisticLostEdges`. Il nuovo confronto genera sei terne (36 file) o 18 terne (108 file) con `-AllViews`. I risultati e i tempi sono stampati dalla CLI; non sono ancora stati misurati.

Restano aperti: test di compilazione/esecuzione, collaudo visuale, confronto metrico su DXF, misurazione prestazioni, casistiche patologiche fuori dalle ipotesi. La persistenza delle impostazioni di rendering nella cronologia è ancora prevista in R07.


## Esito successivo

R02: test tutti superati secondo conferma dell’utente. Il TRX non è stato fornito. Feedback estetico: conifere poco soddisfacenti; R03 anticipa la revisione morfologica, R04 riceve la robustezza generale e il DXF. La modalità artistica conserva l’algoritmo R02 di stilizzazione, non la geometria delle conifere precedente a R03.
