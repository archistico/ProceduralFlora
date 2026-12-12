# Audit — LE11D2 / LE11C2

## Perimetro e riscontri

Handoff richiesto dall'utente dopo il peggioramento estetico segnalato. Nessun nuovo algoritmo o cambio default durante il handoff; LE11C2 effettua il solo rollback autorizzato. Manifest originale LE10 200/200 e LE09 200/200 verificati direttamente; LE08 197/197. LE10 originale aveva i file direttamente alla radice dello ZIP, violando il formato voluto: ripristinata unica radice ProceduralFlora. LE10 lasciava inoltre gli strumenti etichettati LE09 e il gate a 574 invece di 575; corretti label e registro atteso senza alterare i test. Il nuovo nome del Fact è ricavato dal sorgente, non da TRX eseguito.

Review LE09 ricevuta: manifest release corrispondente; 12/12 hash e dimensioni export verificati. Le sei coppie file Legacy (3 SVG e 3 DXF) sono identiche tra LE04, LE05, LE06 e LE09, per il seed/camera/stile testato. Tutti i report verificati in questa sessione sono riassunti in evidence/visual-review-summary.json; il più recente è conservato integralmente. Queste prove NON certificano la matrice LE08 da 4.530 hash. LE10 review ora acquisita e verificata: 12/12 export, sei file Legacy identici a LE09. Benchmark originale acquisito, 12/12 export identici alla review. Gate Windows 574/575; nessun gate LE09 completo. LE10 non compilato qui. Il peggioramento è un giudizio utente, non ancora attribuito con certezza a una specifica funzione.

## Ipotesi tecniche da verificare prima di LE11

| Livello | Riscontro nel sorgente | Possibile conseguenza / prova isolata |
|---|---|---|
| Cluster | `BuildMasses`: KMeans sui terminali, percentile 72%, pad e debole peso per numerosità. Un item per cluster; anche il vecchio fit ha una gerarchia moderata. | I gruppi restano oggetti distinti. Misurare distribuzione raggi, distanza fra centri e sovrapposizione prima di aggiungere geometria. |
| Forma | `OrganicFoliageForm.WithAnalyticShape`: ogni ellissoide contiene l'origine, inviluppo radiale massimo, fit affine e limite conservativo. | La forma fisica rimane stellata e spesso compatta: L/T/Delta possono attenuarsi. Confrontare contorni fisici privi di frangia e lo stesso fit classico. Non dedurre la famiglia dalle sole sagome visibili. |
| Gerarchia LE10 | `ApplyEnhancedMassHierarchy` dopo thinning e prima di `WithAnalyticShape`: ranking 0.50 dimensione + 0.35 centralità + 0.15 altezza. Fattori per rango, jitter ±3%, normalizzazione media dei fattori e clamp 0.64–1.36. | Amplifica i raggi ma non crea un volume di supporto con sottolobi subordinati. La media aritmetica dei moltiplicatori non conserva necessariamente raggio medio ponderato, area o volume. Misurare dimensioni assolute e copertura a scala fissa. |
| Posizione LE10 | Tutte le masse tranne la prima in ranking sono richiamate verso una più forte (4–13% della distanza); nearest tra precedenti, nessuna soglia di contatto, nessun vincolo di parentela sullo scheletro, nessun refit dopo lo spostamento. | Potenziale distacco dai terminali, perdita di vuoti, cambi di ingombro; raggio ridotto può rendere alcuni satelliti ancora più isolati. Provare scaling-only e translation-only separati dal controllo LE09. Non descrivere questa operazione come fusione o supporto botanico. |
| Crescita e composizioni | `ComputeGrowthOrder` riassocia ogni centro al nodo più vicino; `MassCenter` applica drop e terreno in funzione del raggio; `BuildComposition` usa FootprintRadius dell'albero per posizionare i compagni. | Cambiare centri e raggi può modificare crescita, quota effettiva, posizioni dei compagni. Il test esistente di parità dei compagni potrebbe fallire se cambia footprint: verificarlo, non indebolirlo per ottenere verde. |
| Segno | `EmitMasses`: contorno, item e occluder per massa. In incisione le normali sono del lobo anteriore, ma il painter globale usa depth per item; LocalSurfaceDepth opzionale è approssimato. | I volumi possono apparire come sassi ombreggiati. Separare i test contorno, texture, ombre e tratteggio; evitare cancellazione generalizzata dei bordi già respinta. |
| Scala | Review semplice auto-fit; diversa scala può nascondere ingombri e densità. | Confrontare alla stessa scala fisica, non solo immagini adattate alla pagina. La matrice condivide scala export per coppia, il campo tonale può ancora dipendere dalla scena. |

Questi sono rischi e ipotesi ricavati dal codice, non cause estetiche già dimostrate. La qualità va verificata in più seed e viste. Il test LE10 verifica solo un rapporto fra raggi, non la continuità visiva o il legame ai rami. Nessun ulteriore ritocco fino alla diagnosi.

## Debiti e invarianti

- LE08: 669 casi originali LE07, 99 esclusivi ritirati, 570 conservati, 3 nuovi compatibilità; gate 573 attesi riportato superato da console, non TRX qui. LE07 originale 668/669; fix R1 non certificato. Parità 4.530 + 6 fixture originale LE07 riportata acquisita e verificata; parità R1/LE08 differita dall'utente, riferimenti Windows non acquisiti. Conservare archivi e non sostituire hash.
- Compatibilità salvataggi: fallback in memoria, avviso e protezione cronologia, verifiche manuali ancora aperte. I componenti condivisi, multi-ring, LocalSurfaceDepth e libreria foglie sono protetti. Test identità cumulativi invariati, salvo aggiornare l'elenco atteso LE10 da 574 a 575.
- Benchmark: LE08 Full entro ±10% di LE07 sulle 6 combinazioni; alcuni profili parziali oltre tolleranza; confronto R1 mancante. LE10 benchmark originale ricevuto: mediane Full Enhanced 104–143 ms; priorità estetica e generazione sotto 500 ms, senza soglia arbitraria del 10%. Non confondere tempi CLI con render ripetuti.
- I diritti Modulor e fonti visive devono essere verificati prima di distribuzione pubblica. Nessun nuovo asset o dipendenza runtime.

## LE11C — prove controllate

Il test CompositionAppliesEnhancedOnlyToBroadleafTree fallisce su LE10: le coordinate X/Z dei due compagni aumentano di circa il 19%, categoria e yaw identici. La gerarchia modifica FootprintRadius, usato da BuildComposition per il raggio di disposizione; verificare se A ripristina il contratto. Nessuna modifica al test. Il Fact della gerarchia rimane intenzionalmente presente nelle copie A/B/C: può fallire su una variante diagnostica che non implementa più quella gerarchia.

Lo script `tools/review-le11c-hierarchy.ps1` verifica il manifest e l’hash preciso del sorgente, copia soltanto i file src/tests e Directory.Build.props in quattro directory temporanee, modifica un solo anchor per A/B/C, lascia D identica, compila CLI e test, esegue i due Fact e salva TRX/log e sorgenti sperimentali. A elimina la chiamata; B annulla il richiamo verso i centri ma conserva l’eventuale quota minima da terra conseguente allo scaling; C conserva i raggi iniziali ma mantiene il calcolo del pull basato sul ranking e sui moltiplicatori originali; D è LE10. Confronti fissi 1:100, auto-fit storico separato per A/D, Legacy replicato nelle quattro build. Parità 21 coppie SVG/DXF attese (9 Legacy a scala fissa e 12 storiche). Un mismatch è evidenza da esaminare, non certificazione. Il laboratorio non è un gate di release. Nessuna esecuzione .NET o PowerShell qui.

La curvatura richiesta dall’utente deve interessare il volume 3D: i lobi affini attuali hanno assi rettilinei; l’ondulazione della silhouette non basta. Studiare prima deformazione non affine e spline isolate; curvature/asimmetrie e orientamento verso il ramo sono ipotesi, non un algoritmo approvato.

## Esito acquisito LE11C e intervento LE11C2

Archivio Windows originale conservato: 36 coppie SVG/DXF, 72 hash ricalcolati, 21 coppie ricalcolate direttamente dai file (9 Legacy fissi, 12 storiche A/D), zero divergenze. Manifest di esecuzione uguale a LE11C R1. Quattro sorgenti e relativi hash verificati; D identico al sorgente originale. Otto risultati TRX: entrambi i Fact passano in A/C; Composition fallisce in B/D, il Fact dimensionale passa in tutte. Il test dimensionale non identifica l'algoritmo LE10. L'osservazione estetica resta limitata a un seed, tre viste: scaling accentua la separazione; traslazione non giustifica il mantenimento della complessità. L'utente ha approvato di continuare con il rollback mirato. Rimossi solo chiamata, metodo e Lerp privato usato esclusivamente da quel metodo. Il sorgente residuo coincide con A una volta eliminati metodo inutilizzato, helper e commento diagnostico. Tutti i test e gli altri sorgenti produttivi restano byte-identici. Label degli strumenti correnti aggiornate; il laboratorio storico mantiene il suo guard e richiede LE11C R1. Gate 575 e parità 24/24 della nuova build riportati superati il 12/12/2026; nessun test .NET locale, TRX/log non acquisiti. Non usare il gate LE11C come sostituto del gate cumulativo.

## LE11D1

Nuovo tool isolato e script ASCII Windows PowerShell. Verifica matematica indipendente su 48 proiezioni: nessun vuoto di intervallo campionato, max delta area 0.6684%, max errore area G0 0.1647%; non certifica il codice C#. G1 resta compatto, G3 mostra periodicità: ipotesi da valutare, non nuova baseline. Nessuna modifica src/tests. Vedere CURVED_MASS_LAB e evidence/le11d1-independent-math.json.

LE11D1: utente riporta esecuzione e pagina OK, 12/12/2026; report non acquisito, nessuna preferenza estetica specifica.

## LE11D2

Secondo tool isolato e script ASCII; proiezione condivisa tramite overload senza modifica alla logica D1. Verifica numerica indipendente 60/60 proiezioni, max delta .5012%, errore S0 .1647%, 30480 normali campionate, 15 margini positivi (min .85116). Nessun runtime .NET/PowerShell locale. S3 ancora compatta nella tavola indipendente; il raccordo fra più lobi va studiato separatamente. Nessuna affermazione di prestazioni o accettazione estetica.
