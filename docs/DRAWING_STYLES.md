# Stili grafici architettonici — contratto corrente

Analisi qualitativa delle cinque tavole fornite dall'utente, nell'ordine di invio. I nomi inglesi sono classificazioni progettuali proposte, non denominazioni universali. I riferimenti visivi hanno motivato gli stili implementati R19–R25.

| Tavola | Evidenza visiva | Requisito candidato |
|---|---|---|
| 1 | Prospetti a grandi superfici spezzate, tratteggi paralleli e incrociati, tronchi semplici | Faceted Sketch: grandi regioni, angoli locali, tre livelli tonali |
| 2 | Masse sovrapposte, bordi dentellati, direzioni di tratteggio diverse, legno molto scuro | Architectural Engraving: densità per regione, contrasto controllato e ombre di contatto |
| 3 | Matrice 5×5 di simboli in pianta, contorni radiali, scheletri, texture e fronde | Plan Symbols: contorno, scheletro, texture o organi secondo famiglia |
| 4 | Poche chiome ondulate, ramificazione leggibile, segni interni radi, assenza di tratteggio | Architectural Outline: sintesi di forma e legno, non semplice rimozione dell'ombreggiatura |
| 5 | Chiome organiche prevalentemente bianche, tratteggio selettivo nelle zone di contatto, arbusti | Organic Sketch: ombre localizzate, spazio negativo, segni leggeri |

## Contratti candidati

- Separare morfologia, rappresentazione e destinazione di export. Conservare generazione e seed, silhouette e dimensioni fisiche; la sintesi grafica può semplificare il contorno, non cambiare arbitrariamente le proporzioni. Botanical Detailed rimane default.
- Introdurre gerarchia di pesi (silhouette > divisioni interne > tratteggio/texture); i BoundaryRole esistenti sono un punto di partenza. Definire pesi in mm per SVG, coerenti in preview e PNG; DXF per layer.
- Aggregare masse significative prima della classificazione dei contorni, con occlusione coerente; non usare un semplice filtro delle linee già renderizzate. Conservare il legno strutturale visibile e le cavità significative.
- Tratteggio locale deterministico per regione, non angolo casuale per singola riga; bianco nelle zone illuminate, tratteggio semplice in penombra, incrociato nelle zone scure. Ombre solide neutre dietro ai tratti quando richieste.
- Stili planimetrici indipendenti dal prospetto, sempre ancorati alla proiezione reale; niente circonferenze arbitrarie che sostituiscano le dimensioni della chioma.
- Differenziare astrazione da densità di dettaglio: evitare di applicare un unico modello di chioma a tutte le famiglie. Rosette, palme, felci e conifere richiedono organi riconoscibili.

## Accettazione

Confrontare lo stesso seed, variante, dimensioni e camera, a parità di scala di stampa, con default e nuovi stili; galleria per forme e famiglie, controllo silhouette/occlusioni, linework count e valutazione visiva dell'utente. Il rendering semplificato non deve modificare preset, storia o export quando lo stile resta Botanical Detailed. I pesi, numero di masse, soglie e algoritmi di aggregazione restano da definire con prototipi visivi, non dedotti quantitativamente dalle tavole.

Sequenza implementata R19–R25; gate R32 confermato, confronto estetico ancora aperto. Le tavole sono riferimenti di studio, non asset da copiare o distribuire.

## R19 — Contratto di profondità e dettaglio (approccio incrementale)

L'utente ha esplicitato che la profondità delle masse, le ombre e le sovrapposizioni sono determinanti per la tridimensionalità, insieme a dettaglio fine e bordo. La sintesi non deve appiattire la chioma né trasformare tutte le masse in regioni di un unico piano.

**Coordinate e responsabilità:** `Camera.Depth(p) = p·Toward` (unità mondo, maggiore = più vicino) determina l'ordine visivo dei `DepthItem`; `FoliageOutlines.Resolve` distingue esterno, bordo interno e parti nascoste per un elemento; `Drawing.Compose` opera back-to-front, incluse occlusioni fra elementi. `ShadowCasters` valuta l'ordine lungo la direzione verso la luce, non lungo la camera; i caster sferici/capsulari e la trasmittanza sono approssimazioni. I campioni di superficie delle masse nelle latifoglie usano normale, punto 3D, ombra e altri termini tonali. Il dettaglio fine resta un segnale di scala e orientamento: non eliminarlo automaticamente passando a uno stile architettonico. Rappresentare vuoti, profili irregolari, rami strutturali e bordi di sovrapposizione secondo la geometria.

**Implementato in R19:** `DrawingStyle.BotanicalDetailed` e `DepthStudy`; il primo lascia risposta tonale e categorie originali. Nel secondo `ShadowStrength(s) = s + 0.6*s*(1-s)`, s in [0,1], incremento massimo 0.15 a s=0.5. Non inventa un'ombra quando s=0, non cambia l'ordine della luce. Non è un algoritmo fisico nuovo; può modificare i segni dipendenti dal tono. `StyleStroke` cambia soltanto la categoria di un bordo `Outline` con `BoundaryRole.Internal` dopo occlusioni e cleanup. Pesi SVG (mm) 0.35 esterno/struttura, 0.28 interno, 0.25 dettaglio, 0.22 hatch; preview (DIP nominali) 1.15, 0.92, 0.85, 0.66. DXF layer interno separato quando usato; penna uniforme Plotter prevale. I bordi non classificati restano Outline. Nessun raggruppamento di masse in questo incremento. Le altre famiglie sfruttano solo i meccanismi effettivamente disponibili nei propri emettitori. I colori delle ombre solide e del Modulor sono invariati.

**Limiti osservati nel codice:** la chiave di profondità è per item, non per pixel/punto di superficie; in `ColonizationPlant.EmitMasses` è `ctx.Depth(c3) + r * 0.55`. Due volumi che si interpenetrano possono avere ordine locale diverso. Il caster index approssima gli ingombri e può escludere volumi troppo grandi (AUDIT.md). La risposta tonale non equivale a ombra di contatto geometrica o ambient occlusion. `ContinuousSilhouette` è la modalità che classifica i bordi delle masse; ClosedOutlines e ArtisticLostEdges non acquisiscono automaticamente lo stesso metadato. La classificazione per elemento non garantisce unione di tutte le chiome fra elementi diversi. Non introdurre falsi contorni o ombre basati unicamente sull'ordinata 2D o sulla profondità media.

**Criteri di revisione:** confrontare a parità di seed/camera/scala; aggregazione, ombre di contatto, tratteggio locale e stili planimetrici sono già implementati con i limiti sotto descritti. Testare cambi di azimuth e luce separatamente, proiezioni sovrapposte, variazioni del dettaglio senza perdita della silhouette, coerenza di stampa. Non definire soglie di aggregazione definitive prima del confronto visivo.


## R20 — Architectural Outline: sintesi spaziale conservativa

Confronto estetico ancora aperto. Il nuovo stile ha valore enum 2 e non altera il default. Per le masse organiche di latifoglie e arbusti il proxy è `(centro mondo, raggio caratteristico)`, con raggio `m.Radius * bloom * gs * m.Form.ShadowScale`. Il raggio è una stima sferica basata sulla media geometrica delle semiaxis, non un test di intersezione dei solidi lobati. Due masse sono compatibili se `min(r1,r2) >= 0.45 * max(r1,r2)` e `distance(c1,c2) <= 0.82 * (r1+r2)`. Raggruppamento greedy complete-link in ordine di emissione: ogni membro deve essere compatibile con tutti gli altri; niente concatenazioni transitive, niente media delle profondità. Membership indipendente dalla camera per le masse organiche, a parità di crescita e stagione. Non è un clustering ottimale né usa ancora la topologia dei rami.

La classificazione esatta degli intervalli resta invariata: un intervallo nascosto non viene emesso; un bordo esterno è sempre conservato; un bordo interno viene omesso solo se la massa posteriore immediatamente visibile appartiene allo stesso gruppo. I poligoni di occlusione originali continuano a nascondere legno, texture e altri tratti. Le aperture e i vuoti non vengono colmati da un hull. Non è una fusione fisica dei volumi: resta il limite della chiave di profondità singola per massa. Gli altri generatori conservano gli organi e non sono raggruppati.

Policy Outline, applicata una sola volta per vista: `Shading=false`, `Shadows=false`, `ShadowFills=false`, `OutlineStyle=ContinuousSilhouette`, `LostEdges=0`, `HatchSpacing=1.1` prima della scala scena e `TextureDensity=requested * 0.45`. Le opzioni memorizzate non cambiano. Le linee strutturali (incluse quelle di alcune palme categorizzate Hatch) rimangono; non si applica un filtro globale per categoria Hatch. Il selettore di luce può ancora modificare i segni orientati. Ground, dimensioni e Modulor indipendenti. La penna interna è quella R19. La policy grafica prevale sulle opzioni tonali dei profili di export; il Plotter mantiene penna uniforme ed esclusione Modulor, CAD mantiene la geometria in metri, ma con contorni continui di questo stile. Soglie e densità sono scelte sperimentali da verificare visivamente, non misurate dalle immagini di riferimento.

R21 riutilizza il raggruppamento per Organic Sketch, separando ombre, dettaglio e contatti. Non simulare le ombre con la distanza dalla camera.


## R21 — Organic Sketch: contatto spaziale e spazio negativo

Enum 3. Riusa la sintesi complete-link R20, silhouette continua, penna interna R19; texture al 75% della richiesta, senza modificare i controlli memorizzati. Shading, Shadows, ShadowFills e tipo di hatch rimangono controllabili. Nelle latifoglie/arbusti e LayeredConifer il tono preliminare usa `0.65*(1-diffuse) + 0.48*shadow + 0.35*contact`, limitato a [0,1]. Non usa una penalizzazione per profondità camera o altezza nella chioma. Gli altri emettitori conservano i loro modelli tonali e ricevono il rimappaggio selettivo quando usano Shading.Hatch. Gli organi individuali non vengono aggregati. Il contatto è un proxy geometrico, non ambient occlusion fisicamente esatta: distanza 3D dal segmento asse del caster, massimo dei contributi densità * smoothstep, pieno fino a raggio R e nullo oltre 1.25 R; esclusione owner. L'indice light-space è espanso in OrganicSketch; caster oltre il limite di 4000 celle vengono interrogati separatamente in questa modalità. La distanza è calcolata nelle tre coordinate ortonormali, non soltanto nella proiezione. Ombre direzionali continuano a usare l'ordine lungo la luce. Per Shading.Hatch, tone <= 0.35 diventa zero, poi smoothstep fino a 1; spacing nominale x1.15; vale anche per le regioni di fill. Non modifica gli algoritmi di ground-shadow. Coefficienti sperimentali, da validare visivamente e misurare. Restano profondità unica per item, proxy sferici/capsulari, normali approssimate e limitazioni del modello di crescita; nessuna affermazione di ray tracing.

Agavi: correzione morfologica indipendente dallo stile; tutte le lamine partono dalla stessa base locale Y=0, punte seed-preserving, campioni sotto terra limitati a zero. La geometria R20/R21 differisce intenzionalmente solo per le agavi; i rimanenti generatori conservano la costruzione, con cambi di rappresentazione esclusivamente nello stile OrganicSketch.


## R22 — Architectural Engraving: orientamento locale

Enum 4. Conserva masse individuali (nessun complete-link), silhouette continua, gerarchia R19 e il 100% del parametro texture richiesto. Forza HatchStyle.Engraving e LostEdges=0 nelle opzioni effettive, senza mutare il preset. Shading, Shadows e ShadowFills rimangono controllabili. Il selettore del tipo di hatch è disabilitato nello stile; quello del bordo è disabilitato negli stili architettonici che lo impongono.

Per le regioni trattate da Shading.Hatch l'asse viene ricavato dalla direzione proiettata del legno o del pennacchio, se disponibile; altrimenti da una PCA del contorno proiettato con momenti integrati lungo gli spigoli, pesati per lunghezza. Quando il rapporto fra differenza degli autovalori e traccia è <= 0.12 si usa HatchAngle: evita orientamento arbitrario nelle forme quasi isotrope. Nessuna variazione casuale fra righe. Le facce delle rocce e il core interno della chioma conservano i loro algoritmi dedicati.

Quattro layer nominali: 0.28 a 0°, 0.52 a 0° con fase 0.5, 0.74 a 65°, 0.92 a 65° con fase 0.5. Passo 2s per layer, s nominale dopo scala e fattore della superficie. Hatching.Tone mantiene l'oscillazione di soglia ±0.045. Latifoglie/arbusti e LayeredConifer: tono clamp(0.78*(1-L)+0.48*S+0.35*C,0,1). Usa contatto R21 senza termine di distanza dalla camera; altri emettitori conservano i modelli tonali locali. Fill grigi neutri R16, sotto i tratti.

Limiti: non è un campo tangente continuo 3D; una direzione per regione, con fallback nelle regioni isotrope, proxy di contatto, profondità unica per item nel painter originale (R32 offre il modo locale opzionale). I segni di dettaglio dipendenti dal tono possono cambiare; la morfologia generata e gli occluder non sono sostituiti. Nessun benchmark o collaudo estetico eseguito.

## R23 — Faceted Sketch: superficie grafica e contorno organico

Enum 5. Stessa policy dell'incisione R22, nessuna aggregazione dei volumi. La suddivisione è nella proiezione della singola massa o pennacchio, non una nuova mesh 3D. Si costruiscono fino a cinque siti interni da uno schema asimmetrico nel frame dell'asse principale o strutturale; distanza minima fra siti = s (passo hatch). Se il lato minore del bounding box è <5s o i siti validi sono meno di tre, si conserva il tratteggio R22.

Ogni cella di supporto è l'intersezione del bounding box con i semipiani più vicini al suo sito (Voronoi). Il tono è campionato al sito dal modello R22 (normale, ombra direzionale, contatto 3D); l'angolo varia moderatamente rispetto all'asse della massa. Le soglie 0.32/0.57/0.79 attivano rispettivamente righe con passo 2s, intercalate e incrociate a 65 gradi. Le separazioni sono tracciate una volta soltanto per coppia adiacente con differenza di tono >=0.14 e lunghezza visibile >=1.4s. Il clipping avviene sul poligono organico originale, non sul solo box: mantiene le concavità. Le linee appartengono al DepthItem originale e sono successivamente occluse come tutti i dettagli.

Texture richiesta 100%, silhouette continua e nessuna modifica alle geometrie/occluder. I fill grigi opzionali mantengono il campo tonale continuo R22, sotto le righe. Legno, organi singoli e piccole regioni trattate da Shading.Hatch usano incisione R22; rocce e core della chioma conservano i propri algoritmi. Con Shading disattivato non vengono disegnate facce.

Limiti: campionamento singolo per faccia; facce proiettate dipendenti dalla vista, non superfici planari fisiche; proxy di contatto invariati, profondità media per massa nel painter originale; R32 offre il modo locale opzionale. Coefficienti, numero siti e soglie sperimentali, da valutare esteticamente. Nessun nuovo generatore né campo JSON; enum preesistenti invariati.

## R24 — Plan Symbols

Nuovo enum PlanStyle indipendente da DrawingStyle, default Inherit (compatibilità con i file v1 e rendering precedente). Cinque convenzioni: CrownOutline, CrownAndBranches, BranchSkeleton, Stippled, BotanicalTexture. Si applicano soltanto a Plan e al pannello Plan di Sheet. Le convenzioni indipendenti usano la geometria botanica con contorni continui, senza ombre direzionali, riempimenti tonali o hatch di volume. Il dettaglio botanico degli organi individuali resta disponibile.

ColonizationPlant e LayeredConifer: il contorno è quello proiettato e classificato dalla pipeline esistente, senza hull o cerchi sostitutivi. Restano le linee lignee esposte. Si omettono le separazioni interne fra masse; BotanicalTexture conserva i segni Detail alla densità richiesta. Stippled usa una griglia sfalsata deterministica per poligono fogliare, massimo 16×16 siti, passo nominale 1.7p/sqrt(density), tratto 0.18p, clipping esatto; zero texture elimina i segni. Il compositing mantiene gli occluder e la profondità di ogni massa.

CrownAndBranches e BranchSkeleton usano gli assi reali proiettati: chain con raggio massimo >= max(0.10, 0.12*rmax) e fronte di crescita effettivo per ColonizationPlant; spine dei pad di LayeredConifer con crescita uniforme. Sono sovrapposizioni diagrammatiche, intenzionalmente visibili anche attraverso la chioma. BranchSkeleton omette gli item della pianta supportata quando gli assi sono disponibili; non si inventano rami per palme, felci, agavi, rocce e altri organi. Questi mantengono gli organi proiettati senza shading, con dettaglio alla densità richiesta. Il centro dei woody symbol è la posizione di impianto a terra, non il centro geometrico della chioma. Le quote misurano la geometria vegetale originale prima della rimozione degli item scheletrici.

Limiti: la silhouette classificata è per elemento, non l'unione geometrica fra tutte le piante della scena; gli assi schematici in composizione non vengono occultati dalle altre chiome. Il puntinato è una convenzione a brevi tratti, non raster; soglie e densità sono sperimentali. Nessun nuovo generatore. Le convenzioni indipendenti mantengono il painter globale anche in R32.

## R25 — Manual Level of Detail

Il LOD è una policy indipendente da DrawingStyle e PlanStyle. Si applica dopo compositing, clipping, pulizia e annotazioni; non genera geometria nuova, non cambia i vertici, non ricalcola profondità/illuminazione e non rende visibili tratti nascosti. I livelli intermedi preservano tutte le classi di bordo e mantengono le ombre solide richieste; il livello Symbolic sopprime i bordi interni classificati, le linee tonali, i dettagli e le ombre proiettate, ma mantiene i contorni strutturali non classificati, quote, terreno e figura di scala. Le rappresentazioni esplicite dei rami in pianta e il marker del centro restano protette. Se la riduzione eliminasse tutti i tratti si conservano i tratti originali.

| LOD | Nome | Quota nominale dettaglio | Quota nominale tratteggio |
|---|---|---:|---:|
| 0 | Symbolic | 0% | 0% |
| 1 | Architectural | 25% | 50% |
| 2 | Detailed | 50% | 75% |
| 3 | Illustrative | 100% | 100% |

Percentuali riferite ai tratti candidati per categoria (non lunghezza d'inchiostro, superficie o livello di dettaglio botanico). Maschere ordinali annidate su gruppi di quattro, senza casualità. Non è un algoritmo adattivo alla densità locale: verificare eventuali aliasing o perdita di piccoli segni semantici. Il riferimento geometrico della tavola viene conservato anche nelle viste composte; i profili di esportazione mantengono le proprie regole di impaginazione. Le scale 1:1000, 1:200, 1:100 e 1:50 sono indicazioni estetiche, non una selezione automatica: nessun collegamento al denominatore di stampa o zoom introdotto.

## Interazione con R32

LocalSurfaceDepth è opt-in; la precedenza locale vale per i profili supportati, non per il legno o per le foglie individuali. Il raggruppamento grafico R20/R21 è sospeso quando il compositore locale è attivo. Fill solidi effettivi e planimetrie indipendenti mantengono il painter globale. Vedere LOCAL_SURFACE_DEPTH.md. I livelli LOD restano applicati a valle. I tre approfondimenti futuri (legno, fill, dettaglio adattivo) sono in ROADMAP.md.

## LE06 — incisione delle masse Enhanced

Solo Legacy Enhanced con ArchitecturalEngraving e PlanStyle Inherit: tono `EngravingTone` calcolato sul fronte dei singoli ellissoidi fisici (massimo depth della radice anteriore), normale analitica affine, shadow/contact valutati nel punto 3D. Campione fringe senza intersezione: proiezione radiale a 98,5% dell’inviluppo fisico. Mantiene `Hatching.ToneField`, quattro livelli e clipping classico; angolo della massa `CoherentAngle` entro ±15° dalla direzione scena, non tangent field. Texture e archi mantengono le stesse regole e RNG, ma i tratti visibili possono cambiare per il nuovo tono. Nessuna modifica alle silhouette, alla classificazione o alla penna interna; altri stili e convenzioni planimetriche indipendenti invariati. Ombre proxy e occlusione scalare ancora approssimate.
