# Stato del progetto — R24

Baseline acquisita: `ProceduralFlora_R14_CORRETTO_B.zip`, manifest 125/125. Il gate R14 corretto del 9 dicembre 2026 ha superato 303/303 test, build Release e rebuild XML; galleria standard 37/37 casi, 74/74 hash verificati. La correzione utente è conservata byte per byte nei sorgenti C#: 26 file modificati rispetto alla R14 consegnata, soprattutto documentazione XML, più `Assert.ThrowsAny<JsonException>` nel test del JSON malformato. Nessun generatore modificato. 1.172 blocchi XML ben formati (non percentuale di copertura). Le evidenze originali e il manifest sorgente sono in `docs/evidence/R14_CORRETTO_B/`.

R15: acquisizione, versioni dirette Avalonia fissate a 11.3.23 (versione risolta nel gate R14 corretto), log nativi separati, documentazione allineata. Nessun nuovo caso xUnit. R15 non ancora compilata o eseguita; i 303 test sono da rieseguire. Il gate R14 conferma build/test e generazione strutturale, non assenza di warning, qualità estetica completa, prove GUI o import CAD. Non sono disponibili i log delle compilazioni iniziali fallite. Leggere `AUDIT_R15.md`, `GATE_CUMULATIVO.md`, `TESTING.md`, `ROADMAP.md`, `XML_DOCUMENTATION.md`.


R16: modifica grafica mirata alle ombre solide. Nessuna variazione al calcolo delle ombre: cambia soltanto la resa finale dei fill, che restano sotto ai tratti e usano un grigio neutro dedicato invece dell'inchiostro nero. Il comportamento è allineato fra preview Avalonia/PNG e export SVG. Esecuzione e collaudo visivo pendenti.


R17: aggiunta figura di scala opzionale tipo Le Corbusier/Modulor nelle viste in elevazione. La figura viene renderizzata come fill nero dedicato, è attivabile da checkbox, viene salvata in cronologia e preset ed è disponibile anche nella CLI tramite `--figure`. Nelle viste planimetriche e assonometriche viene ignorata; nelle growth series è forzata a false per evitare ripetizioni. Esecuzione e collaudo visivo pendenti.

R18: contorni Modulor ripresi dall’SVG utente, scala mano 2,26 m, due aperture, colore nero, bounds e appoggio. Compatibilità lettura snapshot v1 precedenti a R17. Otto nuovi test, 311 attesi; ultimo gate eseguito R14 corretta B (303/303). Studio stili architettonici documentato, non ancora implementato.

R19: architettura Drawing Styles e primo esperimento DepthStudy. Default BotanicalDetailed; curva monotona sulle ombre parziali già calcolate e penna più leggera per i bordi interni classificati. Nessun generatore modificato; nessun nuovo algoritmo di aggregazione, ombra di contatto o z-buffer. Persistenza retrocompatibile in lettura, selettore UI e CLI, galleria per stile. 11 nuovi Fact, 322 attesi; R19: test superati secondo conferma utente; 322 casi attesi, TRX non ricevuto. Questo gate cumulativo copre anche le modifiche intermedie; giudizio visivo e warning non confermati. Vedere `AUDIT_R19.md` e `DRAWING_STYLES.md`.

R20: ArchitecturalOutline, raggruppamento grafico delle masse organiche mediante proxy 3D e complete-link; nessuna modifica alle posizioni, ai poligoni di occlusione, alla generazione o ai caster. 12 nuovi Fact, 334 casi attesi. Test R20 superati secondo conferma utente (334 attesi; TRX non ricevuto), confronto visivo non confermato; vedere AUDIT_R20.md e DRAWING_STYLES.md.

R21: OrganicSketch, raggruppamento R20, tratteggio selettivo e prossimità spaziale dei caster sferici/capsulari nelle chiome delle latifoglie/arbusti e conifere LayeredConifer. Corretto appoggio a terra di entrambe le agavi in tutti gli stili. 14 nuovi casi (10 Fact + 4 Theory rows), 348 attesi; build e test R21 non eseguiti. Vedere `AUDIT_R21.md`.

R22: ArchitecturalEngraving, enum 4. Tratteggio locale con asse strutturale proiettato o asse principale del contorno, quattro soglie e incrocio a 65 gradi. Contatto spaziale R21 e dettaglio richiesto non ridotto, masse non aggregate; gerarchia dei bordi R19. 13 nuovi casi (10 Fact + 3 Theory), 361 attesi. R21 e R22 non ancora collaudate. Ultima conferma utente R20. Vedere `AUDIT_R22.md`.

R23: utente conferma test R22 superati (361 attesi, TRX non ricevuto); baseline automatizzata corrente R22. FacetedSketch (enum 5) aggiunge 3–5 regioni grafiche proiettate per massa o pennacchio idoneo. Mantiene contorno originale, profondità e occluder, texture richiesta e ombre R22. Ritaglio esatto delle righe e delle separazioni interne; fallback incisione per regioni piccole/non idonee e altri organi. 13 nuovi Fact, 374 casi attesi. Nessuna compilazione o collaudo visivo R23 eseguito. Vedere `AUDIT_R23.md`.

R24: cinque convenzioni planimetriche indipendenti più Inherit. Schematici assi reali per ColonizationPlant e LayeredConifer, puntinato vettoriale ritagliato e occluso, fallback organi individuali. Persistenza retrocompatibile v1; 12 nuovi Fact, 386 attesi. Ultima conferma utente R22; R23 e R24 da collaudare. Nessuna modifica morfologica.
