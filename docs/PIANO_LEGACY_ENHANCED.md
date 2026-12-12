# Legacy Enhanced — contratto attuale e prossimi passi

La base resta la generazione classica: KMeans sui terminali effettivi, centro medio, distanza percentile 72%, pad e scala in base ai membri. `OrganicFoliageForm.Fit` definisce un frame tridimensionale; `WithAnalyticShape` introduce lobi indipendenti. Il renderer comune conserva il segno classico, le texture e il microcontorno. Nessuna modifica alle altre famiglie. Legacy default, Enhanced opt-in per BroadleafTree e Composition (solo albero broadleaf effettivamente scelto).

## Geometria e illuminazione

Ogni lobo contiene l'origine, quindi l'unione proiettata è stellata rispetto al centro. La covarianza proiettata Q deriva dalle semidirezioni dei tre semiassi; intersezione radiale quadratica, radice positiva `(b + sqrt(b² - a*c))/a`, con `a=uᵀQ⁻¹u`, `b=uᵀQ⁻¹p`, `c=pᵀQ⁻¹p−1`. L'estremo massimo per direzione è quello dell'unione degli intervalli che condividono l'origine. Le corde fra campioni approssimano l'unione. Non rappresenta arbitrariamente fori, regioni disgiunte o profili non stellati. Il `MaxRadial=1.34` è parte del contratto degli extent: non aggiungere supporti oltre tale limite senza rivedere dimensioni, terreno e scala. Non confondere raccordo additivo con fusione liscia differenziabile.

O: da 3 a 5 ellissoidi a partire dai supporti fit reali, orientamenti e semiassi propri; I: originale, T: Broad selezionata dopo LE03 (angolo concavo mediano 53,56° → 32,18°, incremento area mediano 1,96%; i raccordi I non sono migliorati). Variazioni realmente tridimensionali. LE06: intersezione quadratica del raggio camera con i lobi, normale analitica del fronte, campo tonale classico riutilizzato; accento del tratteggio entro ±15° rispetto alla direzione comune. Non equivale a visibilità locale fra masse distinte. L'effetto ciottoli resta un rischio: se la varietà e la luce non bastano, investigare sottolobi e curvatura prima della promozione; la gerarchia LE10 è stata respinta e rimossa in LE11C2.

## Quota delle forme rare

`RareFormQuota = floor(N * .22 * clamp(irr,0,1)+1e-9)`. A zero solo O, almeno 89% O a .5 e 78% a 1. `EnhancedFamilies` in R1 mantiene le posizioni seed-derived, applica avalanche locale al draw della famiglia rara, probabilità originaria I/T 50/50 (R1); LE09 conserva il draw e lo suddivide tra I/T/L/Delta con pesi 30/20/20/30. Nessuna alternanza o quota minima per famiglia. Replica aritmetica indipendente 510 I/490 T sui 1000 seed; non prova statistica generale, non test .NET.

## LE08: sola rimozione, accettazione operativa

Gate e benchmark preliminare riportati superati. L'utente ha esplicitamente differito parità e ulteriori controlli per proseguire. Conservare la candidata originale per eventuale verifica R1; non alterare i riferimenti. Nessuna certificazione di parità o promozione del motore.

## LE09: nuove famiglie

L (3 lobi): due bracci ellissoidali, apertura nominale variabile 75–135° prima delle rotazioni locali e del fit affine, lato specchiato e lunghezze differenti; terzo lobo centrale di raccordo. Delta (4 lobi): apice rastremato, due lobi basali asimmetrici e raccordo centrale. Entrambe usano l'identico percorso di variazione 3D, origine comune, limite conservativo e proiezione delle forme I/T. Non sono poligoni letterali; il fit e la camera possono attenuare la forma riconoscibile. Nessuna garanzia di continuità tangenziale della superficie unita. O/I/T invariati per la stessa famiglia e stream; assegnazione delle rare modificata intenzionalmente, senza spostare gli slot o alterare il RNG globale. Codice Delta ASCII per i report. Legacy resta default. Nessun nuovo rametto o modifica alla pipeline grafica.

Review estetica estesa: 12 seed, Round/Oval/Spreading/Irregular, irregularity .3/.5/.8, tre viste, due motori, 864 SVG; stessa scala di export per ogni coppia. Prospetti isolati non bastano. Nessuna promozione senza review e accettazione.

## LE10 — Gerarchia dimensionale (esperimento non accettato)

Il ranking combina raggio relativo, centralità e altezza, poi moltiplica i raggi con una curva per rango normalizzata e limitata. Tutte le masse tranne la prima vengono spostate leggermente verso un centro di rango superiore. Numero, indice e famiglia delle masse conservati; forma dimensionless precedente, niente nuova ramificazione, niente macrovolume o union 3D tra masse. Il raggio finale e i centri influenzano rendering, proxy di ombra, growth e ingombri. Non è garantita la conservazione di area, volume, collegamento ai terminali o posizioni dei compagni di composizione. Vedere AUDIT per i limiti e le prove di separazione delle cause. Giudizio utente: peggioramento, LE10 non approvata. Il handoff non modifica questi parametri. LE11C verifica A/B/C/D; LE11C2 rimuove chiamata, metodo e helper esclusivo. Nessuna modifica alle famiglie, proiezione, normali o texture. La parità A/LE09 è verificata soltanto per il caso storico; la nuova build necessita del gate completo.

## LE11 — curvatura, non nuove famiglie

Richiesta utente: masse meno simili a ellissoidi dritti, con almeno una curvatura strutturale. Studiare in laboratorio, separato da FloraFactory, una sezione ellittica rastremata lungo asse curvo 3D. Una prima deformazione candidata è F(x,y,z)=(x,y+b(x/a)^2,z), con a semiasse principale e b spostamento trasversale in unità coerenti; b=0 restituisce il caso diritto. Invertibile per questa specifica deformazione di taglio (determinante Jacobiano 1); normali tramite Jacobiano inverso trasposto, non normali originali ruotate. Una spline con frame trasportato e sezioni variabili è un secondo candidato: controllare cuspidi, raggi di curvatura rispetto allo spessore, auto-intersezioni e proiezioni end-on. Non confondere i due modelli e non assumere che la deformazione sola elimini l’effetto ciottoli. Confrontare prima una massa O, a scala identica in tre viste, senza incisione o texture; poi il segno originale. Nessun parametro GUI, nuovo tipo o integrazione produttiva approvato.
