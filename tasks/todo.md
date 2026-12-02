# Todo: P7mLinuxToolbox

Legenda: `[ ]` da fare · `[x]` completato · ogni task rimanda a `tasks/plan.md`.

## Fase 0 — Fondazione

- [x] **Task 1** — Soluzione e progetti (Core, CLI, GUI, Tests) + pacchetti NuGet
  - Acceptance: `dotnet build P7mLinuxToolbox.slnx -c Release` verde
  - Verify: build pulito
  - Files: `P7mLinuxToolbox.slnx`, `Directory.Build.props`, `.gitignore`, 4 `.csproj`
- [x] **Task 2** — Contratto pubblico del Core (modelli + `ICadesOperations`)
  - Acceptance: interfacce e record compilati, test con fake
  - Verify: `dotnet test --filter CoreContracts`
  - Files: `src/P7mLinuxToolbox.Core/Abstractions/*`, `tests/.../CoreContractsTests.cs`

### Checkpoint Fondazione
- [x] Build + test verdi; Core indipendente dalla GUI

## Fase 1 — CAdES/P7M B-B

- [x] **Task 3** — Firma/verifica CAdES B-B con certificato in memoria
  - Acceptance: `.p7m` enveloped validato, policy attiva
  - Verify: `CadesBasicTests`
  - Files: `CadesOperations.cs`, test
- [ ] **Task 4** — Estrazione contenuto da busta P7M
  - Acceptance: byte-identico all'originale; errore chiaro se detached
  - Verify: `CadesExtractionTests`
  - Files: `P7mContentExtractor.cs`, test
- [x] **Task 5** — Firma con token PKCS#11 (SoftHSM2 opzionale)
  - Acceptance: firma via `Pkcs11Signer` se `P7M_PKCS11_LIBRARY` è impostato
  - Verify: `dotnet test --filter Category=Token`
  - Files: `Pkcs11TokenProvider.cs`, `Pkcs11TokenTests.cs`, `README.md`
- [ ] **Task 6** — Controfirma CAdES
  - Acceptance: controfirma presente nel report SimpleSign
  - Verify: `CadesCounterSignTests`
  - Files: estensione `CadesOperations.cs`, test
- [ ] **Task 7** — CLI end-to-end
  - Acceptance: `sign → verify → extract → countersign` da riga di comando
  - Verify: script manuale + test parsing
  - Files: `Program.cs`, comandi, test

### Checkpoint Fase 1
- [ ] Ciclo CAdES completo e verde
- [ ] Prova manuale su Linux/WSL con SoftHSM2 o OpenSC

## Fase 2 — PAdES e XAdES B-B

- [ ] **Task 8** — PAdES B-B (firma, verifica, firme multiple, campi firma visibili/invisibili)
- [ ] **Task 9** — XAdES B-B (firma, verifica, controfirma)
- [ ] **Task 10** — Estensione CLI ai nuovi formati

### Checkpoint Fase 2
- [ ] Tutti e tre i formati in B-B funzionanti

## Fase 3 — GUI Avalonia

- [ ] **Task 11** — Shell GUI, picker file/token, PIN mascherato, viewer PDF + posizionamento campi firma
- [ ] **Task 12** — Azioni Firma/Verifica/Estrazione/Controfirma + report
- [ ] **Task 13** — README e packaging Linux

### Checkpoint Fase 3
- [ ] GUI utilizzabile e documentata

## Fase 4 — B-T / B-LT / B-LTA

- [ ] **Task 14** — Timestamp e LTV (richiede URL TSA)
- [ ] **Task 15** — Trust anchors e policy

### Checkpoint Finale
- [ ] Tutti i criteri di successo della specifica soddisfatti
