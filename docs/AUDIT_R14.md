# R14 — Affidabilità del collaudo e contratti XML

## Baseline e perimetro

R13: 125 file e 124 checksum verificati. R04 ultima baseline con conferma utente (109 casi previsti; TRX non disponibile). Le fasi R05–R12 restano non collaudate. R14 non modifica codice C# eseguibile, test, AXAML, dipendenze o asset.

## Evidenze e interventi

| ID | Evidenza R13 | Intervento R14 |
|---|---|---|
| V01 | validate.ps1 decide il successo con il codice di uscita di dotnet test | Richiede anche TRX presente e contatori total/executed/passed = 303, failed = 0. Un numero inatteso blocca il gate e deve essere investigato. |
| V02 | Evidenze distribuite tra console e file di risultato; versioni NuGet flottanti | Directory univoca per run, transcript, inventario dei pacchetti risolti per progetto, riepilogo TRX e stato dell'ultima fase. Non modifica le dipendenze. |
| V03 | review-gallery.ps1 emette il CSV solo al termine; un caso fallito impedisce il riepilogo | CSV incrementale per ogni caso validato, stato finale con conteggio atteso e completato, ultimo caso. Mantiene comportamento fail-fast. |
| D01 | Alcuni record privati e helper geometrici ancora senza contratti | 21 blocchi XML aggiuntivi in 8 file; responsabilità, parametri, coordinate e unità ove applicabili. |

## Verifiche effettive

- 124/124 SHA-256 R13 verificati dal contenuto ZIP.
- 64/64 file C# equivalenti dopo rimozione delle righe di documentazione XML e normalizzazione dei terminatori di riga; 16/16 file C# di test byte per byte.
- 946/946 blocchi XML ben formati (925 R13 + 21 R14). Non equivale alla copertura totale o a risoluzione di cref da compilatore.
- Matrice gallery invariata: 37 configurazioni, 111 con tutte le viste, 333 con tutte le viste e tre seed.
- Nessun SDK .NET o PowerShell disponibile: non eseguiti né gli script modificati né la compilazione/test. Le regole TRX e CSV richiedono collaudo sul PC utente.

## Limiti e prossime decisioni

Gli script non sono stati verificati con un runner reale. Il transcript può contenere percorsi locali e non è un sostituto del TRX; le evidenze possono mancare se la fase relativa non è stata raggiunta. Il riepilogo NuGet riporta i pacchetti presenti nel file assets, non blocca le versioni. Il gate XML non rende CS1591 bloccante. La galleria verifica la struttura dei file, non la resa visiva. I 303 casi sono attesi, non confermati; se il runner restituisce un numero diverso occorre verificare la discovery prima di aggiornare l'atteso.

G01–G07 in AUDIT_R13.md rimangono aperti. R15 riservata alla stabilizzazione post-collaudo. Non introdurre ulteriori modifiche funzionali prima delle evidenze.
