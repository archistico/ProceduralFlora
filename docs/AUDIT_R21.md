# Audit R21 — Organic Sketch e appoggio agavi

Baseline R20, 334 casi attesi, test superati per conferma utente (TRX non ricevuto). Nessuna nuova dipendenza. OrganicSketch è un'opzione separata: precedenti enum e default conservati. Implementazione e criteri in DRAWING_STYLES.md. La rosetta in R20 iniziava a Y=size*0.045 per ogni foglia, lasciando uno spazio positivo fra base e terreno; in R21 tutte le foglie condividono l'origine locale, le punte restano identiche, eventuali campioni negativi vengono limitati a Y=0. Nessuna modifica ad altre morfologie.

## Accettazione

- 348 test cumulativi previsti, di cui 14 nuovi; nessun precedente sorgente test modificato.
- Due rosette, due seed, quattro rotazioni, due crescite: appoggio effettivo anche con terreno disattivato.
- Confrontare in vista identica OrganicSketch con R20 Outline, DepthStudy e BotanicalDetailed; valutare luce, contatti e dettaglio fine. Usare galleria con -AllViews, luce Sun/Drafting e shading on/off nella UI.
- Profilo Plotter conserva assenza di fill; CAD conserva shading off; preferenze memorizzate non mutate. Nessun formato JSON nuovo.

## Limiti

Nessun SDK .NET o PowerShell disponibile nell'ambiente; test e warning non verificati a runtime. Nessun rendering visivo effettivo prodotto. La prossimità è un massimo locale di contributi porosi e non un'ombra fisica; non copre gli emettitori privi di caster. Il termine di contatto è applicato ai campioni delle chiome colonization e LayeredConifer; gli altri usano solo la rimappatura tonale comune. Nessuna correzione della profondità singola per massa. Verificare prestazioni dei caster grandi e scelta delle soglie. Le ombre solide restano neutre, dietro le linee.
