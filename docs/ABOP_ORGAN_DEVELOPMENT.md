# R31 — ABOP organ development

## Fonti consultate e perimetro

Prusinkiewicz e Lindenmayer, The Algorithmic Beauty of Plants (1990). Consultazione mirata delle edizioni PDF ufficiali a bassa risoluzione e verifica delle figure/pagine indicate, non lettura integrale dei 4 capitoli.

- [Cap. 3, Developmental models of herbaceous plants](https://algorithmicbotany.org/papers/abop/abop-ch3.lowquality.pdf), pp. 63–65, §3.1 e fig. 3.1: separare topologia, tempi di sviluppo e geometria. Il plastocrono è l'intervallo fra la produzione di internodi successivi. La R31 riprende la coesistenza di età differenti, non implementa le grammatiche delle infiorescenze.
- [Cap. 4, Phyllotaxis](https://algorithmicbotany.org/papers/abop/abop-ch4.lowquality.pdf), pp. 99–101, §4.1 eq. 4.1 e fig. 4.1–4.2: il modello planare di Vogel distribuisce floretti con angolo costante e raggio proporzionale alla radice dell'indice; l'indice cresce dal centro, non corrisponde all'età reale. Il modello cilindrico non è implementato. Non è una legge universale per tutte le piante.
- [Cap. 5, Models of plant organs](https://algorithmicbotany.org/papers/abop/abop-ch5.lowquality.pdf), pp. 119–122, §5.1–5.2 e fig. 5.3–5.4: superfici predefinite, sviluppo dei contorni, strutture portanti come framework. La R31 adatta il concetto di crescita differenziale alla lamina poligonale già presente; non implementa bicubic patches, triangolazione o deformazione delle superfici del libro.
- [Cap. 6, Animation of plant development](https://algorithmicbotany.org/papers/abop/abop-ch6.lowquality.pdf), pp. 133–135, §6.1: tempo globale ed età locale. La R31 non implementa timed DOL-systems; usa funzioni continue di maturazione con tempo di nascita prefissato.

## Contratto dell'esperimento

`GenerationSettings.DevelopingOrgans` (default false, campo JSON v1 opzionale). UI Developing organs (experimental), solo felci/agavi/erbacee; CLI `--developingorgans`; script diagnostico `-DevelopingOrgans`. Non cambia lo schema di rendering, LOD, stili o profili export. Default invariato per disegno; vecchie configurazioni leggibili. Salvataggi R31 non necessariamente leggibili da versioni precedenti con validazione stretta.

| Famiglia | Intervento |
|---|---|
| Agave | Mantiene fillotassi aurea e geometria adulta R30; nascita delle foglie da 0 a .65, dalla foglia più esterna alla più interna. Base comune a terra. |
| Felce | Azimut aureo fra fronde (sperimentale, non calibrazione di specie), attacco pinnule sul rachide effettivamente campionato, nascita .04+.54t+.13i/N e terminale .65+.13i/N. Il rachide continua a scalare uniformemente. |
| Erbacea | Azimut aureo delle foglie sui singoli steli; petali radiali invariati; sostituzione dei segni sul capolino con un pattern di Vogel proiettato sul corpo arrotondato. Crescita uniforme come in R30. |
| Palme, cactus, alberi, altri elementi | Nessun nuovo algoritmo. |

## Formule, unità e visibilità

Coordinate mondo 10 unità/m; angoli in radianti. Indice i da 0 a N-1; alpha = 2.399963229728653 rad (circa 137.50776°); r = sqrt(i/(N-1)), con r=0 quando N=1. Nel capolino la superficie visibile è campionata fino a .88 del raggio e sul semiguscio superiore; 48 campioni nominali a TextureDensity 1, limite 96, segni vettoriali ritagliati sul contorno, visibilità della normale locale e clipping globale. Non sono nuovi petali o floretti volumetrici.

Per g (Growth globale normalizzato) e b (nascita), u=clamp((g-b)/(1-b),0,1); m=u²(3-2u). La lamina è invisibile prima della nascita. Con A base, H asse unitario base–punta, V=P-A, Vp=H dot(H,V), Vt=V-Vp: P'=k(g)(A+m Vp+m^1.35 Vt), k(g)=g^.85, clamp g a [.02,1]. Larghezza matura più lentamente della lunghezza; a g>=.999 il motore restituisce la geometria adulta esatta. La scala globale è una scelta grafica, non una curva biologica. Agavi clamped a y>=0; stessa funzione per perimetro, nervature e ombre a terra; la profondità è ricalcolata dalle coordinate 3D del nuovo stadio. Nessun doppio scaling: SupportsGrowth true soltanto per agave/felce opt-in; SceneRenderer salta lo scaling generico in quel caso. L'altezza dichiarata dell'elemento resta adulta, come per gli altri generatori. Per le ombre a terra delle felci anche raggi e punti del rachide seguono k(g). Nessuna nuova ombra fra organi, profondità unica per lamina, nessun mesh o collision solver.

Esempio: g=.5, b=.1 => u=.4444, m=.4170; b=.4 => u=.1667, m=.0741. Le due lamine differiscono in sviluppo pur appartenendo allo stesso esemplare. Le soglie e gli esponenti sono scelte di ProceduralFlora, non valori del libro.

## Gate

13 Fact: legge radiale e angolare, estremi e monotonia, attacchi, forma differenziale, rosetta adulta e appoggio, congruenza ombre/plan, crescita e attacchi felci, export e persistenza. Gate cumulativo R32 confermato dall’utente. Verificare entrambe le varianti, tre viste, più seed, LOD e stili; confrontare R30 originale con R31 off e on. Il report R27 non contiene ancora uno snapshot specifico degli organi: usare pannelli generali e SVG/DXF, non confondere assenza di assi nel report con assenza di geometria.

## Prossimi passi

Palme: ordine di emissione e sviluppo fronde, differenziare steli/foglie/fiori/frutti nelle erbacee, forme non planari e nervature ramificate. Prima della promozione dei nuovi default richiedere confronto visivo e misure. Le priorità successive sono in ROADMAP.md e LEAF_MORPHOLOGY_PLAN.md. Approfondimento integrale ABOP e studio cap. 7–8 non conclusi.
