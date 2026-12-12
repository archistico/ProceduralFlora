# Collaudo e criteri di accettazione — LE11F1 / produzione LE11C2

.NET 10 SDK, NuGet e PowerShell su Windows. Test LE10 invariati; rimossa la sola gerarchia in LE11C2. Eseguire dalla cartella ProceduralFlora:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\validate.ps1 -XmlDocumentation
```

575 attesi (574 LE09 + 1 Fact LE10), identità esatte in tests/reference/audit/le10-expected-tests.txt, zero errori e warning. Gate Windows LE10 acquisito: 574/575, fallimento CompositionAppliesEnhancedOnlyToBroadleafTree. A supera il Fact mirato. Gate LE11C2 superato secondo console utente 12/12/2026, 575 attesi e zero warning XML; TRX/log non acquisiti, nessuna esecuzione locale. Il nuovo Fact LE10 verifica solo gerarchia dei raggi e determinismo. Se il gate fallisce, conservare TRX e log, non cambiare aspettative per farlo passare.

## Compatibilità PowerShell su Windows

Gli script `.ps1` devono essere ASCII oppure UTF-8 con BOM, per evitare la decodifica ANSI di Windows PowerShell 5.1. In LE11C R1 il BOM è stato aggiunto a `review-le11c-hierarchy.ps1`, `compare-drawing-styles.ps1`, `compare-le08-performance.ps1` e `review-legacy-enhanced.ps1`. I contenuti dopo il BOM sono identici alla baseline LE11C. Nessun test eseguito localmente; il precedente errore di parsing è documentato. Non sovrascrivere uno script singolo senza aggiornare il manifest del pacchetto.

## Laboratorio LE11C (storico, concluso)

Da eseguire esclusivamente sul pacchetto LE11C R1 originale, non su LE11C2: il guard del sorgente lo impedisce intenzionalmente. Evidenze originali acquisite.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11c-hierarchy.ps1
```

Aprire `artifacts/le11c-hierarchy-review/index.html`. Inviare l’intera directory ZIP. Attesi 36 coppie SVG/DXF (24 a scala fissa, 12 storiche), 8 esiti di test mirati, 21 confronti di parità, `run-info.json` Complete, log, TRX, sorgenti e hash delle build. Nessun obbligo di 8/8 passati: A/C possono intenzionalmente non rispettare il Fact LE10; il test Composition resta invariato. Il gate cumulativo originale conserva 575 attesi; LE11C2 riportato superato. Non rieseguire benchmark per ogni esperimento; generazione sotto 500 ms e qualità estetica prioritaria. Scala predefinita 1:100 A4; se non entra, usare `-Scale 150` con nuova directory per tutte le varianti. Nessun test automatico misura la qualità estetica.

## Review produttiva corrente (LE11C2)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-legacy-enhanced.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-legacy-matrix.ps1 -ElevationOnly
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\benchmark-legacy.ps1 -AllViews
```

Output `artifacts/le11c2-production-review`, `artifacts/le11c2-matrix-review`, `artifacts/le11c2-benchmark`. Per il controllo mirato usare lo script di verifica sotto; non serve la matrice o il benchmark adesso. La review semplice usa auto-fit e produce 6 SVG + 6 DXF; la matrice usa scala export condivisa per coppia e 288 SVG in elevation o 864 con tutte le viste. 12 seed, quattro chiome, tre valori .3/.5/.8. Non promuovere Enhanced senza approvazione estetica. Confrontare LE09 originale, Legacy e LE10; vedere AUDIT per l’esperimento isolato LE11C.

## Parità storica (differita)

Non applicare il gate parità LE08 a LE09/10 che modificano intenzionalmente Enhanced. Per recuperarlo usare SOLO gli ZIP originali LE07-R1 e LE08-CANDIDATE. La procedura completa è in docs/TESTING.md di LE08 e negli script di quelle release; tool corrente bloccato dal digest storico. Digest immutabile del riferimento LE07 riportato da console: `e683da62a53e9ca39d728768afe31e0c5fba7aceb18cf0467a7069a2296a8a1d`. Materiale Windows non ricevuto; non ricrearlo per far tornare gli hash. Gate R1, fixture, smoke e benchmark definitivo differiti; non considerarli superati. Conservare i riferimenti e registri audit presenti. Non bloccare la diagnosi estetica per questa decisione esplicita dell'utente.

## Matrice delle interazioni

| Area | Prove obbligatorie prima della promozione di default |
|---|---|
| R28/R29 | Quattro combinazioni HarmonicBranches/SmoothJunctions, spoglio/frondoso, crescita .65 e 1, più azimut; verifica assi, attacchi, raggi e proxy ombra |
| R30 | Colonization/Monopodial/Sympodial con e senza flag R28/R29; più morfologie; documentare forme non supportate (pendule, multifusto) |
| R31 | Agave Open/CompactRosette e Fern Arching/Upright a .45/.8/1, DevelopingOrgans off/on, tre viste; FloweringHerb Daisy/Clustered in plan e axonometric; appoggio, attacchi, ombre e pattern |
| R32 | LocalDepth off/on con NoFills, broadleaf/conifer/arbusti/composizioni, più azimut, crescita, contorni; con fill effettivi e plan indipendente verificare fallback (LocalDepthActive/Reason), confronto diagnostico |
| Drawing/Plan/LOD | Sei stili, sei plan, quattro LOD; controlli effettivi dei fill, ombre, quote, figure e profili, scene composte |

Usare [Geometry Diagnostics](GEOMETRY_DIAGNOSTICS.md) e i comandi dei singoli contratti. Lo script `review-diagnostics.ps1` consente di combinare flag, crescita, vista e azimut. Verificare che diagnostica accesa/spenta lasci gli export normali identici; contatori dei due compositori hanno denominatori differenti.

## Desktop e formati (manuale)

- Cambiare rapidamente seed, tipo, slider, camera, stili e crescita; solo la richiesta corrente può pubblicare, arrestare Grow/Plot senza plate obsolete; pan/zoom/fit, resize, annullamento picker, chiusura durante lavoro, ripristino history e preset. Verificare i controlli visibili/effettivi con opzioni non supportate.
- Preset: salvataggi indipendenti anche con nome uguale, favorite/filter, load/merge/import/export, round-trip campi nuovi e assenti, input JSON malformato, dimensioni e capacità, file legacy; dopo backup testare protezione dei due file dati attivi. Non sovrascrivere dati personali.
- SVG: struttura XML, testo Unicode, unità mm, scala richiesta rispettata (es. 1 m a 1:100 = 10 mm), formato che non contiene la pianta deve rifiutare senza scrivere. DXF in metri, polilinee chiuse dove previsto, layer semantici, testi, import effettivo in CAD. Profili Custom/Cad/Plotter/Illustration/ArchitecturalPlate. Plotter: penna uniforme, assenza fill/testi/Modulor; preview PNG resta distinta dai profili. Verificare riempimenti neutri sotto linework, aperture Modulor e appoggio.
- Export: destinazioni coincidenti e file riservati rifiutati prima della generazione, riscrittura di file più corti, file non scrivibile, cancellazione e permessi; guardia lessicale non copre symlink/hardlink o tutti i provider; scritture multiple non atomiche.
- Prestazioni: tempi per generazione/render separati dalla CLI; seed fissi, warm-up, più repliche, complessità delle scene, numero tratti e lunghezza, memoria e cancellazione. Non affermare miglioramenti da stime teoriche.

Registrare i difetti riproducibili nel documento AUDIT, aggiornare i test e verificare integralmente il pacchetto. Non conservare gallerie, screenshot e log storici in docs; archiviare esternamente o nel pacchetto della release che li ha prodotti.

## Laboratorio R34–R34B

28 nuovi Fact complessivi rispetto a R33: 15 R34 per profili, apici/basi, crescita, deformazione, nervature, tre viste, export, LOD e input non validi; 13 R34A per lobi basali, attacco interno, sezione circolare, topologia composta, molteplicità dei nodi, gerarchie, determinismo, export e limiti. Eseguire `dotnet run --project src/ProceduralFlora.Cli -c Release -- --leaf-gallery artifacts/leaf-gallery-r34a` (directory nuova). Attesi 69 SVG, 69 DXF, 3 file index/samples/status + manifest con 141 voci. Verificare hash e scala fissa 1:2; le forme R34 devono restare identiche, controllare che le foglioline siano distinte, il rachide connesso, la sezione terete non degeneri in pianta, il picciolo peltato emerga correttamente in viste posteriori. Controllare anche sovrapposizioni e clipping; non promettere visibilità esatta. Gate corretto R33A/B e R34/A ancora aperto. Non confondere verifiche matematiche indipendenti con test .NET.

R34B: 13 nuovi Fact (41 da R33). Verificare apici e sinus terminali, incisioni con lamina unica, nervature radiali, base obliqua, sezioni revolute, collegamento collare/lamina, foro perfoliato e export. Comando cumulativo `dotnet run --project src/ProceduralFlora.Cli -c Release -- --leaf-gallery artifacts/leaf-gallery-r34b`: directory nuova, 84 SVG + 84 DXF, index/samples/status e manifest 171 voci. I 69 campioni precedenti mantengono le API e i parametri originali. I nuovi campioni wireframe non sono test di hidden-line removal. Verifiche indipendenti delle formule: 900 contorni proiettati validi, 400 controlli su arco circolare e 256 controlli su settori anulari. Gate e galleria non eseguiti.

## Gate di parità mirato LE11C2

Dopo il gate cumulativo eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11c2-rollback.ps1`. Genera i sei SVG e sei DXF storici, confronto esatto contro LE09 e A storico LE11C (12/12 file per ciascun riferimento). Qualunque divergenza blocca la dichiarazione di parità. Parità 24/24 riportata dall’utente il 12/12/2026 insieme al gate completo. Log/TRX non acquisiti; non richiedere nuovamente il gate per il laboratorio. Nessun benchmark o matrice necessario.

## LE11D1 — laboratorio di curvatura

Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11d1-curvature.ps1`. 48 SVG, manifest output 50/50 attesi; aprire index.html. Contratto e limiti in [CURVED_MASS_LAB](CURVED_MASS_LAB.md). Il tool non è incluso nella solution produttiva; compila separatamente con -warnaserror e XML attivo. Nessuna necessità di ripetere gate 575 per questo incremento.

## LE11D2 — laboratorio spline

LE11D1 eseguito e pagina aperta con esito OK riportato dall’utente (12/12/2026); report originale non acquisito. Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11d2-spline.ps1`. 60 SVG, manifest output 62/62, 1935 frame/scale, 30480 normali, 15 margini e 12 riferimenti analitici attesi. Contratto e limiti in [CURVED_MASS_LAB](CURVED_MASS_LAB.md). Compilazione separata con -warnaserror; nessun gate produttivo o benchmark richiesto.

## LE11D3 — laboratorio raccordo implicito

Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11d3-organic.ps1`. Attesi 48 SVG, manifest output 50/50, 6 overlap, 9 bound, 36 monotonicità. Compilazione separata con -warnaserror e XML; controllo convergenza di area e anelli chiusi. Vedere CURVED_MASS_LAB. Non ripetere il gate 575 per questo incremento. LE11D2 e LE11D3 esecuzioni Windows non acquisite.

## LE11D4 — laboratorio chioma

Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11d4-crown.ps1`. Attesi 60 SVG, manifest output 62/62, 3 confronti layout Legacy/Enhanced, una calibrazione per massa e verifiche template. Compilazione separata con -warnaserror; nessun gate produttivo o benchmark. Il giudizio positivo su D3 non sostituisce un report Windows. Vedere CURVED_MASS_LAB per contratto e limiti.

## LE11E — laboratorio illuminazione

D4 test riportati passati dall’utente, report originale non acquisito. Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11e-light.ps1`; attesi 72 SVG, manifest output 74/74, tre confronti layout, 12 invarianti O2 e mappe di normali non vuote. Aprire `artifacts/le11e-light-review/index.html`. Compilazione separata con -warnaserror; nessun gate produttivo o benchmark. Inviare output se utile per confronto; vedere CURVED_MASS_LAB.

## LE11F — laboratorio segno grafico

LE11E: riscontro positivo generale utente; report acquisito successivamente in LE11F1. Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11f-ink.ps1`; aprire `artifacts/le11f-ink-review/index.html`. Attesi 120 SVG, report e index, manifest output 122/122. Tre layout, 12 invarianti O2, 12 gruppi di controlli sulle effettive sequenze XML di base, definizioni tonali e livelli di segno; 12 audit ink e 12 depth. Autocontrollo preliminare con quadrati sintetici, sovrapposizioni e foro. Build separata con -warnaserror, XML attivo. Nessun gate produttivo o benchmark da ripetere. Inviare output se utile per LE11G.

## LE11F1 — orientamento

Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11f1-orientation.ps1` e aprire `artifacts/le11f1-orientation-review/index.html`. Attesi 120 SVG, manifest output 122/122, 3 parità layout, 80 calibrazioni (per gli esemplari E), 320 rotazioni rigide, 4.800 campioni campo/asse, 48 convergenze rappresentative 64/96 e 48 confronti dei supporti SVG Neutral/Ink. Lo script valida anche invarianza di centro/scala e isolamento delle tre rotazioni; usa conteggi dinamici per massa. Build con `-warnaserror`, script ASCII. L’output registra audit profondità, residui e normali campionate, non occlusione risolta. Per output già presente scegliere `-OutDirectory` nuovo. Non ripetere gate 575 né benchmark. F1 non è stato compilato/eseguito localmente; report F resta da acquisire per consolidamento.

## LE11G — consolidamento senza rigenerazione

F1 test OK riportati dall’utente il 12/12/2026; contatori reali e report acquisiti in LE11G R1. Raccolta già completata per F1; non ripeterla per riprendere LE12A. Eseguire `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-le11g-consolidation.ps1` su output esistenti. F1 necessario, F facoltativo; `-OrientationDirectory`, `-InkDirectory` e `-OutDirectory` configurabili. Verifica 122 hash per laboratorio, 120 SVG, 48 audit F1 e 12 F se presente; copia bytes originali, produce index/summary/manifest e ZIP di evidenza verificato (126 file con F1, 249 con F). Nessuna compilazione o rigenerazione, nessun gate produttivo o benchmark. Il tool è nuovo e verificato staticamente, non eseguito PowerShell qui. Vedere LE11G_CONSOLIDAMENTO.

## LE11G R1 — acquisizione conclusiva

Verificati 125/125 hash esterni, 122/122 interni, 120/120 hash SVG nel report, 48/48 righe depth e 80/80 centri/scale invarianti tra le quattro configurazioni. I contatori di esecuzione del laboratorio sono riportati dal report originale, non rieseguiti. Nessun nuovo gate .NET. F originale facoltativo assente, non dedurre isolamento dei livelli dal confronto Ink. Per LE12A aggiungere controlli di distribuzione dell’orientamento, saturazione, ingombro per vista, proporzioni, terminali e terreno; per LE12B/C controllare front-hit e inversioni di precedenza locali, inclusi fill e fori. Vedere LE11G_CONSOLIDAMENTO.
