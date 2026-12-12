# R32 — Local Surface Depth (experimental)

## Problema e perimetro

Il painter precedente assegna un solo `DepthItem.Depth` a ciascun gruppo: una massa che precede un'altra non può occultarla localmente in una parte della sovrapposizione. La R32 introduce un campo di profondità per le masse di ColonizationPlant (latifoglie, pini, cipressi e arbusti) e i pennacchi LayeredConifer. Non cambia la generazione 3D, la geometria dei poligoni, la luce o la densità della texture. Non è uno z-buffer raster.

## Profilo matematico

Per un punto proiettato p, il centro c, la trasformazione lineare M verso l'ellisse unitaria, la profondità del centro z0 e lo spessore h >= 0:

```
q(p) = |M(p-c)|²
z(p) = z0 + h max(0, 1-q(p))
```

Coordinate di disegno e profondità: 10 unità/m; q adimensionale, profondità crescente verso la camera. Il profilo è una calotta parabolica, non una sfera o un'ellissoide esatti. Il contorno organico rimane la maschera di copertura; la calotta è piatta alla profondità base fuori dall'ellisse di riferimento. Le trasformazioni M usano il sistema proiettato del campionatore tonale esistente: OrganicFoliageForm.ToUnit, stretch delle masse tradizionali o ellisse del bounding box del pennacchio. Lo spessore viene dal raggio e ShadowScale o da p.Thickness. Centro, spessore e frame dipendono da proiezione e crescita; nelle conifere la trasformazione uniforme scala anche le profondità dei gruppi dello stesso elemento intorno al suo punto base. Gli item non supportati mantengono un valore scalare, scalato con l'elemento se questo possiede cap e viene scalato uniformemente. Non ci sono profondità per singolo organo o per la superficie esatta dei rami.

## Compositore vettoriale

1. Gli occluder e le polilinee conservano la proprietà del gruppo di emissione. Nei contorni continui, la classificazione silhouette/interno resta legata alla copertura proiettata; l'eliminazione basata sulla profondità di massa è differita per le coppie con un profilo. L'aggregazione R20 dei bordi interni è sospesa in questa modalità per non eliminare prematuramente un bordo che potrebbe riapparire.
2. Il compositore tratta lo sfondo come retrostante a tutti gli elementi, come prima. Poi processa i singoli tratti contro gli occluder candidati. Quando nessuno dei due gruppi ha un profilo, resta valido l'ordine scalare stabile. Con uno o entrambi i profili, confronta le profondità locali (quella del gruppo non supportato è costante). Test di bounding box e intervalli min/max anticipano i casi disgiunti o sicuramente nascosti.
3. Per ogni segmento, si separano gli intervalli ai bordi del poligono reale. Solo dentro o sul bordo si valuta il confronto. Si separano quindi i punti q=1 dei due cap. In ciascun intervallo la differenza di profondità è un polinomio al massimo di secondo grado: ricostruzione da tre valori e soluzione quadratica normalizzata, inclusi casi lineari e costanti. Le radici dividono la linea; la classificazione al centro di ogni intervallo determina se conservarlo.
4. Parità entro 1e-8 unità: vince il gruppo successivo nell'ordine nominale stabile. Le tolleranze geometriche esistenti eliminano intervalli degeneri. Si conservano i vertici originali dei tratti non modificati, la loro semantica e i frammenti contigui, senza richiudere un anello interrotto. Nessuna griglia di campionamento per decidere i cambi di profondità.
5. Seguono cleanup, gerarchia di penne, quote, figure e LOD normali. L'algoritmo non aggiunge una linea di intersezione tra superfici o una nuova ombra. Tutti gli elementi non profilati restano approssimati: in particolare il nucleo della chioma, i rami, le foglie individuali e le rocce. Il costo può crescere con gli item sovrapposti; non ancora misurato.

## Esempio verificabile

Un tratto a profondità 3 attraversa un cap di centro 0, raggio 2, base 0 e spessore 4, lungo y=0, da x=-3 a x=3. La profondità del cap è 4-x² nell'ellisse. Il tratto viene nascosto dove |x| < 1 (entro la tolleranza), e rimangono due frammenti di lunghezza totale 4 su 6. Se invece un'altra calotta identica è centrata a x=0,5 e la prima a x=-0,5, nella regione di sovrapposizione la precedenza si inverte a x=0, anche se il valore scalare ordina sempre la seconda dopo la prima.

## Attivazione e fallback

Checkbox **Local surface depth (experimental)**, CLI `--localdepth`; preferenza persistita in preset/cronologia v1 come campo opzionale bool, default false. Nessuna rigenerazione al cambio. Funziona nelle viste singole e tramite le stesse pipeline nelle tavole/serie. Fallback per singola vista se ShadowFills effettivo è true oppure PlanStyle indipendente (solo in pianta). I fill solidi continuano a usare il painter globale, quindi non sono combinati con questo prototipo. Se nessun profilo è emesso, si usa il compositore originale. L'export Illustration forza fill e quindi fallback; CAD/Plotter dipendono dalle opzioni effettive. L'illuminazione rimane distinta dalla profondità, le ombre tonali possono restare attive. I renderer restano vettoriali; preview/PNG/SVG/DXF ricevono gli stessi tratti prima delle rispettive policy di export.

## Diagnostica e collaudo

```
# Metodo originale, senza fill (confronto omogeneo)
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-diagnostics.ps1 -Type BroadleafTree -Variant Spreading -AllViews -NoFills
# Metodo locale, senza fill
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-diagnostics.ps1 -Type BroadleafTree -Variant Spreading -AllViews -LocalDepth -NoFills
# Galleria
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\review-gallery.ps1 -DrawingStyle ArchitecturalEngraving -LocalDepth -AllViews
```

JSON v1 con aggiunte: LocalDepthRequested, LocalDepthActive, LocalDepthReason, OcclusionMetric, DepthItems[].LocalCap (Center, UnitX, UnitY, BaseDepth, Thickness). Pannello 03 mostra l'ordine nominale, non una mappa locale, con range cap nelle tooltip. Eventi per sorgente attiva, non lunghezza cumulativa del painter. I confronti di qualità e tempi devono mantenere stessi seed, vista, azimut, scala, stile e fill disattivati; verificare rotazioni, crescita, morfologie, dettaglio, occlusioni in prossimità delle cavità, quote e import CAD. R32: test e validazione confermati dall’utente il 10/12/2026; 482 casi attesi, TRX non ricevuto. Valutazione comparativa visiva e prestazionale ancora aperta.
