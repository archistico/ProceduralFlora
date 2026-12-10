# Audit R24 — Plan Symbols

Baseline R23, 270 checksum verificati. Ultima baseline collaudata secondo utente R22 (361 attesi, TRX non ricevuto). R23 non ancora confermata.

Modifiche mirate alla rappresentazione: PlanStyle, PlanSymbols, SceneRenderer, proiezioni assi ColonizationPlant/LayeredConifer, opzioni, persistenza v1 opzionale, export, UI e CLI. Il codice di costruzione botanica rimane invariato. Si mantiene Inherit come default. Nessuna dipendenza aggiuntiva.

12 nuovi Fact (386 attesi). I nuovi test verificano indipendenza, filtro/occluder, clipping, zero densità e determinismo, proiezione elevazione invariata, contorno con assi, conifera scheletrica, fallback agave, round-trip e compatibilità v1. Non eseguiti: SDK e PowerShell indisponibili.

Decisioni non ancora validate esteticamente: soglia ramo 12%, puntinato limitato a 256 siti per massa, assi visibili attraverso vegetazione, fallback organi individuali. In modalità scheletrica gli item delle piante supportate vengono omessi e non occultano altri elementi; la quotatura usa la geometria precedente alla rimozione. Per composizioni l'overlay è diagrammatico, non una soluzione di visibilità fisica. R25: livelli di dettaglio, R26: revisione comparativa.
