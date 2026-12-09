# R10 — Nuove famiglie botaniche

## Obiettivo

Aggiungere forme erbacee e succulente senza trasformare il motore in un renderer raster né alterare la morfologia dei generatori precedenti. Il generatore `BotanicalPlant` costruisce organi in coordinate locali, poi `ToWorld`, la camera e la pipeline di profondità esistente li proiettano. Le foglie/petali sono lamine planari con larghezza variabile e nervature interne; i fusti sottili sono linee centrali con raggio per ombre. I cactus e dischi floreali sono volumi arrotondati campionati e proiettati con inviluppo convesso per singolo organo, non per l'intera pianta.

| Famiglia | Varianti esplicite | Geometria |
|---|---|---|
| Fern | Arching, Upright | Rachidi curve, coppie di pinnule rastremate |
| FloweringHerb | Daisy, Clustered | Steli, foglie alterne, petali orientati radialmente e dischi centrali |
| Agave | OpenRosette, CompactRosette | Rosetta spiralata, foglie allungate con inclinazioni e lunghezze variabili |
| Cactus | Columnar, Paddle | Fusto principale, bracci arrotondati con costolature grafiche o cladodi appiattiti, areole e spine |

Ogni famiglia supporta `Auto`. Gli enum sono accresciuti in coda, senza rinumerare i valori R09. I selettori e filtri leggono gli enum; la validazione usa `VariantsOf`. Gli export e il formato di persistenza non cambiano. Le famiglie precedenti e le probabilità di composizione non vengono toccate.

## Riferimento esterno

Consultati README e sorgente `main.js` di LingDong Huang, https://github.com/LingDong-/nonflowers (MIT). In particolare `leaf` e `stem`: campionamento lungo una linea centrale, larghezza parametrica, rotazione, nervature e geometria per sezioni. R10 implementa autonomamente forme planari e volumi arrotondati nel Core C#, senza importare codice JS, texture raster, canvas, PRNG o palette dal riferimento. L'idea di modellare organi parametrizzati resta comune; non si tratta di un porting integrale.

## Contratti e limiti

- Altezza e larghezza agiscono su tutte le famiglie; Foliage e LeafSize sulle prime tre; BranchDensity su felci, erbacee e cactus; Irregularity sulle prime tre. ClearTrunk, MassSize, WoodThickness, Flowers, Leafless, Season non sono usati dai nuovi generatori. I controlli non pertinenti sono nascosti nel desktop, i valori restano serializzati. TextureDensity zero disattiva le nervature/areole; per le lamine non scala il numero di nervature, per i volumi varia le righe delle areole. I nuovi organi conservano i bordi chiusi per tutti gli OutlineStyle; i frammenti realmente occlusi restano aperti.
- Ombreggiatura delle lamine da normale planare; dei corpi da gradiente proiettato. Le ombre sul terreno sono geometriche (proiezione delle lamine e degli inviluppi). Nessun nuovo caster di auto-ombreggiatura tra organi. Le costolature dei cactus sono tratti superficiali, non rilievi geometrici; le spine sono segni vettoriali proiettati. La profondità media per organo può dare approssimazioni nelle intersezioni. Le lamine di agave sono semplificate, non foglie carnose a volume pieno.
- Crescita uniforme del modello adulto tramite il Core, non crescita specifica per organo. Stagioni e fioritura dinamica non modellate. La superficie delle lamine esattamente di taglio diventa un tratto senza occluder. I fusti sottili non occludono altri organi.
- Nessuna modifica alle 14 famiglie R09 né alle composizioni; nessuna nuova dipendenza. Collaudo esecutivo differito.

## Accettazione

Build/test cumulativi, 282 casi attesi; 45 espliciti R10 e 4 nuove righe di AllTypes. Tutte le forme nelle tre viste, preset JSON, seed riproducibili, occluder coerenti, ombre finite, enum stabili. Verificare `tools/compare-botanical.ps1` e, opzionalmente, hash R09/R10 per le 14 famiglie precedenti. Collaudo grafico e prestazionale obbligatorio prima dell'approvazione estetica. R11 dedicata al consolidamento e alla verifica, non all'aggiunta di altre famiglie.
