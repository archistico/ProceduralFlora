# R29 — Branch Junctions (experimental)

## Scopo e perimetro

Il dossier R26 e la priorità utente sulle giunzioni hanno motivato questo esperimento. proctree.js è un riferimento concettuale per la continuità delle biforcazioni; non viene copiato codice JavaScript né introdotta una mesh. ColonizationPlant R28 semplifica ogni catena separatamente e poi applica Chaikin: un nodo figlio può rimanere sullo scheletro originale mentre il tubo del genitore non attraversa più quel punto. Il merge esistente rimuove i tratti del figlio interni al genitore intero e quelli del genitore interni alla base del figlio. R29 introduce una variante opt-in, disattivata per default.

## Algoritmo

1. Partire dalle catene e dai nodi realmente raggiunti allo stadio di crescita. La topologia, il pipe model, gli apici e le masse non cambiano. R28 HarmonicBranches resta indipendente.
2. Decimare a passo due conservando tutti gli attacchi (nodi con più figli) e gli estremi. Applicare due iterazioni Chaikin separatamente fra attacchi, che rimangono esattamente sul loro punto 3D. Per gli attacchi interni con angolo moderato, inserire due punti a distanza pari al 20% del segmento adiacente più corto, lungo la bisettrice dei versori entrante e uscente. Non spostare i punti originali; saltare inversioni marcate, segmenti degeneri e uscite dall'intervallo verticale locale. L'allineamento è discreto, non una garanzia di continuità C1 dell'intera superficie.
3. Per un ramo laterale con raggio iniziale r >= 0.2 unità mondo (10 unità/m), calcolare delta = max(0, min(0.9 Rp, 1.35 r) - r), dove Rp è il raggio originale del genitore alla biforcazione. Il contributo svanisce sulla lunghezza L = min(2.5 Rp, 0.65 lunghezza asse preparato). Per distanza d lungo l'asse, t=clamp(d/L,0,1), r_eff(d)=r_originale(d)+delta*(1-3t²+2t³). Inserire campioni a L/3, 2L/3, L se non presenti. La formula non restringe il figlio; il limite del 90% del padre riguarda il contributo di allargamento, non impone un nuovo limite ai raggi originali. Rami molto sottili e degeneri non acquisiscono collari artificiali.
4. Proiettare lo stesso asse 3D per qualsiasi camera; costruire il tubo mediante PolyOps.Tube. Raggi e tangenti vengono usati dal tratteggio esistente. Limitare la rimozione locale dei tratti del figlio a una finestra del genitore intorno al nodo realmente condiviso, di raggio d'arco max(2, 2.5 Rp) su entrambi i lati, estesa al campione successivo. La rimozione dei tratti del genitore resta limitata alla base del figlio, ora calcolata in distanza 3D. Saltare patch di area trascurabile. Le occlusioni globali restano le stesse; nessuna unione per semplice intersezione proiettata.
5. Ombre: preparare gli stessi assi e raggi e campionare segmenti ogni quattro intervalli (compreso ultimo). Per i caster capsulari usare il massimo raggio del tratto, per ombre a terra i raggi dei due estremi. I proxy possono sovrastimare o sottostimare la superficie reale e non sono una mesh. L'asse comune rende possibile la diagnosi in JSON.

## Esempio metrico

Rp = 3 unità (0,30 m), r = 1 (0,10 m), lunghezza asse = 10 (1 m). Delta = 0,35 unità, L = 6,5 unità. Raggio iniziale 1,35 (0,135 m), a metà transizione contributo 0,175 unità, a 6,5 unità contributo nullo. Il profilo di raccordo è aggiuntivo al raggio del tubo, che può variare già per il pipe model.

## Interfacce e compatibilità

- Checkbox `Smooth branch junctions (experimental)` nelle famiglie ColonizationPlant e composizioni, disattivata di default; rigenera la scena. CLI `--smoothjunctions`. Le famiglie non supportate ignorano il flag.
- GenerationSettings.SmoothJunctions, ColonizationSpec.SmoothJunctions. Documenti v1 pre-R29 restano leggibili, flag omissibile e default false. Non si garantisce che una release precedente legga i nuovi file.
- Report `review-diagnostics.ps1 -SmoothJunctions`, indipendente da `-HarmonicBranches`. Status e indice riportano i due flag. Nessuna nuova dipendenza.

## Accettazione differita

Comparare le quattro combinazioni dei flag in elevazione, pianta e assonometria, con e senza fogliame, per crescita adulta e giovanile, a più azimut. Verificare in JSON che ogni figlio emesso con genitore emesso inizi su un punto dell'asse del genitore. Controllare radici, angoli acuti, rami paralleli, incroci non connessi, eventuali auto-intersezioni dei tubi, presenza di contorni interni superflui, continuità visiva, ombre e prestazioni. Usare DXF in CAD e SVG/preview/PNG; non cambiare default prima dell'approvazione.

## Limiti aperti

Il raccordo è un adattamento geometrico a tubi proiettati, non una vera superficie 3D stagna o un raccordo esatto di due cilindri. La continuità fra fibre di corteccia di padre e figlio non è ancora implementata: il tratteggio segue i nuovi assi per singola catena. Il metodo può produrre artefatti con inversioni o proiezioni end-on, e la profondità media per catena rimane quella precedente. Le rappresentazioni planimetriche scheletriche continuano a usare la topologia originale. I coefficienti sono sperimentali e vanno verificati visivamente. Il costo dei proxy aggiuntivi e del clipping non è ancora misurato.
