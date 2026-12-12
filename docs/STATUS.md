# Stato corrente — LE11D3 (laboratori isolati; produzione LE11C2)

**Stop allo sviluppo estetico.** L'utente l'11/12/2026 ha segnalato un peggioramento dopo LE10 e ha richiesto il passaggio a nuova chat. Non ha approvato la resa Enhanced. La gerarchia dimensionale non va estesa automaticamente. LE11C2 rimuove esclusivamente la gerarchia LE10 dopo il laboratorio acquisito; nessuna nuova geometria o modifica ai test.

| Area | Stato |
|---|---|
| Motori | Legacy (0) default, LegacyEnhanced (2) sperimentale; Catalog ritirato in LE08 |
| Ultimo gate riportato superato | LE11C2, 575 attesi, zero warning XML, parità 24/24; console utente 12/12/2026, TRX non acquisito |
| Parità LE07 | 4.530/4.530 e 6/6 fixture riportate da console; digest originale conservato, file Windows non acquisiti |
| LE07-R1 e LE08 | Gate R1 e parità R1/LE08 non documentati; verifica differita esplicitamente dall'utente, non certificata |
| LE08 prestazioni | 6/6 Full entro ±10% rispetto a LE07, 30/30 profili Stable dichiarati; confronto R1 mancante |
| LE09 | O/I/T/L/Delta; review originale verificata 12/12 export, effetto ciottoli confermato dall'utente; gate 574 attesi non documentato |
| LE10 | Gerarchia dimensionale e spostamento centri; giudizio estetico negativo; review originale acquisita e verificata 12/12; gate Windows 574/575, fallisce CompositionAppliesEnhancedOnlyToBroadleafTree |
| Handoff R1 | Sorgenti e test identici a LE10; corretti conteggi, identità attese e label degli strumenti; manifest verificato, nessun gate .NET locale |

**LE11C R1:** corretto errore di parsing Windows PowerShell 5.1 segnalato dall’utente (UTF-8 senza BOM). Aggiunto esclusivamente BOM ai quattro script non ASCII; nessuna variazione di logica. Esecuzione diagnostica acquisita e verificata.

**LE11C:** laboratorio Windows concluso: 36 coppie, 72/72 hash, 21/21 confronti, A/C passano entrambi i Fact, B/D falliscono Composition. A riproduce LE09 per il caso osservato.

**LE11C2:** rimosse chiamata, implementazione e helper privato esclusivo; tutti i test originali invariati, 575 attesi. Gate cumulativo superato e parità 24/24 riportati dall’utente il 12/12/2026; TRX/log non acquisiti. Nessuna accettazione estetica. Priorità estetica, generazione sotto 500 ms e niente ottimizzazioni marginali. L’utente richiede masse con asse curvo, non semplici ellissoidi rettilinei ruotati.

**Priorità:** diagnosi comparativa, non LE11 acritica. Usare Legacy come controllo, isolare forma fisica / disposizione / segno grafico / scala. LE09 e LE08 restano disponibili come checkpoint, non dichiarare uno di essi esteticamente migliore senza riscontro. Leggere [RIPRESA_NUOVA_CHAT](RIPRESA_NUOVA_CHAT.md), [AUDIT](AUDIT.md), [ROADMAP](ROADMAP.md).

**LE11D1:** strumento isolato implementato, verifica matematica indipendente 48/48; esecuzione e apertura della pagina riportate OK dall’utente il 12/12/2026; report e hash originali non acquisiti. Nessuna modifica produttiva, nessuna accettazione estetica. Vedere [CURVED_MASS_LAB](CURVED_MASS_LAB.md).

**LE11D2:** implementato laboratorio spline 3D S0/D/S1/S2/S3, verifica indipendente 60/60 proiezioni, frame e normali campionate, margini positivi; esecuzione .NET da acquisire. Vedere [CURVED_MASS_LAB](CURVED_MASS_LAB.md). Nessuna integrazione o nuova accettazione estetica.

**LE11D3:** laboratorio isolato di fusione implicita di lobi curvi O0–O3, 48 proiezioni indipendenti, .NET e review estetica da acquisire. LE11D2 ancora senza esito Windows documentato. Produzione/test invariati. Vedere CURVED_MASS_LAB.
