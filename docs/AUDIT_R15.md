# R15 — acquisizione e stabilizzazione

## Evidenze R14 corretta B

- Archivio originale R14: SHA-256 `c07868ef62d7b741509326df09b48cb8fb0083f8506d563650c82f628881546d`.
- Archivio utente corretto B: SHA-256 `984a84bab3c9c027580c6f0dc0cd1f3a84e4b668561ec00086a83822499f82d7`.
- Manifest corretto: 125/125 verificato. 126 file di progetto originali presenti. 27 modificati (26 C# e manifest). I 120 file ulteriori sono evidenze (galleria, gate, ZIP del gate e screenshot).
- 14 sorgenti applicativi modificati (12 Core, 2 App), 12 sorgenti test. Commenti XML e formattazione/virgole finali degli enum; unica differenza funzionale osservata nei test: `MalformedJsonIsRejected` usa `Assert.ThrowsAny<JsonException>` invece di `Assert.Throws<JsonException>`. Nessuna differenza funzionale ai generatori individuata. Non si può ricostruire la sequenza di errori precedenti dal solo snapshot finale.
- 946 blocchi XML originali, 1.172 corretti, +226; 0 errori di ben-formazione in entrambi. Il conteggio non è una misura percentuale di copertura.
- Gate R14: 303/303, failed 0, build XML richiesta e completata, manifest non saltato. Galleria: 37/37, 18 famiglie, un seed, prospetto, 74/74 checksum verificati. Somma dei tempi 42.191 ms, mediana 1.041 ms; include startup CLI e scrittura. Il giudizio visivo non è implicito nel gate.
- Evidenze originali conservate in `evidence/R14_CORRETTO_B/` insieme al manifest sorgente e al diff SHA-256. I transcript contengono percorsi/identificativi locali: revisionare prima di condividere a terzi.

## Interventi R15

1. Tutti i C# della R14 corretta B conservati byte per byte, inclusi i test. Nessun cambiamento a runtime, AXAML o generatori.
2. I quattro riferimenti diretti Avalonia fissati alla versione 11.3.23, osservata nel CSV delle dipendenze R14. Non è un lock completo del grafo transitivo. Nessuna nuova dipendenza.
3. `validate.ps1`: output nativo catturato con `Tee-Object`, separato dal transcript, exit code verificato, rebuild Release esplicita, rebuild XML opzionale, controllo TRX invariato. Log visibili durante la cattura. `review-gallery.ps1`: nuova etichetta R15, matrice invariata.
4. Stato, roadmap, README, test e gate allineati; conservati gli audit storici.

## Gate aperti

R15 non eseguita in questo ambiente: SDK .NET e PowerShell assenti. Verificare cattura stdout/stderr e codici di uscita su Windows PowerShell 5.1, restore, build e 303/303. Analizzare `build.log` e `build-xml.log`; non sopprimere CS1591. Galleria estesa, prove UI/preset/cancellazione, import CAD e valutazione visiva ancora aperte. Non ricavare una diagnosi di compilazione dal transcript incompleto. Nessun benchmark isolato del rendering disponibile.
