# R06 — Arbusti, rocce e documentazione XML

Baseline R05 (133 casi previsti) integra R04, ultima release collaudata su conferma utente. Il 9 dicembre 2026 l'utente ha chiesto di proseguire senza collaudare R05 e di aggiungere documentazione XML al codice. R05 non è quindi approvata; il prossimo collaudo è cumulativo R06.

## Arbusti

Le tre famiglie di arbusti usano il frame organico R05 mantenendo lo scheletro multi-fusto. Prima dei comuni slider, il numero nominale di gruppi è moltiplicato per 1,25, il padding per 0,88, la dimensione foglia per 0,82 e lo stretch verticale vale 0,85 per le forme espanse e 0,95 per le altre. Questi sono coefficienti di generazione, non misure botaniche. I gruppi restano deterministici; lo spazio tra masse e la presenza di fiori dipendono anche dal seed e dai controlli. Pines, cypresses, broadleaf trees, conifers, palms and grass keep their R05 generation paths.

## Rocce

- Variazione a bassa frequenza, rumore secondario e shear orizzontale per spalle asimmetriche; conservazione del convex hull 3D e delle famiglie esistenti.
- Un unico contorno esplicito, ottenuto dal convex hull proiettato, coincide con l'occluder ed è protetto dalla semplificazione artistica. Le normali occlusioni in scena possono aprirlo. Le creste interne non replicano i bordi tra facce front/back; clipping contro l'occluder del masso.
- Fratture secondarie eventualmente originate da una principale, limitate alla faccia triangolare; non rappresentano fratture geologiche volumetriche. Stippling contenuto nel perimetro.
- Intersezioni degli strati con tutte le facce visibili, senza cancellazione casuale dei singoli segmenti; stream deterministico indipendente da vista e ombreggiatura. Non si ricostruiscono globalmente le polilinee di ciascuno strato.

## Collaudo

19 nuovi casi xUnit (9 silhouette/viste, 7 determinismo/validità delle famiglie, 3 specifiche arbusti). Un test R05 aggiornato intenzionalmente: l'attivazione organica è ora prevista anche per gli arbusti; pini e cipressi rimangono esclusi. 152 casi cumulativi previsti, non eseguiti. Confrontare anche resa estetica delle latifoglie R05, conifere R03 e tempi. Lo script `compare-shrubs-rocks.ps1` consente di confrontare le famiglie modificate e 18 coppie SVG/DXF di famiglie invariate con la R05 originale.

## Limiti

Nessun cambio UI o dipendenza, nessun mesh non convesso, cavità, erosione fisica, mineralogia o frattura multi-faccia simulata. I nuovi parametri e la maggiore complessità delle masse possono influenzare i tempi. Gli screenshot storici non rappresentano R06. SDK e PowerShell non disponibili nell'ambiente di preparazione. Vedere `XML_DOCUMENTATION.md` per la direttiva permanente sui commenti e la copertura parziale.
