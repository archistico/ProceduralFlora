# Audit R02 — 2026-12-09

Baseline R01A: manifest verificato prima delle modifiche (69/69). La compilazione R01 è stata confermata dall'utente, con due avvisi corretti in R01A; il risultato dei test non è stato comunicato. L'utente ha chiesto di procedere con R02.

## Perimetro

- 10 file sorgente preesistenti modificati, due nuovi file del Core: `BoundaryGeometry.cs`, `FoliageOutlines.cs`. Nessuna dipendenza aggiunta o rimossa. Nessun file originale rimosso; 30/40 sorgenti preesistenti e tutti i 12 asset/documenti originali immutati. I tre file di test R01 sono identici alla R01A.
- 27 nuovi casi xUnit in `FoliageOutlineTests.cs`; totale previsto 63. Conteggio statico di Fact/InlineData, non esecuzione. R01 rimane parte del gate cumulativo.
- Parsing XML di 7 file (4 csproj, 2 AXAML, Directory.Build.props) riuscito. Controllo statico del mapping delle tre modalità, dei punti di chiamata, della conservazione del ruolo del bordo durante le trasformazioni e del percorso legacy.
- Valori attesi dei test di geometria sintetica verificati separatamente con un riferimento geometrico indipendente: 9 unioni di rettangoli e 2 sottrazioni per occlusione. Verificati esclusivamente gli oracoli matematici delle lunghezze (16, 24, 20, 16, 24, 32, 32, 24, 32, 14, 12.02), non il codice C#.
- SDK .NET e PowerShell non disponibili qui. Nessuna compilazione, esecuzione xUnit, misurazione prestazionale o verifica grafica R02 effettuata. Le immagini originali non costituiscono evidenza R02.

## Limiti e decisioni

La nuova partizione e il nuovo clipping sono limitati ai contorni fogliari classificati. Ipotesi di poligoni semplici e non degeneri; tolleranza 1e-8 unità di disegno. La modalità legacy rimane disponibile per il confronto e usa il clipper preesistente. La modalità ClosedOutlines disattiva LostEdges, non le occlusioni. I tratti protetti rimangono in DepthItem distinti per rispettare la profondità; non è promessa una singola polilinea chiusa per tutta la chioma. La robustezza generale di Clip e la chiusura semantica DXF restano R03. Le modifiche di cronologia e cancellazione cooperativa restano R07. La classificazione aggiunge lavoro geometrico: tempi reali da misurare sul PC utente, in particolare con composizioni e chiome dense.

Collaudo: `tools/validate.ps1`, poi `tools/compare-outlines.ps1` e controllo UI/PNG, come in TESTING.md. Conservare output e TRX. Non avanzare lo stato a validato in assenza dei risultati.

Aggiornamento dopo il collaudo utente: tutti i test R02 superati secondo conferma in chat, TRX non disponibile. R03 anticipa la revisione delle conifere; clipping generale/DXF spostati a R04.
