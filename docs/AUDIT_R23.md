# Audit R23 — Faceted Sketch

## Baseline e ambito

R22, manifest verificato prima delle modifiche. Conferma utente: test passati; 361 casi attesi, TRX non ricevuto. R23 introduce solo un trattamento grafico, non modifica la generazione 3D né il ground fix agavi. I cinque stili precedenti conservano la loro policy.

## Implementazione

- `FacetedHatch.cs`: fino a cinque siti validi, celle di supporto con clipping di semipiano, hatch ritagliato con Clip.Inside, separazioni contrastate e uniche.
- `Shading.Hatch`: ramo FacetedSketch limitato a masse/pennacchi; fallback R22; fill opzionali continui.
- `ColonizationPlant` e `LayeredConifer`: riuso del tono R22 e dell'occluder; nessuna modifica ai costruttori.
- `DrawingStyles`, App, CLI, gallery: enum 5 e nuovi controlli; persistito attraverso il campo DrawingStyle esistente.
- `FacetedSketchTests`: 13 Fact; gate da 361 a 374 attesi.

## Limiti e gate

Non disponibile SDK .NET o PowerShell nel container; nessun test xUnit dichiarato eseguito. Da verificare qualità visiva, prestazioni, congruenza tra preview ed export. La suddivisione avviene in 2D nella massa proiettata e non risolve l'ordinamento di profondità locale di solidi intersecanti. Le soglie sono iniziali. Vedere DRAWING_STYLES.md e GATE_CUMULATIVO.md.
