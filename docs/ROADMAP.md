# Roadmap — ProceduralFlora

**Sospensione dell'espansione estetica dopo LE10.** Nessun motore promosso. Legacy (0) default; Enhanced (2) sperimentale; Catalog ritirato, archiviato. LE08 accettata operativamente con parità differita. Il prossimo lavoro è diagnostico, non un'altra trasformazione cumulativa.

| Fase | Stato / obiettivo |
|---|---|
| R34–R34B | Libreria foglie isolate conservata |
| LE01–LE06 | Proiezione analitica, varietà e illuminazione; velocità raggiunta, effetto ciottoli persistente |
| LE07 / R1 | Quota rara, fix RNG, rete di sicurezza storica; gate R1 non documentato |
| LE08 | Rimozione del motore ritirato; gate riportato superato; parità differita dall'utente |
| LE09 | L e Delta; review reale disponibile, giudizio utente ancora ciottoli; gate non documentato |
| LE10 | Gerarchia dimensionale e spostamenti centri; peggioramento riferito, gate 574/575 e vettori acquisiti |
| LE10 HANDOFF R1 | Consolidamento documenti, correzione metadati strumenti, root ZIP; motore e test invariati |
| LE11A–B | Audit e acquisizione LE10 completati; evidenze di un esemplare, tre viste. |
| LE11C | Laboratorio A/B/C/D acquisito; 21/21 parità, A/C passano Composition, B/D falliscono. |
| LE11C R1 | Compatibilità codifica Windows PowerShell 5.1: BOM UTF-8 sui quattro script non ASCII. Nessun avanzamento estetico; laboratorio poi eseguito con successo. |
| LE11C2 | Rollback mirato approvato: chiamata, metodo e helper esclusivo rimossi; gate 575 superato e parità 24/24 riportati dall’utente (TRX non acquisito). Concluso. |
| LE11D1 | Laboratorio G0–G3 implementato; verifica matematica indipendente 48/48; esecuzione e apertura pagina riportate OK; preferenza estetica non acquisita. |
| LE11D2 | Laboratorio spline cubica S0/D/S1/S2/S3 implementato; 60/60 proiezioni e controlli indipendenti, esecuzione .NET e review visiva da acquisire. Prossimo: raccordo lobi isolato. |
| LE11D3 | Raccordo implicito di lobi curvi O0–O3, 48 proiezioni indipendenti; riscontro utente positivo, report Windows non acquisito. |
| LE11D4 | Laboratorio su tre chiome effettive, confronto Skeleton/Legacy/Enhanced/O1/O2, frame comune; implementato, 60 SVG attesi. Test riportati superati dall’utente; tavole/report non acquisiti, scelta estetica ancora aperta. Nessuna integrazione produttiva. |
| LE11E | Laboratorio luce fissa su O2, confronto Flat/Direct/Wrap/Crown, 72 SVG attesi, 48 mappe indipendenti; riscontro positivo generale utente, report originale acquisito in LE11F1, preferenza di variante non acquisita. |
| LE11F | Implementato confronto fattoriale 2×2×2 di contorni, archi Legacy e tratteggio sulla medesima O2/Crown. 120 SVG attesi e audit campionato della profondità locale (senza cambiare painter). Da collaudare e valutare. |
| LE11F1 | Correggere il vincolo a quadranti dei laboratori D4/E/F: confronto Quadrant/Yaw/YawPitch/YawPitchRoll, centri e scale fissi, 120 SVG attesi. Evidenza E acquisita 74/74; 80/80 yaw continui non cardinali ricostruiti. Test OK riportati; tavole e report acquisiti in G R1, preferenza specifica non acquisita. |
| LE11G | Strumento di consolidamento e piano LE12 implementati; acquisizione F1/F e selezione visiva aperte. Vedere LE11G_CONSOLIDAMENTO. Nessuna integrazione automatica. |
| LE11G R1 | Evidenza F1 originale acquisita e verificata; 80 yaw distinti, 33 pitch saturi, 8,63% di disaccordi significativi nei campioni sovrapposti. F assente; selezione estetica ancora aperta. Produzione invariata. |
| LE12A–E (proposto) | Contratto volume, proiezione/hit, visibilità locale, segno, integrazione Enhanced con review ampia; gate separati in LE11G_CONSOLIDAMENTO. Nessuna promozione automatica. |
| R35–R38 | Backlog differito |

Criteri di ripresa: distinguere la morfologia isolata dalla lettura di insieme; non creare nuovi ciuffi, non togliere indiscriminatamente i bordi, non accumulare parametri per compensare difetti non identificati. Priorità qualità estetica: generazione sotto 500 ms, aumenti ragionevoli ammessi; non applicare il precedente guardrail arbitrario ±10% come requisito. Benchmark LE10 ricevuto, mediane Full Enhanced 104–143 ms; CLI a freddo e latenza GUI non equivalenti. Nessun altro intervento prestazionale finché non necessario.

## Requisiti e criteri specifici

**R35 — profondità delle superfici legnose.** R32 usa cap solo su masse e pennacchi, legno scalare. Partire da assi campionati e raggi effettivi (R29), studiare una profondità locale del tubo/raccordo rispetto alla camera, non basata soltanto sulla media della catena. Distinguere tratto frontale e bordo; verificare Y/T, rami che si incrociano senza parentela, proiezioni end-on, rotazioni 0/90/180/270, crescita, occlusioni legno-foglie e fra rami. Confrontare con diagnostica reale, conservare l'output vettoriale. Non promettere superficie esatta o mesh prima del prototipo.

**R36 — fill solidi con visibilità locale.** R32 disattiva composizione locale quando ShadowFills effettivo è true. Studiare una partizione delle regioni visibili e clipping dei fill/maschere carta secondo la stessa profondità locale; preservare aperture, ordine dei livelli, grigio #B8B8B8, Modulor nero, SVG/PNG/preview coerenti; DXF resta lineare. Test: due cap che si scambiano la precedenza, regioni concave, bordi tangenti, fill anteriori/posteriori, profili export, growth, fallback esplicito quando non supportato. Nessuna dipendenza raster per l'export vettoriale.

**R37 — dettaglio fine adattivo.** Collegare la tassonomia R34 al microprofilo delle masse, mantenendo scala macro della chioma, meso delle masse raccordate Enhanced, micro delle foglie. Densità selettiva vicino ai bordi visibili e alle ombre di contatto, segni orientati dalla superficie e dai rami originali (non dalle ramificazioni supplementari eliminate), vuoti nelle luci; variazioni semantiche di margine e forma, non rumore casuale indiscriminato. Considerare lunghezze e spessori fisici su carta, budget per massa e scena, LOD deterministico. Confrontare stili e rotazioni, evitare aliasing, perdita della silhouette, falsi contorni e costi incontrollati. La forma fogliare non impone il disegno di tutte le foglie di un albero.

## Backlog non cancellato

- Approfondimento ABOP oltre le sezioni già studiate, incluse palme, sviluppo di gemme/fiori/frutti, lamine non planari, nervature e collisioni; eventuali architetture calibrate per famiglie reali.
- Trasporto orientazionale dei figli nelle ramificazioni armoniche, raccordi 3D e fibre continue fra rami; integrazione R35 da valutare.
- Campo tangente del tratteggio continuo sulla superficie; ombre di contatto più accurate e profondità locale per singoli organi; classificazione di bordi fra elementi e raggruppamento compatibile con R32.
- LOD automatico su scala/zoom, riduzione dei costi prima del compositing, indicizzazione e robustezza numerica; priorità e rischi in [AUDIT](AUDIT.md).
- Recupero fonte TD-Grafik, verifica diritti delle fonti/Modulor prima di una distribuzione pubblica, collaudo effettivo delle anteprime e strumenti.
