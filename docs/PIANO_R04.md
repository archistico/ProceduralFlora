# R04 — Contratto geometrico e DXF

## Obiettivo

Conservare la forma delle conifere R03 approvata e la classificazione Continuous Silhouette R02. Correggere il clipping generale e la semantica DXF, senza riscrivere i generatori o aggiungere dipendenze.

## Clipping

Il vecchio `Clip.Split` invertiva lo stato a ciascun hit; una tangenza o due intersezioni nello stesso vertice potevano alterare la parità. R04 calcola i parametri delle intersezioni lungo ogni segmento, li ordina e deduplica entro `BoundaryGeometry.Epsilon = 1e-8` unità di disegno (1 unità = 0,1 m). Classifica ciascun intervallo non degenere dal suo punto medio. Il contatto puntuale non ha lunghezza e non inverte lo stato. I segmenti coincidenti con la frontiera appartengono all'interno: in occlusione il primo piano possiede il bordo, evitando duplicati dal fondo. Le funzioni di tratteggio che richiedono `Inside` includono quindi il bordo, e un tratteggio esattamente coincidente può sovrapporsi a un outline; nessuna deduplicazione globale dei tratti è introdotta qui.

Il controllo di collinearità richiede entrambi gli estremi entro la tolleranza della retta; il quasi parallelismo non implica assenza di intersezione. Le partizioni adiacenti dello stesso tipo vengono ricongiunte. Per input esplicitamente chiuso, il primo e ultimo tratto sono uniti attraverso la giunzione quando sono contigui e della stessa classe; un intervallo realmente nascosto non viene mai collegato artificialmente. Tutti i ruoli di `Stroke` usano la stessa partizione. `ByPredicate` resta un algoritmo campionato, distinto dal clipping poligonale.

Contratto limitato a coordinate finite, poligoni semplici e scale ordinarie del progetto. Vertici consecutivi ripetuti sono tollerati. La tolleranza elimina degenerazioni numeriche di lunghezza <= 1e-8; non è un kernel CAD a precisione arbitraria e non ripara poligoni autointersecanti o invalidi. La semplificazione artistica preesistente può ancora spostare piccoli tratti non protetti; non è stata riscritta in questa fase. Nessuna garanzia di identità bit a bit del rendering R03: la morfologia è invariata ma il clipping corretto può cambiare dettagli e segmentazione.

## Chiusura DXF

`Stroke.IsClosed` è derivato dalla geometria corrente: almeno quattro punti, primo uguale all'ultimo esattamente, almeno tre vertici distinti. Non equivale a una certificazione di anello semplice/area positiva. Non si saldano estremi quasi coincidenti e non si ricostruiscono loop tra stroke differenti. DXF R12 (`AC1009`), `POLYLINE` group 70 bit 1 per percorsi chiusi; ultimo vertice ripetuto omesso perché il flag disegna già l'arco di chiusura. Polilinee aperte group 70 = 0 e due punti distinti come `LINE`. Tratti puntuali o tutti coincidenti omessi. Coordinate esportate in metri, Y verso l'alto, fino a 9 decimali (risoluzione testuale 1 nm, non accuratezza fisica). SVG/Avalonia mantengono la rappresentazione a polilinee con estremi espliciti.

## Accettazione

Build pulita, tutti i 109 casi passano, confronto R03/R04 senza regressioni estetiche evidenti (in particolare Conical e Tiered), proprietà DXF corrette e gap reali conservati. Misurare tempi CLI su stessi seed e viste; nessun target prestazionale inventato senza misure della baseline. Esaminare artefatti grafici e tempi prima di R05.
