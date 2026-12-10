# Audit R22 — Architectural Engraving

Baseline: R21 manifest 264/264 verificato. Ultima conferma test utente R20 (334 attesi), R21 non confermata. R22 aggiunge lo stile enum 4 e 13 test. Nessun cambiamento alle formule di costruzione della pianta o alla base delle agavi R21. Nuovo `Geometry/EngravingHatch.cs`, `ArchitecturalEngravingTests.cs`; modificate soltanto policy, emettitori di resa, binding, documentazione e script. Nessun nuovo campo persistente.

Vedere `DRAWING_STYLES.md` per formule e precondizioni, `GATE_CUMULATIVO.md` per confronto. Le soglie 0.28/0.52/0.74/0.92, l'incrocio 65° e il limite isotropia 0.12 sono scelte grafiche sperimentali, non dedotte quantitativamente dalle tavole. I tratti speciali, in particolare rocce e nucleo chioma, conservano il trattamento esistente; non tutto il rendering è un campo tangente. Il nuovo stile prevale sulla famiglia di hatch suggerita dai profili ma non riattiva Shading o ShadowFills se disattivati da CAD/Plotter.

Verifiche statiche soltanto: SDK .NET e PowerShell non disponibili. Build, xUnit, qualità grafica e prestazioni da verificare.
