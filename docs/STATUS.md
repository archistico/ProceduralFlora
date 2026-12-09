# Stato del progetto — R18

Baseline acquisita: `ProceduralFlora_R14_CORRETTO_B.zip`, manifest 125/125. Il gate R14 corretto del 9 dicembre 2026 ha superato 303/303 test, build Release e rebuild XML; galleria standard 37/37 casi, 74/74 hash verificati. La correzione utente è conservata byte per byte nei sorgenti C#: 26 file modificati rispetto alla R14 consegnata, soprattutto documentazione XML, più `Assert.ThrowsAny<JsonException>` nel test del JSON malformato. Nessun generatore modificato. 1.172 blocchi XML ben formati (non percentuale di copertura). Le evidenze originali e il manifest sorgente sono in `docs/evidence/R14_CORRETTO_B/`.

R15: acquisizione, versioni dirette Avalonia fissate a 11.3.23 (versione risolta nel gate R14 corretto), log nativi separati, documentazione allineata. Nessun nuovo caso xUnit. R15 non ancora compilata o eseguita; i 303 test sono da rieseguire. Il gate R14 conferma build/test e generazione strutturale, non assenza di warning, qualità estetica completa, prove GUI o import CAD. Non sono disponibili i log delle compilazioni iniziali fallite. Leggere `AUDIT_R15.md`, `GATE_CUMULATIVO.md`, `TESTING.md`, `ROADMAP.md`, `XML_DOCUMENTATION.md`.


R16: modifica grafica mirata alle ombre solide. Nessuna variazione al calcolo delle ombre: cambia soltanto la resa finale dei fill, che restano sotto ai tratti e usano un grigio neutro dedicato invece dell'inchiostro nero. Il comportamento è allineato fra preview Avalonia/PNG e export SVG. Esecuzione e collaudo visivo pendenti.


R17: aggiunta figura di scala opzionale tipo Le Corbusier/Modulor nelle viste in elevazione. La figura viene renderizzata come fill nero dedicato, è attivabile da checkbox, viene salvata in cronologia e preset ed è disponibile anche nella CLI tramite `--figure`. Nelle viste planimetriche e assonometriche viene ignorata; nelle growth series è forzata a false per evitare ripetizioni. Esecuzione e collaudo visivo pendenti.

R18: contorni Modulor ripresi dall’SVG utente, scala mano 2,26 m, due aperture, colore nero, bounds e appoggio. Compatibilità lettura snapshot v1 precedenti a R17. Otto nuovi test, 311 attesi; ultimo gate eseguito R14 corretta B (303/303). Studio stili architettonici documentato, non ancora implementato.
