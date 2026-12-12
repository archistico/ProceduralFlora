# R34–R34B — Leaf Morphology: tassonomia, prototipo e piano

**Stato:** priorità esplicita dell’utente, 10/12/2026. R34 implementa la lamina semplice; R34A implementa prototipi isolati di forme non monotone, sezioni circolari, strutture composte e disposizioni. R34B rappresenta i casi residui con modelli isolati e wireframe espliciti; restano da validare le geometrie e da risolvere i limiti indicati sotto. Questo è il contratto di studio da mantenere aggiornato.

## Fonte primaria e perimetro

University of Florida, UF/IFAS Center for Aquatic and Invasive Plants, *Illustrated Plant Structures*, © 2012, 12 pagine. [PDF indicato dall’utente](https://www.pollinator.org/pollinator.org/assets/generalFiles/IllustratedPlantStructures.pdf). Consultazione 10/12/2026: testo e tavole visuali pp. 5–9 (numerazione stampata), riaperte e verificate in R34. Le pp. 1–3 sono riepiloghi; p. 4 portamento, pp. 10–12 radici, fusti e fiori. Il PDF è una tassonomia illustrata, non un algoritmo generativo. Non incorporiamo le tavole originali nel prodotto.

| Pagine | Tema | Perimetro dello studio |
|---|---|---|
| 5 | Leaf Shapes / Leaf Margins | 16 forme complessive e 13 tipi di margine illustrati; la tavola estesa include pinnatifid e palmatifid oltre al riepilogo. |
| 6 | Leaf Tips | 9 tipi di apice. |
| 7 | Leaf Attachments / Leaf Bases | 5 tipi di attacco e 12 tipi di base; separare geometria e posizione dell’attacco. |
| 8 | Leaf Arrangements | Disposizioni opposte, alterne, spirali, verticillate e rosette; la tavola mostra anche la foglia palmata composta. |
| 9 | Compound Leaves | 6 esempi di foglie composte, inclusi schemi pennati, bipennati e palmati/digitati; chiarire le sovrapposizioni terminologiche, non assumere classi mutuamente esclusive. |

## Proposta tecnica (non presente nel PDF)

1. Inventario illustrato con terminologia italiana/inglese, riferimenti di pagina, schemi vettoriali originali e casi limite. Distinguere forme planari da terete (sezione sostanzialmente cilindrica), margini geometrici da revolute (ripiegamento), lobi della stessa lamina da foglioline separate.
2. Audit di `Elements/BotanicalPlant.cs`, `Elements/Palm.cs`, `Elements/OrganDevelopment.cs`, `Elements/OrganicFoliageForm.cs`, `Rendering/FoliageOutlines.cs` e degli altri generatori coinvolti. Verificare effettivo riuso delle primitive e contratti di proiezione, sviluppo, seed e occlusione. Nessuna affermazione di equivalenza prima dell’audit.
3. Contratto sperimentale di lamina parametrica: asse/nervatura, profilo larghezza, apice, base, margine, asimmetria, curvatura/torsione, attacco, venature e struttura composta. Non assumere indipendenza botanica di tutti i parametri: definire combinazioni valide. Valutare profili distinti per morfologie non rappresentabili da una semplice funzione di larghezza.
4. Galleria isolata, deterministica e vettoriale (contorni, nervature, tre viste, più stadi di sviluppo). Verificare attacco, contorno semplice dove richiesto, finite coordinate, clipping, scala, crescita adulta, LOD, determinismo, SVG/DXF e limiti di costo. Soltanto dopo il confronto scegliere eventuali integrazioni nei generatori esistenti, preservando i default fino ad approvazione.
5. Applicazione architettonica multi-scala: sagoma dell’organo per agavi/felci/palme/erbacee; segni rappresentativi nelle zone visibili delle chiome arboree; silhouette macro/meso/micro coerente con struttura e dimensione fogliare. Non disegnare automaticamente ogni foglia dell’intero albero. Non confondere orientamento della luce con profondità camera; valutare compatibilità con i limiti R32, incluso fallback fill.

## Criterio di uscita dello studio

Tassonomia verificata sulle tavole, confronto con il codice, decisione motivata su un primo sottoinsieme, piano di test e confronto grafico. Non promettere simulazione botanica completa, implementazione di tutte le combinazioni o nuove specie. Il repertorio prototipale R34–R34B è da collaudare prima dell’integrazione. Il collegamento con il microcontorno e il dettaglio adattivo è registrato in ROADMAP.md (R37); R35 e R36 restano fasi autonome.

## Invarianti da mantenere durante lo sviluppo

La forma delle foglie deve essere un modello riutilizzabile, non una raccolta di sagome SVG fisse. Distinguere parametri della lamina, denti/lobi del margine, apice, base, attacco, picciolo, nervatura principale e secondarie, asimmetria, curvatura e torsione. Comporre foglioline con rachide e attacchi veri; distinguere semplice, pennata, bipennata e palmata senza confondere lobi e organi separati. Prevedere nomenclatura italiana/inglese e confronti vettoriali a più scale e stadi R31. Conservare i contorni fini e le cavità delle masse, non replicare una singola irregolarità per tutte le specie. La forma fogliare alimenterà il futuro dettaglio macro/meso/micro; privilegiare segni visibili ed evitare l'esplosione del numero di primitive. Le tavole della fonte sono riferimento, non asset del prodotto.

## Inventario operativo R34 (termini UF/IFAS, equivalenti italiani orientativi)

La fonte distingue categorie descrittive, non parametri necessariamente indipendenti. Le forme e le modifiche locali implementate sono nostre approssimazioni geometriche, non copie delle tavole o classificatori botanici.

| Caratteristica | R34 — supportata | R34A / approfondimenti |
|---|---|---|
| Lamina p. 5 | subulate/subulata; linear/lineare; lanceolate/lanceolata; oblanceolate/oblanceolata; elliptic/ellittica; oblong/oblunga; spatulate/spatolata; ovate/ovata; obovate/obovata; rhomboid/romboidale; deltoid/deltoide; orbicular/orbicolare | R34A: terete/cilindrica, hastate/astata, sagittate/sagittata, reniform/reniforme |
| Margini p. 5 | entire/intero, dentate/dentato, denticulate/denticolato, serrate/seghettato, serrulate/finemente seghettato, crenate/crenato, sinuate/sinuato, lobed/lobato, undulate/ondulato (planare) | lacerate/lacerato, pinnatifid/pennatifido, palmatifid/palmatifido, revolute/revoluto (richiede sezione) |
| Apice p. 6 | acuminate/acuminato, acute/acuto, rounded/arrotondato, obtuse/ottuso, truncate/troncato; Natural conserva il profilo | obcordate/obcordato, cuspidate/cuspidato, mucronate/mucronato, emarginate/emarginato |
| Base p. 7 | cuneate/cuneata, acute/acuta, rounded/arrotondata, truncate/troncata, attenuate/attenuata; Natural conserva il profilo | R34A: cordate, hastate, sagittate, peltate come modelli separati; residui: oblique, stem-clasping, perfoliate. Asymmetry non equivale a base obliqua |
| Attacco p. 7 | petiolate/picciolato, sessile/sessile (Petiole=0) | R34A: peltate/peltato; residui: clasping/amplessicaule, sheath/guainante |
| Disposizione p. 8 | nessuna nuova disposizione R34; R31 resta invariata | R34A: opposite/opposta, alternate/alterna, alternate spiral/alterna spiralata, whorled/verticillata, rosette/rosetta. Palmate nella tavola è un esempio composto |
| Composte p. 9 | nessuna nuova struttura composta R34 | R34A: trifoliate/trifogliata, even pinnate/paripennata, odd pinnate/imparipennata, bipinnate/bipennata, digitate/digitata, palmate/palmata: distinguere topologia e forma delle foglioline |

## Audit del codice e contratto R34

- `BotanicalPlant.AddBlade`: profilo seno elevato a potenza, 14 intervalli, lamina sostanzialmente planare, nervatura e coppie di secondarie, crescita R31 e proiezione/clip per organo. R34 non lo sostituisce; futura integrazione richiede confronto a parità di attacco, geometria adulta e ombre.
- `Palm`: fronde con rachide e record Base/Tip/Side per fogliolina, proiezione aggregata dei profili a dente, ventagli separati. R34 non sostituisce il rachide; verificare costo e coerenza con le silhouette delle fronde.
- `OrganDevelopment.Maturity` e `BladePoint`: età locale R31 e crescita globale. R34 riceve direttamente la maturità locale, senza moltiplicare nuovamente per il fattore globale. Integrazione futura: una sola politica di scala e stessi punti per ombre.
- `OrganicFoliageForm.Outline`: inviluppo radiale positivo, frangia, rilievi e rumore coerente; non è una geometria di singole foglie. R37 dovrà mantenere il contorno macro, modulando il dettaglio secondo forme/scale/visibilità. `FoliageOutlines` classifica i bordi visibili, non genera le lamine. Nessuna modifica a entrambi.

`Elements/LeafMorphology.cs`: LeafSpec, LeafGeometry e Build. Lunghezza e larghezza adulta in unità mondo (10/m); attacco A, asse unitario H, lato unitario S ortogonale, N=S×H. Alla maturità m, L=Ladult*m, W=Wadult*m^1.35 e picciolo=P*m. Profilo naturale con massimo a t=peak, due rampe sinusoidali con esponente (lineari per rombo/deltoide). Override base/apice nei 20% terminali, a larghezza continua. I margini riducono la larghezza di un fattore limitato, con fase periodica e attenuazione agli estremi. I denti asimmetrici hanno picco verso l'apice. Ampiezze/frequenze e rapporti sono scelte grafiche, non misure di specie.

P(t,x)=A+H*(P*m+L*t)+N*(Bend*L*t²)+(S*cos(Twist*t)+N*sin(Twist*t))*x. Asimmetria moltiplica le due semilarghezze per 1±a; |a|≤.25, |Bend|≤.35, |Twist|≤.6 rad. Il modello ha 192 intervalli per lato (massimo 386 vertici), 49 campioni della nervatura, fino a 16 coppie di nervature con 13 punti ciascuna. A maturità zero nessun organo. Nessun RNG: stessa configurazione e frame → stessa geometria. Il contorno è monotono longitudinalmente nel frame materiale, non in qualsiasi proiezione.

`Project`: Camera/Plate/Clip.Inside/DetailLevels, silhouette protetta; fallback asse aperto per proiezione quasi a area zero. SVG e DXF normali. Non risolve auto-occlusione di una lamina piegata, profondità locale R32, ombre, campi di nervature reticolari, incroci tra organi, sezioni cilindriche, curva longitudinale con ritorno o piega non monotona. Risoluzione fissa sperimentale: da adattare alla scala e budget R37. Nessun parametro aggiunto ai preset, GUI o generatori esistenti. I parametri sono combinabili geometricamente, non certificati botanicamente.

## Estensione R34A — geometrie e topologie

Riferimento primario riaperto: UF/IFAS, tavole stampate pp. 5, 7–9 (forme, attacchi, basi, disposizioni, composte). Il PDF distingue digitate e palmate graficamente; nel prototipo condividono la topologia radiale ma differiscono nelle proporzioni delle foglioline, non sono classi botaniche universalmente esclusive. Cordate e peltate sono modelli di base/attacco, non due forme aggiuntive della lista di 16.

`ComplexLeafMorphology`: mezzo contorno cubico parametrico a 2–3 segmenti, 32 intervalli per segmento, riflessione rispetto all'asse, 128 o 192 vertici, nessuna copia SVG della fonte. Astata con lobi più laterali, sagittata con lobi arretrati, reniforme e cordata arrotondate, peltata con attacco interno. Parametri Length (distanza attacco-apice), Width (larghezza nominale), Petiole, maturità. I lobi possono estendersi oltre la lunghezza nominale verso la base. Il picciolo peltato è lungo la normale alla lamina e viene ritagliato nelle viste in cui sta dietro. Le nervature a ventaglio sono ritagliate sul contorno proiettato, non una ricostruzione delle reti vascolari. Terete: 25 sezioni, 48 campioni per sezione non degenere, r(t)=W/2*(1-t)^0.7, silhouette mediante inviluppo convesso dei punti proiettati; sezione circolare effettiva in pianta. Nessuna deformazione curva della terete in questa fase. I 12 profili R34 restano identici.

`CompoundLeafMorphology`: LeafAssembly = LeafAxis[] + AttachedLeaf[]; ogni asse secondario parte da un vertice reale del genitore, ogni fogliolina parte da un vertice del proprio asse. Rachide, pinne e pinnule sono strutture distinte. Trifogliata 3, paripennata 2p, imparipennata 2p+1, bipennata 10p (due pinne per coppia e 5 pinnule per pinna), digitata/palmata 5; p = 2–4 (default 3). Lamine tramite LeafMorphology.Build, non sagome fisse. Crescita comune della struttura e crescita differenziale di ogni lamina, senza calendario asincrono aggiuntivo. Arrange: 4 nodi portanti con una foglia alterna, una spiralata (137,50776°), due opposte o tre verticillate, oppure 8 foglie al nodo basale della rosetta. Il fusto e il rachide non sono semanticamente la stessa cosa. Proiezione con Drawing.Compose per profondità media di ciascuna lamina e di ciascun segmento d'asse; ordine stabile per parità. Nessuna garanzia di auto-occlusione o intersezione reale locale; LOD applicato dopo la composizione. Le API non sono integrate nelle piante né nei preset.

## Laboratorio riproducibile

```powershell
dotnet run --project src/ProceduralFlora.Cli -c Release -- --leaf-gallery artifacts/leaf-gallery-r34a
```

Destinazione nuova. 69 campioni totali: 47 R34 invariati (12 forme, 9 margini, 6 apici, 6 basi, 4 maturità, 3 viste, 4 LOD, 3 deformazioni), +6 complessi, +6 composti, +5 disposizioni, +3 viste supplementari, +2 maturità. Scala 1:2, carta 120×140 mm, margine 10 mm. `samples.json` conserva gli stessi parametri R34 e tre campi opzionali Complex/Compound/Arrangement (uno solo valorizzato per nuovo campione, prioritario sul LeafSpec di riferimento); default dimensionali delle nuove API nel codice. 138 file vettoriali + index/samples/status e manifest 141 voci. Nessun asset dichiarato generato prima dell'esecuzione effettiva. Prima di integrare nel motore verificare la galleria, non duplicarla in docs.

## Estensione R34B — margini speciali e attacchi al fusto

Fonte riaperta: tavole UF/IFAS pp. 5–7. La fonte distingue lacerate, pinnatifid, palmatifid e revolute; emarginate, obcordate, cuspidate e mucronate; oblique, stem-clasping, perfoliate, clasping e sheath. Le seguenti formule sono nostre scelte geometriche, non un algoritmo della fonte.

| Modello | Tecnica |
|---|---|
| Lacerate / lacerato | Due sequenze di 12 nodi non periodici con profondità diverse per lato; interpolazione, attenuazione agli estremi. |
| Pinnatifid / pennatifido | Incisioni bilaterali fino al 78% della semilarghezza, mantenendo almeno il 22% del profilo locale (lamina unica). |
| Palmatifid / palmatifido | Ventaglio angolare ±1,35 rad, cinque massimi radiali e seni, anello unico con nervature radiali. |
| Revolute / revoluto | Sezione trasversale: 72% piatto e 28% avvolto verso la normale negativa lungo un arco di 0,65π rad; r = 0,28·semilarghezza/(0,65π). Lunghezza del materiale conservata nella direzione trasversale. Nove sezioni e due guide. |
| Emarginate / obcordate | Cap cubici, larghezza decrescente nel cap, incisione distale del 4,5% / 12,5% della lunghezza; asse termina nel seno. |
| Cuspidate / mucronate | Cap cubici con spalla a t=0,90 / 0,966 e punta centrale distinta. |
| Oblique / obliqua | Deformazione longitudinale opposta delle due metà basali, ±0,10·f·sin(2πt), f frazione trasversale, solo t<0,5. Nervatura invariata. |
| Clasping / amplessicaule | Collare aperto ±2,1 rad su fusto circolare, 64 pannelli. Lamina R34 con attacco su vertice superiore effettivo. |
| Sheath / guainante | Collare più lungo, ±2,85 rad; medesima costruzione geometrica. |
| Perfoliate / perfoliata | Lamina anulare con foro reale, 64 pannelli; r interno = r fusto+0,012; r esterno = 0,43+0,13 cos(a). Nessun pannello riempie il foro. |

`LeafEdgeStudy` (9 varianti) mantiene i precedenti enum/API invariati; lamine speciali scalate per maturità, picciolo e attacco fisso; `StemLeafStudy` (3 varianti) usa un fusto campionato e modelli adulti. Le superfici revolute e gli attacchi sono esplicitamente wireframe diagnostici (non silhouette visibili esatte); le lamine dei collari non sono raccordate lungo una superficie continua. Le misure sono illustrative. Il foro presenta un piccolo gioco geometrico, non una fusione reale col fusto. Nessuna combinazione automatica con gli override R34/R34A o con la visibilità R32. Il repertorio nominale della tavola è rappresentato, ma non validato botanicamente o graficamente.

Galleria R34B: 84 campioni (69 precedenti, 9 speciali, 3 attacchi, 3 viste supplementari). Stessi export, stessa scala 1:2. Nuovi campi opzionali `Edge` e `Stem` in samples.json, prioritari sulla spec R34; status release R34B. I campioni di attacco e revolute sono marcati material wireframe. 168 vettoriali + 3 file index/samples/status; manifest 171 voci. Comando `dotnet run --project src/ProceduralFlora.Cli -c Release -- --leaf-gallery artifacts/leaf-gallery-r34b`.

**Residui:** verifica della galleria e del gate, nervature reticolari, superfici piegate con auto-occlusione, raccordo continuo degli attacchi, crescita asincrona delle composte, integrazione nei generatori e costo adattivo. R35–R38 restano in coda; R37 riutilizzerà le proprietà fogliari al livello micro senza disegnare ogni foglia. Non dichiarare completa la tassonomia o tutte le combinazioni. 

R34C–F introduces the mesoscopic connected mass-template layer before R35; R37 will reuse this leaf repertoire for adaptive microdetail on the resulting lobes and contours. See [FOLIAGE_MASS_TEMPLATES](FOLIAGE_MASS_TEMPLATES.md). No leaf laboratory API or plant integration changed in the documentation handoff.
