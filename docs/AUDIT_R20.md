# Audit R20 — Architectural Outline

Baseline R19: manifest 259/259 verificato; test passati secondo conferma utente, 322 attesi, TRX non fornito. Ultimo TRX R14 corretta B. R20 modifica solo l'emissione grafica e le policy, non la costruzione dei generatori o il calcolo delle ombre. Il default e DepthStudy mantengono le politiche R19; nessun precedente sorgente dei test modificato. Nessuna nuova dipendenza.

## Verifiche richieste

- 334 casi xUnit attesi, 12 nuovi Fact. Build e XML build con validate.ps1. Confrontare SVG/DXF R19/R20 per i due stili precedenti, stessi parametri, versioni e seed.
- Confrontare ArchitecturalOutline con BotanicalDetailed e DepthStudy, seed e camera uguali, anche a scala fisica uguale. Controllare bordi esterni, cavità, legno e dettagli non nascosti. Verificare che gruppi distinti conservino la divisione anche cambiando azimuth.
- Verificare checkbox Modulor, ombre solide e controlli disattivati; tornare a BotanicalDetailed e verificare che le impostazioni precedenti siano ancora disponibili. Provare history/preset e tutti i profili.

## Limiti

Raggruppamento grafico conservativo, non fusione delle superfici 3D. Proxy sferico e complete-link greedy, indipendente dalla camera ma non ancora basato sulla topologia dei rami. Nessun nuovo algoritmo di illuminazione o occlusione locale per punto. Raggruppamento solo nelle famiglie con OrganicFoliageForm. Scelte di soglia e densità da collaudare visivamente. Nessun SDK .NET/PowerShell nell'ambiente di preparazione, quindi i test e il gate R20 non sono stati eseguiti. Vedere DRAWING_STYLES.md per i contratti.

## Esito statico

- 18/18 sorgenti C# dei test precedenti byte-identici.
- 1237 blocchi XML ben formati; 7 file AXAML/progetto/props XML validi.
- Due esempi numerici di grouping verificati indipendentemente in Python, non esecuzione del codice C#.
- Conteggio 12 Fact, gate 334.
