# Ripresa del progetto — LE11C2

LE11C concluso su Windows, evidenze originali conservate. LE11C2 ritira la sola gerarchia LE10; gate 575 e parità produttiva da acquisire.

## Da fare appena aperta la nuova chat

Verificare il manifest del pacchetto integrale, leggere README, STATUS, AUDIT, PIANO_LEGACY_ENHANCED, ROADMAP, TESTING, ARCHITECTURE e DRAWING_STYLES. LE11C2 è un checkpoint diagnostico, non una release estetica. Non aggiungere un altro algoritmo prima della diagnosi. Non presumere che la chat successiva disponga degli ZIP precedenti: recuperarli se servono per un confronto eseguibile; le evidenze LE09 e i riferimenti numerici essenziali sono qui.

## Decisioni da non perdere

- Obiettivo: disegno architettonico botanico classico, naturale e leggibile, non masse geometriche riconoscibili. ArchitecturalEngraving e i sei SVG del README rappresentano il riferimento del linguaggio classico, non un'accettazione estetica assoluta di Legacy. Effetto ciottoli già presente prima di LE10; l'utente segnala ora peggioramento.
- C#/.NET 10, Avalonia 11.3.23; mantenere pipeline vettoriale, seed deterministico, geometria 3D indipendente dalla camera, stessi oggetti nelle diverse viste. Preservare altre famiglie e default Legacy. Enhanced solo BroadleafTree e albero broadleaf nelle composizioni; nessuna promozione senza consenso e review ampia.
- Catalog ritirato; non reintrodurlo. LE07/R1/LE08 negli archivi originali; LE08 accettata operativamente senza parità per esplicita decisione utente, non certificata. Non rigenerare hash storici per farli tornare. Compatibilità dei vecchi preset e cronologie come Legacy, senza riscrittura automatica in lettura; CLI vecchio motore rifiutata. Identificativi 0/2 invariati.
- O/I/T/L/Delta organici: ovali dominanti; quota rara floor(N*.22*irr+1e-9), zero a irr 0, selezione deterministica 30/20/20/30; inclinazioni, proporzioni, raccordi variabili, niente poligoni letterali. Il catalogo morfologico Enhanced non è il motore ritirato. Nessuna garanzia di fusione liscia o di tutte le concavità. L'utente ha approvato la proposta delle famiglie, non il loro risultato corrente.
- Ciuffi botanici/rametti supplementari R11–R15 respinti e rimossi definitivamente. Conservare scheletro originale, microcontorno, LeafEdge.Tufted, ciuffi d'erba e libreria foglie isolate. Non sopprimere tutti i bordi interni: R34F-E2 aveva perso tridimensionalità.
- Pacchetto ZIP sempre integrale autosufficiente con unica cartella radice **ProceduralFlora**, manifest SHA-256 esatto, sorgenti/test/strumenti/asset/documentazione. Vietati file del progetto direttamente alla radice ZIP. Verificare manifest PRIMA di modificare e verificare quello finale, compresa copertura e root. README di presentazione, docs canonici sintetici, changelog unico, evidenze originali essenziali, niente duplicazioni indiscriminate. XML C# in inglese. Non affermare test compilati/eseguiti senza evidenza.

## Ripartenza tecnica

1. Riprodurre il giudizio negativo su LE10 con gli stessi parametri della review LE09, includendo la scala identica e viste multiple. Gate Windows acquisito: 574/575, fallisce CompositionAppliesEnhancedOnlyToBroadleafTree. Non imporre all'utente di ripetere la parità storica per proseguire; il debito resta documentato.
2. Usare i sei export originali LE09 in evidence/le09-production-review-original.zip e le statistiche in visual-review-summary.json. Controllo Legacy byte-identico sui sei export LE04/05/06/09 verificato qui. LE10 review originale acquisita, 12/12 export verificati, sei Legacy invariati; benchmark originale e log gate in evidence. Se necessario riprendere LE09/LE08 da archivi verificati.
3. Esaminare i punti critici di AUDIT, in particolare `ApplyEnhancedMassHierarchy`, il vincolo origine comune, `EmitMasses`, il compositore e la scala. Separare le cause con ablation controllata, non con altre modifiche cumulative. L'attuale gerarchia scala e sposta le masse, NON crea macrovolumi fisicamente uniti. LE11C ha isolato scaling e traslazione; A coincide con LE09 storico e supera i due Fact. LE11C2 ritira la sola gerarchia; controllare gate e nuova parità.
4. Stabilire insieme all'utente un obiettivo visivo su tavole reali comparate. Soltanto dopo decidere LE11, eventualmente ripensando l'approccio. Nessuna ulteriore famiglia o filtro estetico senza prova; conservare velocità e ricchezza grafica. Priorità estetica; generazione sotto 500 ms, nessuna tolleranza arbitraria ±10%. L’utente chiede assi volumetrici curvi: studio isolato di deformazione e spline in LE11D, non nuove famiglie.

Prima azione: gate cumulativo 575 e verifica mirata LE11C2 in TESTING. Poi LE11D1, laboratorio 3D isolato con G0/G1/G2/G3 progressivi; nessuna integrazione estetica prima del confronto. Non chiedere nuovamente benchmark.

## Messaggio pronto per la nuova chat

> Riprendiamo ProceduralFlora dal pacchetto integrale LE11C2 allegato. Verifica prima il manifest, leggi i documenti canonici indicati in docs/RIPRESA_NUOVA_CHAT.md e le evidenze. L'effetto ciottoli non è stato risolto e la gerarchia dimensionale LE10 è stata ritirata dopo la diagnosi LE11C. Non aggiungere subito un'altra funzionalità: analizziamo criticamente geometria, disposizione, illuminazione, contorni e texture, confrontando le tavole reali con Legacy. Mantieni tutte le decisioni, il default Legacy, il divieto dei ciuffi aggiuntivi e la struttura ZIP con unica cartella ProceduralFlora. La parità LE08 è differita, non certificata; distingui sempre dati verificati, risultati riportati e test attesi. Proponi un piano diagnostico e un intervento isolato prima di riprendere lo sviluppo.
