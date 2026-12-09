# Audit R19 — Drawing Styles / Depth Study

Baseline: R18, manifest 256/256 verificato prima delle modifiche. Ultima esecuzione confermata R14 corretta B, 303/303. .NET SDK e PowerShell non disponibili qui. Nessuna dichiarazione di build o test superati per R19.

## Scelte

- Introdurre uno stile opt-in reale ma limitato (`DepthStudy`), prima dei nuovi stili architettonici completi. Default `BotanicalDetailed` (ordinal 0). Nessuna nuova dipendenza, nessun cambio dei generatori. I valori enum precedenti rimangono invariati.
- `RenderContext.ShadowAt` trasforma solo la risposta di ombra già calcolata per lo stile scelto. Luce e camera sono responsabilità diverse; non simulare ombre usando l'ordine camera. Curva sperimentale +0.6*s*(1-s) (max +0.15); da approvare visivamente.
- `SceneRenderer` applica la gerarchia di penna dopo il clipping e cleanup: solo `Outline` + `Internal` diventano `InternalOutline`. Nessuna mutazione di vertici da questa fase; non si promette identità delle linee dipendenti dal tono quando shading è attivo. DXF aggiunge layer solo quando presente per preservare il default; SVG 0.28 mm, UI 0.92 DIP. Profilo Plotter conserva precedenza di penna uniforme. No cambio del calcolo dei bounds o del Modulor R18.
- UI cambia solo rendering, non geometria; reset riporta default. CLI `--drawingstyle`. Snapshot v1: campo aggiuntivo opzionale in lettura, con default botanico per file precedenti; scrittura lo include. Versioni precedenti del software possono rifiutare i nuovi JSON, non è garantita compatibilità all'indietro del writer. Enum sconosciuti rifiutati da validazione/renderer/export; profili conservano selezione, ma possono sovrascrivere shading o penna.

## Verifiche previste

11 nuovi Fact, 322 cumulativi attesi; tutti i test R18 conservati. Confronto sintetico dei bordi frontali a profondità invertita; caster luce/owner; identità coordinate senza shading; persistenza, layer e default. Galleria parametrica 37 casi per stile. Nessun benchmark o confronto SVG R18/R19 eseguito. Limiti della profondità per item e dei caster in DRAWING_STYLES.md; non correggere per ipotesi prima di evidenze.
