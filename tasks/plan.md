# Implementation Plan: P7mLinuxToolbox

## Overview

Costruire una toolbox .NET cross-platform (sviluppo Windows, target Linux) per firma, controfirma, verifica ed estrazione di CAdES/P7M, PAdES e XAdES con chiavi su dispositivi PKCS#11. Il primo incremento consegna il ciclo completo CAdES B-B con token e test automatici; poi si estende a PAdES/XAdES, GUI Avalonia e livelli LTV.

## Architecture Decisions

- `net10.0` come TFM unico (compatibile con SimpleSign e con l'SDK 11 installato).
- SimpleSign come motore ETSI: evitiamo di reimplementare CAdES/XAdES/PAdES sopra il solo CMS di BouncyCastle.
- `SimpleSign.Signers.Pkcs11` per l'hardware (scelta dell'utente): niente adattatore Pkcs11Interop propio.
- BouncyCastle limitato a estrazione/ispezione `.p7m` legacy.
- API del Core come facade: la CLI e la GUI dipendono solo dal Core, non dai pacchetti terzi.
- Vertically slicing: ogni task consegna un percorso utilizzabile (firma → verifica → estrazione → controfirma).

## Dependency Graph

```
Fondazione (soluzione, progetti, modelli)
        │
        ├── CAdES B-B (firma/verifica con cert in memoria)
        │        ├── estrazione P7M (BouncyCastle)
        │        ├── token PKCS#11 (SimpleSign.Signers.Pkcs11 + SoftHSM2)
        │        ├── controfirma CAdES
        │        └── CLI end-to-end
        │
        ├── PAdES B-B ──→ CLI
        ├── XAdES B-B ──→ CLI
        │
        ├── GUI Avalonia (usa la facade del Core)
        │
        └── B-T / B-LT / B-LTA (TSA, OCSP/CRL, trust anchors)
```

## Task List

### Fase 0 — Fondazione

**Task 1 — Soluzione e progetti**
- Creare `P7mLinuxToolbox.slnx`, progetti Core/CLI/GUI/Tests, `Directory.Build.props`, `.gitignore`.
- Aggiungere pacchetti: SimpleSign.CAdES 0.19.0, SimpleSign.Signers.Pkcs11 0.19.0, BouncyCastle.Cryptography 2.7.0, xUnit.
- Acceptance: `dotnet build` verde con i quattro progetti.
- Verify: `dotnet build P7mLinuxToolbox.slnx -c Release`.
- Files: ~8. Scope: M.

**Task 2 — Contratto pubblico del Core**
- Modelli/record: `CadesSignOptions`, `CadesSignatureResult`, `ValidationReport`, `AdesLevel`, `SignerInfo`, `Pkcs11Options`.
- Interfaccia `ICadesOperations` con `SignAsync`, `VerifyAsync`, `ExtractAsync`, `CounterSignAsync`, `ListTokens`.
- Acceptance: interfacce compilate e testate con fake in memoria.
- Verify: `dotnet test --filter CoreContracts`.
- Files: ~6. Scope: M.

**Checkpoint Fondazione**: build + test verdi; nessuna dipendenza dalla GUI nel Core.

### Fase 1 — CAdES/P7M B-B (primo incremento funzionante)

**Task 3 — Firma e verifica CAdES B-B con certificato in memoria**
- Implementare `CadesOperations.SignAsync` (enveloped `.p7m` e detached `.p7s`) e `VerifyAsync` via `CadesSignatureValidator`.
- Acceptance: firma B-B validata; contenuto immutato; rifiuto SHA-1/chiavi deboli secondo policy SimpleSign.
- Verify: test xUnit `CadesBasicTests`.
- Files: ~4. Scope: M.

**Task 4 — Estrazione contenuto da busta P7M**
- `ExtractAsync` via BouncyCastle `CmsSignedData` (encapsulated content).
- Acceptance: byte-identico all'originale; errore chiaro se la firma è detached.
- Verify: test `CadesExtractionTests`.
- Files: ~3. Scope: S.

**Task 5 — Firma con token PKCS#11**
- `Pkcs11TokenProvider` usando `Pkcs11Signer.ListTokens`; firma via `CadesOperations` + `Pkcs11SignerSpec`.
- Acceptance: se `P7M_PKCS11_LIBRARY`/`PIN` sono impostati firma via SoftHSM2; altrimenti test passa con messaggio esplicito.
- Verify: `dotnet test --filter Category=Token` (con SoftHSM2) o guard controllato.
- Files: ~4. Scope: M.

**Task 6 — Controfirma CAdES**
- `CounterSignAsync` via `CadesSigner.CounterSign(p7m, signerIndex)` con lo stesso signer del token.
- Acceptance: la controfirma appare nel report di validazione di SimpleSign.
- Verify: test `CadesCounterSignTests`.
- Files: ~3. Scope: S.

**Task 7 — CLI end-to-end**
- Comandi `sign`, `verify`, `extract`, `countersign`, `tokens`; output JSON opzionale per `verify`.
- Acceptance: sequenza sign→verify→extract→countersign da riga di comando con certificato di test.
- Verify: script `dotnet run -- ...` + test di parsing argomenti.
- Files: ~6. Scope: M.

**Checkpoint Fase 1**: ciclo CAdES completo; `dotnet test` verde; prova manuale su Linux con SoftHSM2/OpenSC.

### Fase 2 — PAdES e XAdES B-B

**Task 8 — PAdES B-B**
- `PadesOperations`: firma PDF con `PadesSigner`, verifica con `PdfSignatureValidator`, firme multiple per la controfirma.
- Supportare firme visibili/invisibili: campi firma (pagina, posizione, dimensione, testo/immagine) da definire con l'utente.
- Acceptance: PDF firmato valido; aggiunta di una seconda firma senza invalidare la prima.
- Verify: test `PadesBasicTests`.
- Files: ~4. Scope: M.

**Task 9 — XAdES B-B**
- `XadesOperations`: firma XML, verifica, `XadesSigner.CounterSign`.
- Acceptance: XML firmato validato; controfirma riportata nel risultato.
- Verify: test `XadesBasicTests`.
- Files: ~4. Scope: M.

**Task 10 — Estensione CLI ai nuovi formati**
- Comandi `pades sign|verify`, `xades sign|verify`, opzioni token unificate.
- Acceptance: la CLI gestisce tutti e tre i formati con le stesse opzioni token.
- Verify: test end-to-end CLI.
- Files: ~4. Scope: M.

**Checkpoint Fase 2**: tutti e tre i formati in B-B, firma/verifica/controfirma funzionanti.

### Fase 3 — GUI Avalonia

**Task 11 — Shell GUI e selezione file/token**
- Finestra Avalonia con picker file, campo libreria PKCS#11, PIN mascherato, scelta formato.
- Per PAdES: viewer PDF integrato e UI per piazzare campi firma visibili (pagina/coordinate/dimensione).
- Acceptance: avvio su Windows e Linux; selezione file funzionante; preview PDF con selezione campo firma.
- Verify: `dotnet run --project src/P7mLinuxToolbox.Gui`.
- Files: ~5. Scope: M.

**Task 12 — Azioni e report**
- Buttons Firma/Verifica/Estrazione/Controfirma; visualizzazione report ETSI (indication, sub-indication, checks).
- Acceptance: azioni richiamano il Core; errori mostrati senza PIN.
- Verify: test ViewModel + prova manuale.
- Files: ~5. Scope: M.

**Task 13 — Documentazione e packaging Linux**
- README con prerequisiti (`opensc`, `pcscd`), `dotnet publish linux-x64`, note su driver token.
- Acceptance: istruzioni testate su una macchina Linux o in WSL.
- Verify: revisione README + publish locale.
- Files: ~3. Scope: S.

**Checkpoint Fase 3**: GUI utilizzabile; documentazione pronta.

### Fase 4 — B-T / B-LT / B-LTA (dopo conferma TSA)

**Task 14 — Timestamp e LTV**
- Config TSA, `AdesBaselineProfile.Timestamped/LongTerm/Archive`, augmenter.
- Acceptance: firme B-T/LT/LTA validate con revocation data.
- Verify: test con TSA di test fornito dall'utente.
- Files: ~5. Scope: M.

**Task 15 — Trust anchors e policy**
- Ancore di fiducia configurabili, policy JSON, esportazione report.
- Acceptance: validazione con trust custom.
- Verify: test `TrustTests`.
- Files: ~5. Scope: M.

## Risks and Mitigations

| Rischio | Impatto | Mitigazione |
|---|---|---|
| SimpleSign è 0.x: API possono cambiare | Medio | Pin versione 0.19.0; Core isola le dipendenze |
| Nessun token reale in sviluppo | Alto | SoftHSM2 con env var; test saltati in modo esplicito |
| BouncyCastle e SimpleSign interpretano CMS diversamente | Medio | Test di interoperabilità su fixture `.p7m` reali |
| SDK 11 con TFM 10 | Basso | Runtime 10 installato; verificare ref pack al primo build |
| GUI Avalonia su Linux richiede librerie native | Medio | Documentare dipendenze e usare `Avalonia.Desktop` |

## Open Questions

- Vedi `docs/spec.md` → Open Questions (TSA, trust, modelli token, lingua GUI).
