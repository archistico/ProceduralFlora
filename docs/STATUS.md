# Stato corrente — LE11G R1 (laboratori isolati; produzione LE11C2)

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

**LE11D3:** laboratorio isolato di fusione implicita di lobi curvi O0–O3, 48 proiezioni indipendenti; riscontro positivo dell’utente, senza report Windows o preferenza specifica. LE11D2 ancora senza esito Windows documentato.

**LE11D4:** laboratorio chioma con snapshot reali Legacy/Enhanced e O1/O2, 60 SVG attesi, 96 verifiche numeriche indipendenti dei template. Esecuzione/test riportati superati dall’utente; report e tavole originali non acquisiti, preferenza estetica specifica non dichiarata. Produzione/test invariati. Vedere CURVED_MASS_LAB.

**LE11E:** laboratorio isolato sulla stessa geometria O2 con luce fisica fissa e quattro modelli tonali; 72 SVG attesi, 12 verifiche invarianti geometriche. 48 mappe indipendenti e 28.009 normali campionate; riscontro positivo generale utente, report Windows acquisito in LE11F1, scelta di variante non acquisita. Nessuna modifica produttiva.

**LE11F:** laboratorio isolato 2×2×2 su O2 e Crown; contorno completo/selettivo, archi Legacy, tratteggio sperimentale indipendente. 120 SVG attesi, 12 controlli geometrici, 12 gruppi di isolamento dei livelli effettivi e 12 audit di profondità. Verifica indipendente dei quattro casi sintetici del contorno, non esecuzione .NET. Produzione/test e precedenti laboratori invariati. Vedere CURVED_MASS_LAB.

**LE11F1:** l’utente segnala orientamenti solo 0°/90° in pianta. Evidenza originale LE11E acquisita: 74/74 hash, 80 masse, quattro yaw cardinali; ricostruzione radiale continua: 80/80 non cardinali, 80 valori distinti, deviazione precedente max 44,68394°. Laboratorio nuovo con quattro rotazioni rigide incrementali, scala e centri fissi, 120 SVG attesi; pitch da terminale più vicino (proxy), roll assiale deterministico. Verifica matematica indipendente 384 campioni campo e 48 proiezioni; build/esecuzione Windows non effettuate qui. Nessuna variazione produttiva o ai test. L’esito Windows di F non è documentato. F1 esito OK riportato il 12/12/2026; report e SVG originali acquisiti e verificati in LE11G R1.

**LE11G:** consolidamento documentale, strumento di raccolta output F1/F esistenti senza rigenerazione, piano LE12 a gate separati. Scelte visive e profondità ancora aperte. Vedere [LE11G_CONSOLIDAMENTO](LE11G_CONSOLIDAMENTO.md). Produzione LE11C2 e test invariati; nessuna integrazione.

**LE11G R1:** acquisito archivio originale Windows F1, CRC OK, manifest 125/125 e 122/122, 120/120 SVG verificati anche contro report, 48/48 audit profondità riconciliati. Yaw continuo effettivo 80/80, pitch al limite ±35° in 33/80 casi. Disaccordi significativi (>0,05 m) 3.808/44.119 campioni sovrapposti (8,63%); max locale 20,07%, gap massimo 3,59 m. F originale assente. Esame visivo: ortogonalità eliminata, radialità eccessiva e alcune forme troppo allungate; nessuna selezione utente definitiva. LE12A candidato prossimo, non ancora implementato. Produzione LE11C2 e test invariati; non ripetere gate o benchmark per il solo checkpoint.
