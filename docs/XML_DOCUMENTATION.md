# Standard XML dei sorgenti C#

Direttiva R06: documentare progressivamente i sorgenti con commenti XML `///`, da mantenere allineati al comportamento effettivo in ogni incremento. Lingua inglese, coerente con i commenti originali. La firma canonica è la dichiarazione C# (e l'identificatore del compilatore): non duplicarla manualmente in un commento destinato a diventare obsoleto.

```csharp
/// <summary>Extracts the portions of a polyline outside a polygon.</summary>
/// <param name="line">Polyline to clip.</param>
/// <param name="poly">Foreground occluder polygon.</param>
/// <returns>Visible outside runs; real gaps are never bridged.</returns>
public static List<List<Vec2>> Outside(IReadOnlyList<Vec2> line, Polygon poly)
```

Regole: `<summary>` descrive scopo e comportamento, non ripete semplicemente il nome del metodo; `<param>` per ogni parametro, con unità, sistema di coordinate, range, nullabilità e mutazioni ove pertinenti; `<returns>` per i risultati non void, compresi casi null/empty; `<typeparam>` per generici; `<remarks>` per algoritmo, precondizioni, determinismo, effetti collaterali, limiti non evidenti; `<exception>` soltanto per condizioni di eccezione documentate e reali; `<see>`/`<paramref>` per rimandi utili. Classi, enum, proprietà e campi significativi descrivono responsabilità e significato. Non aggiungere descrizioni inventate per completare contatori; non modificare l'algoritmo solo per documentarlo.

R06: prima tranche su 18 file Core e 3 App: fabbrica, rock, conifere, colonizzazione, forme organiche, geometria e clipping, drawing, camera, scene, seed, export e flussi principali della UI. Le API non trattate, tipi di configurazione non ancora completi, metodi privati rimanenti, CLI e test saranno documentati progressivamente nelle fasi successive. I commenti precedenti sono conservati e completati dove possibile. La verifica di ben-formazione XML è statica, non verifica binding del compilatore. Non si attiva ancora `GenerateDocumentationFile` come default: copertura incompleta e conseguenti CS1591; non si nascondono tali warning. La generazione di XML distributivo e una verifica completa dei contratti sono obiettivi successivi. La documentazione non sostituisce i test.

R07: documentati i contratti di cancellazione, ownership, snapshot e persistenza, i nuovi flussi MainViewModel, vettori, rumore Perlin, shadow casters, proprietà RenderOptions e infrastruttura MVVM. Restano API e metodi privati scoperti, CLI e test; mantenere lo standard negli incrementi successivi. La firma canonica resta il codice, non una seconda firma testuale.

R08: documentate le nuove API `LibraryPreset`, `PresetLibraryStore`, il coordinamento UI della libreria e gli handler dei file picker, oltre a `PalmSpec`, `GrassSpec`, relativi generatori, `PolyOps` e `Binomen`. Usato `<inheritdoc/>` dove il contratto della classe base è applicabile. Non ancora copertura totale e non ancora verifica compilatore o generazione XML distributiva.

R09: documentati `ExportProfile`, `ExportPlan`, `ExportProfiles`, opzioni SVG e relative unità/scala, gestione export del desktop, proprietà di scene/camera/poligoni e cache del painter, più i nuovi casi di test. Non attivata ancora la produzione XML distributiva; il binding da parte del compilatore resta da verificare.

R10: documentati `BotanicalPlant`, i costruttori e gli algoritmi di organi, campionamento delle superfici, ombre, i nuovi valori enum, le proprietà di visibilità desktop e i test R10. I limiti dei nuovi generatori sono espliciti. La copertura dell'intera soluzione e il binding del compilatore restano da completare; nessuna attivazione forzata della generazione XML distributiva.

R11: estesi i contratti dei serializer, della cronologia, dei vettori, delle estensioni geometriche, dei moltiplicatori di generazione, del campo tonale, degli stroke, degli handler UI e dei nuovi test. `tools/validate.ps1 -XmlDocumentation` esegue facoltativamente una rebuild con `GenerateDocumentationFile=true`, senza nascondere CS1591. Il binding e la copertura completa rimangono da validare; non confondere il numero di blocchi con la percentuale di API coperte.

R12: documentati i contratti di validazione dei percorsi e dello schema JSON condiviso, i comandi MVVM, gli eventi del canvas, l'avvio Avalonia, gli operatori vettoriali e i test preflight. La verifica del compilatore e la copertura integrale restano pendenti; mantenere i warning visibili.

R13: estesi i contratti privati delle palme, colonizzazione e indice spaziale, ombre, annotazioni, hatching, cancellazione e binding MVVM. Documentate precondizioni, ownership delle liste e unità. Nessuna modifica eseguibile; copertura e binding integrali ancora da verificare.

R14: documentati i record interni di masse, fronde, palchi, ombre, contorni, hull, catene e piccoli metodi geometrici; aggiunti contratti a proprietà esposte. Nessuna modifica eseguibile. Copertura totale e binding del compilatore ancora da verificare.

R15: acquisiti i commenti aggiunti dall’utente nella R14 corretta B, 1.172 blocchi XML sintatticamente ben formati (incremento +226). Build documentale R14 riuscita, ma diagnostiche non disponibili; nessuna dichiarazione di zero warning o copertura completa. R15 salva `build-xml.log` separato per individuare precisamente CS1591, errori di binding e altre diagnostiche.

R19: documentati `DrawingStyle`, `DrawingStyles`, nuova categoria `StrokeKind.InternalOutline`, opzione di rendering, selettore desktop e test. La curva tonale non è un modello fisico; conservare espliciti dominio, precondizioni e limiti. Verifica sintattica statica, binding compilatore pendente.

R20: contratti FoliageVolume (unità, proxy sferico, complete-link), opzione di stile e policy, registrazione dei proxy, UI e 12 nuovi test. Copertura non totale; compilazione XML pendente.

R21: documentati policy OrganicSketch, risposta tonale, query di contatto, flag di indice, ancoraggio delle lamine e 14 casi di regressione. Verifica sintattica statica; compilatore da eseguire.

R24: contratti XML per PlanStyle, PlanSymbols, assi strutturali, selettore UI e test. Controllo statico di ben-formazione; binding compilatore pendente.
