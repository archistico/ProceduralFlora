# R12 — Consolidamento pre-collaudo

## Baseline e ambito

R11 integra 120 file, manifest 119/119 verificato. Ultimo collaudo comunicato dall'utente R04; R03 approvata esteticamente. R05–R12 restano da compilare e testare. Nessuna espansione botanica, modifica di morfologia, aggiornamento NuGet o refactoring generale.

## Difetti ricavati dall'analisi statica

| ID | Evidenza R11 | Intervento R12 | Evidenza esecutiva |
|---|---|---|---|
| C07 | CLI `Produce` scrive SVG e DXF in sequenza senza confrontare i percorsi; il secondo può sovrascrivere il primo. La CLI non condivide la protezione dei dati desktop. | `ExportPaths.Validate` normalizza percorsi locali e rifiuta collisioni e destinazioni riservate. Usato da CLI e App; percorsi dei dati centralizzati. Il controllo della coppia avviene prima della generazione. | Differita; test di unità e procedura CLI in TESTING.md. |
| C08 | HistoryDocument deserializza impostazioni incomplete con default e controlla solo le prime 12 righe. | La cronologia v1 usa la validazione della forma comune ai preset; rifiuta campi assenti/duplicati/ignoti ed eccedenza capacità. Controlla tutta la coda legacy prima del limite di visualizzazione, mantenendo i default legacy e la selezione delle prime 12 righe. | Differita; test di regressione e compatibilità. |

Nessuna variazione al formato scritto della cronologia o della libreria. Le proprietà calcolate Length e LengthSquared della luce sono ammesse come facoltative nella cronologia ma non nei preset. Confronto delle dichiarazioni R07/R12: 16/16 proprietà GenerationSettings e 19/19 proprietà RenderOptions coincidono; la compatibilità effettiva dei file deve essere verificata con .NET. La validazione rigorosa può rifiutare documenti v1 modificati manualmente o con chiavi aggiuntive, per evitare default silenziosi. I file non vengono modificati dalla lettura.

## Verifiche

- 15/15 sorgenti test precedenti conservati; nuovo PreflightTests.cs, 14 casi previsti (303 totali).
- Tutti i generatori Elements e FloraFactory conservati byte per byte; gli operatori vettoriali sono modificati solo nei commenti.
- 847 blocchi XML ben formati (R11: 792; incremento 55); progetti, props e markup XML analizzati sintatticamente.
- I controlli di percorso sono lessicali, non un confine di sicurezza: symlink, hard link, alias filesystem, provider non locali e accesso concorrente non sono coperti. Le scritture export non sono atomiche; nessuna transazione globale per più file. Non vengono modificati i limiti CLI, la resa delle piante, il clipping o il parallelismo.
- SDK .NET e PowerShell non disponibili nell'ambiente; compilazione, binding XML, esecuzione xUnit e benchmark non effettuati. I 303 casi sono previsti, non risultati. Nessuna nuova immagine di rendering.

## Gate successivo

Eseguire `tools/validate.ps1 -XmlDocumentation`, poi `tools/review-gallery.ps1` e le prove UI in TESTING.md. Conservare log, TRX e galleria. R13 deve correggere difetti dimostrati dal collaudo; non aggiungere famiglie prima della stabilizzazione.
