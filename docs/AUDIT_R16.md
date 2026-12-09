# Audit R16

Incremento mirato alla resa visiva delle ombre solide.

## Obiettivo

- mantenere i riempimenti solidi delle ombre sotto al linework;
- usare un grigio neutro dedicato al posto del nero d'inchiostro;
- allineare preview Avalonia/PNG ed export SVG.

## Ambito

File applicativi modificati:

- `src/ProceduralFlora.App/Controls/PlatePainter.cs`
- `src/ProceduralFlora.Core/Export/SvgExporter.cs`

File documentali aggiornati:

- `CHANGELOG.md`
- `README.md`
- `docs/STATUS.md`
- `docs/ROADMAP.md`

## Note

- Nessuna modifica alla geometria, al clipping, ai generatori, ai seed o ai profili di export.
- Nessun nuovo caso xUnit aggiunto.
- Il layering dei fill rispetto ai tratti era già corretto; R16 rende il comportamento esplicito nella documentazione e migliora la leggibilità visiva grazie al nuovo colore neutro.
