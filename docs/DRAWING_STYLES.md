# Studio degli stili grafici architettonici — R18

Analisi qualitativa delle cinque tavole fornite dall'utente, nell'ordine di invio. I nomi inglesi sono classificazioni progettuali proposte, non denominazioni universali. Nessun algoritmo di stile nuovo in R18.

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

Sequenza proposta: Outline, Organic Sketch, Engraving, Faceted, Plan Symbols, LOD. Prima validare R18. Le tavole sono riferimenti di studio, non asset da copiare o distribuire.

## R19 — Contratto di profondità e dettaglio (approccio incrementale)

L'utente ha esplicitato che la profondità delle masse, le ombre e le sovrapposizioni sono determinanti per la tridimensionalità, insieme a dettaglio fine e bordo. La sintesi non deve appiattire la chioma né trasformare tutte le masse in regioni di un unico piano.

**Coordinate e responsabilità:** `Camera.Depth(p) = p·Toward` (unità mondo, maggiore = più vicino) determina l'ordine visivo dei `DepthItem`; `FoliageOutlines.Resolve` distingue esterno, bordo interno e parti nascoste per un elemento; `Drawing.Compose` opera back-to-front, incluse occlusioni fra elementi. `ShadowCasters` valuta l'ordine lungo la direzione verso la luce, non lungo la camera; i caster sferici/capsulari e la trasmittanza sono approssimazioni. I campioni di superficie delle masse nelle latifoglie usano normale, punto 3D, ombra e altri termini tonali. Il dettaglio fine resta un segnale di scala e orientamento: non eliminarlo automaticamente passando a uno stile architettonico. Rappresentare vuoti, profili irregolari, rami strutturali e bordi di sovrapposizione secondo la geometria.

**Implementato in R19:** `DrawingStyle.BotanicalDetailed` e `DepthStudy`; il primo lascia risposta tonale e categorie originali. Nel secondo `ShadowStrength(s) = s + 0.6*s*(1-s)`, s in [0,1], incremento massimo 0.15 a s=0.5. Non inventa un'ombra quando s=0, non cambia l'ordine della luce. Non è un algoritmo fisico nuovo; può modificare i segni dipendenti dal tono. `StyleStroke` cambia soltanto la categoria di un bordo `Outline` con `BoundaryRole.Internal` dopo occlusioni e cleanup. Pesi SVG (mm) 0.35 esterno/struttura, 0.28 interno, 0.25 dettaglio, 0.22 hatch; preview (DIP nominali) 1.15, 0.92, 0.85, 0.66. DXF layer interno separato quando usato; penna uniforme Plotter prevale. I bordi non classificati restano Outline. Nessun raggruppamento di masse in questo incremento. Le altre famiglie sfruttano solo i meccanismi effettivamente disponibili nei propri emettitori. I colori delle ombre solide e del Modulor sono invariati.

**Limiti osservati nel codice:** la chiave di profondità è per item, non per pixel/punto di superficie; in `ColonizationPlant.EmitMasses` è `ctx.Depth(c3) + r * 0.55`. Due volumi che si interpenetrano possono avere ordine locale diverso. Il caster index approssima gli ingombri e può escludere volumi troppo grandi (G03). La risposta tonale non equivale a ombra di contatto geometrica o ambient occlusion. `ContinuousSilhouette` è la modalità che classifica i bordi delle masse; ClosedOutlines e ArtisticLostEdges non acquisiscono automaticamente lo stesso metadato. La classificazione per elemento non garantisce unione di tutte le chiome fra elementi diversi. Non introdurre falsi contorni o ombre basati unicamente sull'ordinata 2D o sulla profondità media.

**Successivi passi proposti:** prima gate R19 e confronto a parità di seed/camera/scala; poi prototipo di aggregazione 3D con profondità e appartenenza ai rami, conservando cavità e silhouette; valutare ombre di contatto localizzate in world space, gradazione e dettagli orientati, e solo in seguito tratteggio locale e stili planimetrici. Testare cambi di azimuth e luce separatamente, proiezioni sovrapposte, variazioni del dettaglio senza perdita della silhouette, coerenza di stampa. Non definire soglie di aggregazione definitive prima del confronto visivo.


## R20 — Architectural Outline: sintesi spaziale conservativa

R19: test superati secondo utente, confronto estetico ancora aperto. Il nuovo stile ha valore enum 2 e non altera il default. Per le masse organiche di latifoglie e arbusti il proxy è `(centro mondo, raggio caratteristico)`, con raggio `m.Radius * bloom * gs * m.Form.ShadowScale`. Il raggio è una stima sferica basata sulla media geometrica delle semiaxis, non un test di intersezione dei solidi lobati. Due masse sono compatibili se `min(r1,r2) >= 0.45 * max(r1,r2)` e `distance(c1,c2) <= 0.82 * (r1+r2)`. Raggruppamento greedy complete-link in ordine di emissione: ogni membro deve essere compatibile con tutti gli altri; niente concatenazioni transitive, niente media delle profondità. Membership indipendente dalla camera per le masse organiche, a parità di crescita e stagione. Non è un clustering ottimale né usa ancora la topologia dei rami.

La classificazione esatta degli intervalli resta invariata: un intervallo nascosto non viene emesso; un bordo esterno è sempre conservato; un bordo interno viene omesso solo se la massa posteriore immediatamente visibile appartiene allo stesso gruppo. I poligoni di occlusione originali continuano a nascondere legno, texture e altri tratti. Le aperture e i vuoti non vengono colmati da un hull. Non è una fusione fisica dei volumi: resta il limite della chiave di profondità singola per massa. Gli altri generatori conservano gli organi e non sono raggruppati.

Policy Outline, applicata una sola volta per vista: `Shading=false`, `Shadows=false`, `ShadowFills=false`, `OutlineStyle=ContinuousSilhouette`, `LostEdges=0`, `HatchSpacing=1.1` prima della scala scena e `TextureDensity=requested * 0.45`. Le opzioni memorizzate non cambiano. Le linee strutturali (incluse quelle di alcune palme categorizzate Hatch) rimangono; non si applica un filtro globale per categoria Hatch. Il selettore di luce può ancora modificare i segni orientati. Ground, dimensioni e Modulor indipendenti. La penna interna è quella R19. La policy grafica prevale sulle opzioni tonali dei profili di export; il Plotter mantiene penna uniforme ed esclusione Modulor, CAD mantiene la geometria in metri, ma con contorni continui di questo stile. Soglie e densità sono scelte sperimentali da verificare visivamente, non misurate dalle immagini di riferimento.

R21 riutilizzerà il concetto di raggruppamento per Organic Sketch, verificando separatamente ombre effettive nello spazio della luce, dettaglio fine, spazio negativo e contatti. Non simulare le ombre con la distanza dalla camera.
