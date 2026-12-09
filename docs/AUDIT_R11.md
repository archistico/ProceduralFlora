# R11 — audit di consolidamento

Baseline: ZIP integrale R10, 116/116 SHA-256 verificati prima dell'intervento. Ultima conferma esecutiva dell'utente: R04 (109 casi previsti; non disponibile TRX). R05–R11 non eseguite. Nessuna nuova famiglia, nessuna dipendenza aggiunta, nessun cambio dei generatori in Elements/ o delle formule geometriche. FloraFactory, Vectors, Hatching e Drawing hanno soltanto modifiche documentali.

## Difetti corretti per ispezione statica

| ID | Difetto / evidenza nel sorgente R10 | Correzione | Verifica prevista |
|---|---|---|---|
| C01 | `DxfExporter` scriveva titolo e label direttamente in una coppia group-code/value separata da LF. CR/LF e altri controlli potevano spezzare il documento. | Sostituzione controlli con spazi per group 1; testo ordinario invariato. | ConsolidationTests.DxfTextRemainsOneGroupValue |
| C02 | `SvgExporter` escapava il testo ma non i caratteri proibiti da XML 1.0; i colori erano interpolati senza escaping. | Escaping XML con preservazione dei caratteri Unicode supplementari e sostituzione dei caratteri non ammessi. | SvgRetainsValidUnicodeAndReplacesInvalidCharacters, SvgColorDoesNotInjectAttributes |
| C03 | `PlateHistoryStore.Read` usava File.Exists e File.ReadAllText, senza limite di byte e senza distinguere assenza da altri errori di accesso. | Apertura diretta, limite 8 MiB tramite lettore già esistente, eccezioni non di assenza propagate, rilevamento BOM preservato; limite anche in scrittura prima della sostituzione. | OversizedHistoryIsRejected, OversizedHistoryWritePreservesOriginal, HistoryRetainsBomCompatibility |
| C04 | `SaveTextAsync` e PNG non troncavano esplicitamente stream seekable già esistenti; PNG non catturava eccezioni dell'handler async void. | Troncamento quando possibile, feedback PNG separato, gestione errori. | Desktop: riscrivere file più corti, file non scrivibile e annullamento picker. |
| C05 | Protezione dei file di persistenza limitata all'export JSON. | Guard locale condivisa per SVG/DXF/PNG/JSON, prima dell'apertura stream. | Desktop: tentativo di esportare sui due file attivi, dopo backup. |
| C06 | StrokeSorter scandiva il quadrato intero a ogni anello, scartandone l'interno. | Scansione del solo perimetro nello stesso ordine dx/dy. | 101 anelli (r=0..100) verificati indipendentemente con enumerazione equivalente; test SorterVisitsNearestEndpointsAcrossGridRings. |

## Rischi e attività pendenti

- C01/C02 preservano struttura, non garantiscono resa dei font/encoding Unicode in ogni lettore DXF R12 o validità CSS dei colori arbitrari. Gli export con testo/colore malformato cambiano intenzionalmente. Rischio di percorsi alias (symlink/hard link), storage provider non-file e fallimenti a metà scrittura rimane: non promettere atomicità degli export desktop. La persistenza JSON mantiene il meccanismo separato con file temporaneo.
- C06 elimina candidati interni inutili: il numero di iterazioni per anello passa da (2r+1)^2 a 8r (r>0), ma la ricerca su griglie sparse può ancora visitare molti anelli. Misurazioni reali pendenti. Il clipping e il costo delle occlusioni in scene dense non sono stati modificati; serviranno misure prima di introdurre un indice spaziale o altre ottimizzazioni.
- Pacchetti Avalonia 11.3.* flottanti: pin dopo restore locale e rilevazione delle versioni effettivamente collaudate. Non inventare una versione validata.
- Documentazione XML estesa a serializer, vettori, hatching, moltiplicatori e gruppi di stroke, UI e test. Non completa, compresi operatori e metodi privati; controllo di binding disponibile come opzione di build. Nessuna soppressione artificiale dei warning CS1591.
- Limiti morfologici R05–R10, crescita e stagioni dei nuovi organi, preview PNG non governata dai profili e persistenza multi-istanza rimangono quelli documentati nelle fasi precedenti.

## Gate di uscita

1. `tools/validate.ps1`: manifest, restore, build Release, 289 casi xUnit previsti, TRX. Nessun errore. Verificare anche warning.
2. `tools/validate.ps1 -XmlDocumentation`: audit opzionale dopo i test con generazione XML e warning non soppressi; rivedere il risultato, in particolare riferimenti, parametri e commenti mancanti.
3. `tools/review-gallery.ps1`: 37 configurazioni, SVG e DXF; `-AllViews -AllSeeds` estende a 333 tavole. CSV con hash e tempo end-to-end CLI, log per caso. Controllo strutturale, non equivalenza visiva o validità CAD completa.
4. Desktop: checklist in TESTING.md, verificare estetica, resize, stress, cronologia, preset, export, annullamento e salvataggi su file preesistenti. Ripetere confronto R03/R11 conifere e R04/R11 per identificare regressioni non intenzionali. I confronti storici sono da eseguire dalle rispettive baseline, non sostituiscono il giudizio visivo.

Esito corrente: audit statico parziale e correzioni implementate; gate esecutivo non chiuso. Nessun SDK .NET o PowerShell disponibile in preparazione.
