# Evidenze conservate

- `le09-production-review-original.zip`: ultimo archivio di tavole ricevuto, bytes originali, 12 SVG/DXF verificati.  `visual-review-summary.json`: digest degli archivi LE04/05/06/09, release, metriche e verifica degli export, tutti i sei Legacy identici. Le tavole precedenti restano nei rispettivi archivi.
- `le02-results.json` è richiesto dal laboratorio di forme; `le02-review.json`, `le03-results.json`, `le03-review.json` documentano i risultati e le motivazioni del raccordo. Non sono output dell'attuale albero. `legacy-e5-reference.json` è utilizzato dal benchmark; nessun nuovo hash di parità.
- `le08-acceptance-reported.json`, `le08-candidate-static-audit.json`, `le09-static-audit.json`: evidenze originali e limiti storici. `le10-handoff-audit.json`: manifest baseline, modifiche del checkpoint e limiti. I registri TRX e riferimenti audit in tests/reference sono conservati: non sostituire i digest.
- I 6 SVG del README sono riferimenti classici, non esempi Enhanced accettati. Non conservare altre preview storiche non utilizzate.

- LE10: `le10-handoff-r1-production-review-original.zip` e `le10-handoff-r1-benchmark-original.zip` sono gli archivi utente originali; `le10-handoff-r1-test-summary.json` e `le10-handoff-r1-tests.log` sono i file originali ricevuti (TRX non ricevuto). `le11c-static-audit.json` registra verifiche hash, identità Legacy e anchor delle varianti. Nessun output LE11C è stato generato qui.

- `le11c-hierarchy-review-original.zip`: archivio originale Windows ricevuto dopo LE11C R1, senza ricompressione. 72/72 hash SVG/DXF, 21/21 confronti di parità ricalcolati e otto esiti TRX verificati. `le11c2-static-audit.json`: verifica del rollback e limiti del nuovo checkpoint. Nessun output produttivo LE11C2 generato qui.

- `le11c2-validation-reported.json`: console riportata dall’utente 12/12/2026, non TRX/log originali. `le11d1-independent-math.json`: verifica indipendente delle formule e proiezioni, non output .NET.

- `le11d2-independent-math.json`: verifica indipendente del modello cubico, 60 proiezioni, frame e normali campionate; non output .NET. LE11D1 riportato OK dall’utente, 12/12/2026; nessun report originale acquisito.

- LE11F1: `le11e-light-review-original.zip` conserva i bytes ricevuti dell’archivio Windows E; manifest 74/74 e 80 masse verificati. `le11f1-independent-orientation.json` documenta la ricostruzione degli angoli effettivi E e le verifiche sintetiche di rotazione/campo/proiezione, non test del tool .NET. `le11f1-plan-reconstruction.png` è la ricostruzione indipendente usata nel confronto e richiamata in CURVED_MASS_LAB, non output produttivo.

- LE11G: `le11g-validation-reported.json` registra il messaggio utente su F1, non un report originale; ricontrollo manifest F1 ed E e parità sorgenti/test con C2. Nessun SVG F1 originale acquisito nella prima consegna G. In G R1, `le11g-consolidation-original.zip` conserva l’archivio Windows ricevuto byte per byte; `le11g-acquired-audit.json` contiene i conteggi ricalcolati e le verifiche di coerenza, non un nuovo collaudo produttivo.
