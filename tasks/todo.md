# Todo: P7mLinuxToolbox

Legenda: `[ ]` da fare Â· `[x]` completato Â· ogni task rimanda a `tasks/plan.md`.

## Fase 0 â€” Fondazione

- [x] **Task 1** â€” Soluzione e progetti (Core, CLI, GUI, Tests) + pacchetti NuGet
  - Acceptance: `dotnet build P7mLinuxToolbox.slnx -c Release` verde
  - Verify: build pulito
  - Files: `P7mLinuxToolbox.slnx`, `Directory.Build.props`, `.gitignore`, 4 `.csproj`
- [x] **Task 2** â€” Contratto pubblico del Core (modelli + `ICadesOperations`)
  - Acceptance: interfacce e record compilati, test con fake
  - Verify: `dotnet test --filter CoreContracts`
  - Files: `src/P7mLinuxToolbox.Core/Abstractions/*`, `tests/.../CoreContractsTests.cs`

### Checkpoint Fondazione
- [x] Build + test verdi; Core indipendente dalla GUI

## Fase 1 â€” CAdES/P7M B-B

- [x] **Task 3** â€” Firma/verifica CAdES B-B con certificato in memoria
  - Acceptance: `.p7m` enveloped validato, policy attiva
  - Verify: `CadesBasicTests`
  - Files: `CadesOperations.cs`, test
- [ ] **Task 4** â€” Estrazione contenuto da busta P7M
  - Acceptance: byte-identico all'originale; errore chiaro se detached
  - Verify: `CadesExtractionTests`
  - Files: `CadesOperations.ExtractAsync`, `CadesExtractionTests.cs`
- [x] **Task 5** â€” Firma con token PKCS#11 (SoftHSM2 opzionale)
  - Acceptance: firma via `Pkcs11Signer` se `P7M_PKCS11_LIBRARY` Ã¨ impostato
  - Verify: `dotnet test --filter Category=Token`
  - Files: `Pkcs11TokenProvider.cs`, `Pkcs11TokenTests.cs`, `README.md`
- [ ] **Task 6** â€” Controfirma CAdES
  - Acceptance: controfirma presente nel report SimpleSign
  - Verify: `CadesCounterSignTests`
  - Files: `CadesOperations.cs`, `CadesCounterSignOptions.cs`, `CadesCounterSignTests.cs`
- [ ] **Task 7** â€” CLI end-to-end
  - Acceptance: `sign â†’ verify â†’ extract â†’ countersign` da riga di comando
  - Verify: script manuale + test parsing
  - Files: `Program.cs`, `CadesCliTests.cs`

### Checkpoint Fase 1
- [x] Ciclo CAdES completo e verde
- [ ] Prova manuale su Linux/WSL con SoftHSM2 o OpenSC (richiede ambiente/token reale)

## Fase 2 â€” PAdES e XAdES B-B

- [ ] **Task 8** â€” PAdES B-B (firma, verifica, firme multiple, campi firma visibili/invisibili)
- [ ] **Task 9** â€” XAdES B-B (firma, verifica, controfirma)
- [ ] **Task 10** â€” Estensione CLI ai nuovi formati

### Checkpoint Fase 2
- [ ] Tutti e tre i formati in B-B funzionanti

## Fase 3 â€” GUI Avalonia

- [ ] **Task 11** â€” Shell GUI, picker file/token, PIN mascherato, viewer PDF + posizionamento campi firma
- [ ] **Task 12** â€” Azioni Firma/Verifica/Estrazione/Controfirma + report
- [ ] **Task 13** â€” README e packaging Linux

### Checkpoint Fase 3
- [ ] GUI utilizzabile e documentata

## Fase 4 â€” B-T / B-LT / B-LTA

- [ ] **Task 14** â€” Timestamp e LTV (richiede URL TSA)
- [ ] **Task 15** â€” Trust anchors e policy

### Checkpoint Finale
- [ ] Tutti i criteri di successo della specifica soddisfatti
