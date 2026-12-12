# Architettura e regole permanenti

| Componente | Responsabilità |
|---|---|
| Core / FloraFactory / Elements | Geometria 3D, seed, gerarchie, volumi, sviluppo; nessuna dipendenza UI |
| LeafMorphology (R34) | Laboratorio di lamina semplice isolato: frame 3D, profili, maturità, proiezione e clip; nessuna modifica al percorso FloraFactory |
| LeafEdgeStudy / StemLeafStudy (R34B) | Laboratorio isolato: apici incisi o appuntiti, margini profondi e radiali, base obliqua, sezione revoluta e modelli di fusto con collari aperti/lamina anulare. Wireframe esplicito per le superfici non planari e gli attacchi. Nessuna integrazione nella FloraFactory. |
| ComplexLeafMorphology / CompoundLeafMorphology (R34A) | Laboratorio isolato: curve cubiche non monotone, sezioni circolari, gerarchia di assi e lamine R34 riutilizzate, attacchi reali, composizione scalare di foglioline. Nessuna integrazione nella FloraFactory. |
| GenerationSettings / FoliageMassPolicy | Validazione condivisa, Legacy default (0), Enhanced (2) per BroadleafTree e Composition. La specie della composizione non è forzata; compagni e altre specie restano Legacy. Quota O/I/T/L/Delta e scelta rara deterministica. |
| ColonizationPlant.Skeleton | Snapshot di nodi reali, crescita e posizionamento; API condivisa di ispezione. |
| MaterialRegion / BoundaryGeometry / Drawing.MaterialOccluders | Maschere pari/dispari, clipping multi-anello e composizione comune, mantenuti integralmente. |
| MaterialEngravingHatch.CoherentAngle | Accenti angolari assiali limitati, utilizzati da Enhanced. |
| OrganicFoliageForm (LE09–LE11C2) | Legacy invariato; Enhanced O costruiti dai supporti fit reali più nucleo ellissoidale, I/T variabili con T Broad, L angolare con 3 lobi e Delta con 4 lobi, rotazioni 3D prima del fit affine. Proiezione quadratica; inversa affine e coefficienti camera precalcolati per il fronte, gradiente analitico del lobo anteriore. Illuminazione selettiva nell’incisione, campo tonale e painter preesistenti. |
| Scene / SceneRenderer / Camera | Proiezione ortografica, illuminazione, policy effettive per vista, composizione, quote |
| Geometry / FoliageOutlines / Drawing | Clipping, classificazione, visibilità, contorni, semantica dei tratti |
| ShadowCasters / Shading / Hatching | Ombre direzionali, proxy di contatto, campi tonali e generazione dei tratti |
| DrawingStyles / PlanSymbols / DetailLevels | Linguaggio grafico, convenzione planimetrica, riduzione grafica a valle |
| GeometryDiagnostics | Snapshot reali opt-in, nessuna ricostruzione dalla tavola |
| Processing / PresetLibraryStore / PlateHistoryStore | Richieste, snapshot, dati persistiti, validazione e file temporanei |
| ExportProfiles / SvgExporter / DxfExporter | Policy destinazione, scala fisica, penne/layer e serializzazione |
| App / PlatePainter / MainViewModel | Avalonia, preview/PNG, pubblicazione dell'ultima richiesta, comandi |
| CurvedMassLab (LE11D1) | Laboratorio isolato C# di deformazione non affine, proiezione campionata per unione di slab, nessuna integrazione produttiva. Vedere CURVED_MASS_LAB. |
| SplineMassLab (LE11D2) | Laboratorio isolato di spline cubica, frame tangente e profilo non periodico; riusa il proiettore D1 via overload a delegati. Normali campionate e guardia di separazione specifica; nessuna integrazione produttiva. |
| CLI / tools | CliParser pubblico, PlateHistoryStore come unica fonte degli intervalli, comandi isolati per laboratori, generazione batch, stderr e exit code, report/collaudo. |

## Invarianti

- Coordinate mondo 10 unità/m; quota terreno Y=0; profondità camera crescente verso l'osservatore. Direzione della luce fisica indipendente dalla camera; DraftingLight è una convenzione grafica distinta. Non inventare ombre dal solo ordine visivo. Rispetto degli attacchi e dei raggi effettivi, geometria e caster coerenti con crescita.
- Generazione, proiezione/occlusione, stile/LOD e destinazione export sono concetti distinti. Stesso seed e configurazione deterministici nella medesima release, non promessa di identità tra release. Default originali salvo approvazione. Clipping vettoriale deve conservare polilinee e semantica, non ricongiungere tratti realmente separati. Profili di profondità R32 approssimati: vedere LOCAL_SURFACE_DEPTH.md.
- Riempimenti Shade/CastShadow grigio neutro #B8B8B8 dietro a tutti i tratti; Surface maschera carta; Modulor nero separato, fedeltà SVG utente, mano 2.26 m, due aperture, piedi a terra, scala indipendente dalla pianta, checkbox opzionale. Figura in elevazione/sheet, non serie/plan/axonometric, esclusa in Plotter; DXF polilinee chiuse. Conservare `reference/Le_Corbusier_Modulor.svg` quale sorgente della geometria, non anteprima storica. Verificare licenza prima di distribuzione pubblica.
- History/preset v1: validazione campi obbligatori, nuovi campi opzionali e default compatibili; rifiuto duplicati/ignoti, enum non validi, limite 8 MiB; cronologia 12 configurazioni, libreria 500 preset senza espulsione automatica, nomi max 100 e seed max 512 unità UTF-16 per la libreria; salvataggi tramite file temporaneo. Preset memorizzano configurazioni, non geometria congelata. Nessuna garanzia di lettura all'indietro da programmi più vecchi. Guardie export lessicali, non barriera filesystem.
- UI: solo richiesta più recente può pubblicare risultati; cancellation e lavoro CPU coordinato; preservare configurazione effettiva rispetto a controlli in corso di modifica. Esportazione PNG con PlatePainter, SVG e DXF dalla tavola; profili di esportazione non riscrivono i preset.
- Documentazione canonica aggiornata in sede, changelog sintetico, niente copie storiche o immagini non correnti. ZIP integrale autosufficiente con unica cartella radice `ProceduralFlora` e manifest SHA-256; font e altri asset runtime non rimossi arbitrariamente. Nessuna nuova dipendenza senza motivazione. C# XML in inglese con semantica, unità, precondizioni, ritorni, limiti ed effetti collaterali. Distinguere risultati verificati, attesi e scelte progettuali.

## Invarianti delle masse Enhanced

Preservare la geometria tridimensionale indipendente dalla camera, variabilità reale dei lobi, prevalenza degli ovali, raccordi controllati e legame ai terminali originali. Non inventare una fusione fisica o riempire arbitrariamente spazi vuoti. Le ramificazioni supplementari sperimentali R11–R15 sono state rimosse su richiesta esplicita: non reintrodurle. Microcontorno, `LeafEdge.Tufted`, ciuffi d'erba e scheletro originale non appartengono alla funzione rimossa.

`SvgExporter.ResolveLayout` è il calcolo comune di fit/fixed scale e denominatore minimo. `DxfExporter` codifica i gruppi 1 dopo SingleLine; l'header dichiara ANSI_1252, output ASCII. Conservare output e geometria delle altre famiglie.

## Percorso sperimentale Enhanced

`tools/LegacyBenchmark` è un eseguibile di misura isolato dalla soluzione; usa parser CLI e API produttive. Nessuna dipendenza runtime inversa. [Contratto sperimentale](PIANO_LEGACY_ENHANCED.md). Il riferimento di parità Windows non può essere acquisito in LE08; confronto storico con R1 esclusivamente negli archivi LE08. LE09 modifica le famiglie Enhanced; LE10 modifica raggi e centri dopo il fit originale e prima della forma analitica, senza fusione tra masse. Handoff R1 conserva integralmente il motore LE10; LE11C2 ritira la sola gerarchia dopo l’ablation, ripristinando il percorso dei centri e raggi pre-gerarchia. Il lettore dei salvataggi storici converte l'identificatore ritirato in Legacy in memoria, con avviso, senza scrivere. Se la cronologia ne contiene, l'app sospende il salvataggio automatico fino a cancellazione esplicita dopo backup.

I laboratori LE11D1–D4 sono progetti console separati. D4 linka il campo e il proiettore D3 e legge mediante reflection uno snapshot dei dati Core esistenti, solo in diagnostica; nessun accesso inverso da Core, nessuna nuova API o dipendenza runtime. Le trasformazioni sono indipendenti dalla camera; non promuovere la composizione painter diagnostica a renderer.

LE11G non introduce componenti runtime. Il piano [LE11G_CONSOLIDAMENTO](LE11G_CONSOLIDAMENTO.md) separa il futuro contratto volume, proiezione/front hit, visibilità, segno e integrazione; i confini sono proposte da validare. Non portare reflection, painter per centri o campionamento diagnostico indiscriminato nella produzione.
