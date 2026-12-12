# R26 — Ricerca comparativa per lo sketch architettonico vettoriale

Data: 10 dicembre 2026. Perimetro: otto riferimenti richiesti dall'utente, più una fonte pertinente alla profondità locale. Analisi di trasferibilità, non replica integrale dei progetti. Nessun codice o asset di terzi incorporato in questa release. Le licenze vanno verificate prima di ogni eventuale riuso. Le idee proposte per ProceduralFlora sono ipotesi progettuali, non risultati sperimentali.

## Registro fonti

| ID | Fonte | Consultazione e contributo | Decisione |
|---|---|---|---|
| F01 | [STANDARD Treedraw](https://standard.paris/en/projects/visualisation/treedraw/) | Pagina: colonizzazione, spessori, chiome, linee nascoste | Riferimento diretto; conservare sintesi e output vettoriale |
| F02 | [TD-Grafik, talk 2003](http://www.td-grafik.de/artic/talk20030122/overview.html) | Non recuperata; nessun contenuto attribuito | Aperta, non sostituita da altre fonti |
| F03 | [Hoetzlein 2022, ACM](https://dl.acm.org/doi/fullHtml/10.1145/3555858.3564251), [copia workshop](https://pcgworkshop.com/archive/hoetzlein2022aprocedural.pdf) | Paper, §2.2 e fig. 3–4 verificati anche visivamente; aggiornamenti di orientamento della gemma, parametri per ordine | Priorità utente: prototipo di curve 3D, non porting del generatore |
| F04 | [narf — Procedural graphics](https://narf.pl/posts/procedural-trees) | Articolo: crescita planare vincolata, modello/renderer, test e intermedi | Priorità utente: strumenti diagnostici, non estetica circuitale |
| F05 | [proctree.js](https://github.com/supereggbert/proctree.js/) | Repository e sorgente: rami ricorsivi, anelli di connessione, geometria legno/fogliame | Priorità utente: raccordi ramo/genitore, non dipendenza JS o mesh completa |
| F06 | [The Algorithmic Beauty of Plants](https://algorithmicbotany.org/papers/#abop) | Indice ufficiale e capitolo 2; studio mirato cap. 1–2 e 3–6 in R30/R31, non lettura integrale | Priorità utente: studio sistematico, non semplice adozione L-system |
| F07 | [TreeSketchNet](https://arxiv.org/html/2207.12297v2) | Paper HTML: inferenza dei parametri da schizzi, produzione dei dati sintetici | Metodologia di confronto morfologico; ML non previsto |
| F08 | [pagyew/trees](https://github.com/pagyew/trees) | Repository dimostrativo di grammatiche e interpretazione grafica | Utile come riferimento didattico, nessuna dipendenza TS |
| F09 | [Deussen e Strothotte, 2000](https://graphics.uni-konstanz.de/publikationen/Deussen2000ComputergeneratedPen/index.html) | Pagina istituzionale/abstract: primitive astratte e discontinuità di profondità per selezione dei contorni | Studio successivo di visibilità locale, non riprodurre algoritmo ibrido come requisito |

## F03 — traiettoria dei rami

Il §2.2 distingue una componente dominante per archi successivi, cambi angolari a intervalli discreti e una componente sinusoidale. Le rotazioni sono composte nell'evoluzione dell'orientamento, quindi non sono semplicemente tre traslazioni additive nel piano dello schermo. La traiettoria è prodotta durante la crescita; nodi, internodi e gerarchia hanno un ruolo esplicito. Proposta autonoma: prototipo C# con parametri per ordine, seed derivato e campionamento per lunghezza d'arco; iniziare da una catena isolata, poi valutare modifica vincolata dello scheletro esistente. Non deformare un SVG a posteriori.

## F04 — strumenti intermedi

Separare le evidenze dell'algoritmo dall'estetica. Proposta: esportare un manifesto diagnostico con identificatori stabili di elemento/catena/massa, mondo 3D e proiezioni, profondità ordinata, proxy dei caster, poligoni di occlusione, tratti pre/post composizione e tempi per fase. L'output normale non cambia. Per evitare costi permanenti, raccolta soltanto su richiesta. R26 mette a disposizione il confronto degli output finali; snapshot interni implementati in R27, vedere GEOMETRY_DIAGNOSTICS.md.

## F05 — raccordi

Il modello a mesh di proctree.js è utile come principio di continuità all'innesto, ma per il nostro output va studiato il raccordo vettoriale proiettato. In `ColonizationPlant.Emit`, le catene sono decimate e smussate con Chaikin, trasformate in tubi 2D; le giunzioni sono trattate nascondendo i tratti del figlio nel genitore e viceversa nella base del figlio. È quindi falso affermare che oggi non esista alcun trattamento dei giunti. Ipotesi da testare: raccordo locale con campioni coerenti in 3D, tangenti e raggi; preservare separazioni reali quando rami non connessi si incrociano. Evitare di unire tutti i poligoni proiettati indistintamente. Verificare anche la profondità e le fibre della corteccia, senza introdurre crepe o segmenti sotto il suolo.

## F06 — prima lettura del capitolo 2

[Copia ufficiale low quality](https://algorithmicbotany.org/papers/abop/abop-ch2.lowquality.pdf), 12 pagine PDF, pagine stampate 51–62. Consultati testo e figure di riferimento; la copia high quality non rispondeva. Il capitolo presenta diversi modelli di ramificazione e mostra come una grammatica parametrica possa descrivere forme arboree. Tre temi da approfondire sono dominanza di un asse principale, sostituzione dell'apice con assi laterali e modifica orientativa dovuta a tropismo. Figg. 2.6–2.9 e tabelle 2.1–2.3 costituiscono riferimenti per esperimenti controllati. È un quadro teorico, non un catalogo di specie biologicamente validate. L'equivalenza delle aree trasversali al nodo è già concettualmente vicina al pipe model; confrontare l'implementazione prima di modificare spessori. Non riprodurre tabelle o codice del libro nel repository senza necessità e verifica dei diritti.

Studio mirato già svolto in ABOP_TREE_ARCHITECTURE.md e ABOP_ORGAN_DEVELOPMENT.md: cap. 1–6 nelle sezioni pertinenti. Lettura integrale e cap. 7–8 restano aperti. Per ogni capitolo registrare pagine lette, concetto, sorgente attuale, lacuna, proposta C#, test, limiti, decisione. Non dichiarare concluso lo studio del libro.

## F09 — visibilità

La fonte tratta la selezione delle primitive di disegno in funzione delle discontinuità di profondità. Il renderer originale usa una chiave per DepthItem; R32 introduce profili locali per masse e pennacchi, con fallback scalare per legno e altri organi. Vedere LOCAL_SURFACE_DEPTH.md. Il tono della luce è un problema separato. R32 ha implementato profili parabolici e partizione analitica dei segmenti; R35–R37 estendono questa ricerca al legno, ai fill e al microdettaglio. Valutare errori dei proxy, tolleranze, costo e stabilità alla rotazione. Conservare output analitico vettoriale; eventuale buffer di diagnostica non è output finale né nuovo requisito di rasterizzazione.

## Conclusione

Quattro direttrici selezionate esplicitamente dall'utente: F03, F04, F05, F06. Avviare diagnosi prima dei cambi morfologici, per poter attribuire le differenze a una singola fase. Altri riferimenti restano utili, ma non devono dilatare il progetto. Vedere ROADMAP.md e i contratti correnti.
