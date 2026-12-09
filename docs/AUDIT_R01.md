# Audit R01

Aggiornamento R01A (9 dicembre 2026): build R01 riuscita secondo output fornito dall’utente (0 errori, 2 avvisi xUnit2031). Corretti i due usi di Assert.Single con Where, senza cambiare i predicati. Nessun cambiamento a src/, agli asset o al numero dei test. Build R01A e test non eseguiti in questo ambiente.

Origine: ProceduralFlora4.zip; SHA-256 `fcb929a637d21ee81dbc10d40b23dc09232b5942111cf6c4b104184aaa69c558`.

- ZIP originale: CRC di tutte le voci verificato.
- File originali: 57; conservati 54 byte-per-byte, modificati 3 (README, soluzione, gitignore); rimossi 0.
- File sotto src/: 40/40 identici.
- Asset e documenti originali sotto docs/: 12/12 identici.
- XML dei quattro csproj e Directory.Build.props: parsing riuscito; registrazione del progetto di test nella soluzione verificata staticamente.
- Test previsti: 36. Compilazione, restore, esecuzione dei test e script PowerShell **non effettuati** per assenza degli strumenti; nessuna affermazione di superamento.
- Nessuna tavola comparativa generata; eseguire il relativo script.

Nuovi file (esclusi questo audit e il manifest):
- `CHANGELOG.md`
- `docs/PIANO_R02.md`
- `docs/ROADMAP.md`
- `docs/STATUS.md`
- `docs/TESTING.md`
- `tests/ProceduralFlora.Tests/ExportTests.cs`
- `tests/ProceduralFlora.Tests/GenerationTests.cs`
- `tests/ProceduralFlora.Tests/GeometryTests.cs`
- `tests/ProceduralFlora.Tests/ProceduralFlora.Tests.csproj`
- `tools/compare-outlines.ps1`
- `tools/validate.ps1`
