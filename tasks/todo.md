# Todo: P7mLinuxToolbox

Legend: `[ ]` to do ? `[x]` done ? each task refers to `tasks/plan.md`.

## Phase 0 ? Foundation

- [x] **Task 1** ? Solution and projects (Core, CLI, GUI, Tests) + NuGet packages
  - Acceptance: `dotnet build P7mLinuxToolbox.slnx -c Release` is green
  - Verify: clean build
  - Files: `P7mLinuxToolbox.slnx`, `Directory.Build.props`, `.gitignore`, 4 `.csproj`
- [x] **Task 2** ? Core public contract (models + `ICadesOperations`)
  - Acceptance: interfaces and records compile, fake-based tests
  - Verify: `dotnet test --filter CoreContracts`
  - Files: `src/P7mLinuxToolbox.Core/Abstractions/*`, `tests/.../CoreContractsTests.cs`

### Foundation Checkpoint
- [x] Build + tests green; Core independent from GUI

## Phase 1 ? CAdES/P7M B-B

- [x] **Task 3** ? CAdES B-B sign/verify with in-memory certificate
  - Acceptance: enveloped `.p7m` validated, active policy
  - Verify: `CadesBasicTests`
  - Files: `CadesOperations.cs`, tests
- [x] **Task 4** ? Extract content from P7M envelope
  - Acceptance: byte-identical to original; clear error if detached
  - Verify: `CadesExtractionTests`
  - Files: `CadesOperations.ExtractAsync`, `CadesExtractionTests.cs`
- [x] **Task 5** ? Sign with PKCS#11 token (optional SoftHSM2)
  - Acceptance: signs via `Pkcs11Signer` when `P7M_PKCS11_LIBRARY` is set
  - Verify: `dotnet test --filter Category=Token`
  - Files: `Pkcs11TokenProvider.cs`, `Pkcs11TokenTests.cs`, `README.md`
- [x] **Task 6** ? CAdES countersignature
  - Acceptance: countersignature present in SimpleSign report
  - Verify: `CadesCounterSignTests`
  - Files: `CadesOperations.cs`, `CadesCounterSignOptions.cs`, `CadesCounterSignTests.cs`
- [x] **Task 7** ? CLI end-to-end
  - Acceptance: `sign ? verify ? extract ? countersign` from command line
  - Verify: manual script + parsing tests
  - Files: `Program.cs`, `CadesCliTests.cs`

### Phase 1 Checkpoint
- [x] Complete CAdES cycle green
- [ ] Manual test on Linux/WSL with SoftHSM2 or OpenSC (requires real environment/token)

## Phase 2 ? PAdES and XAdES B-B

- [x] **Task 8** — PAdES B-B (sign, verify, sequential signatures, visible text+image/invisible, coordinates & existing AcroForm fields)
- [x] **Task 9** — XAdES B-B (sign, verify, countersign)
- [x] **Task 10** — Extend CLI to PAdES/XAdES (including coordinate/field/image flags)
- [x] **Task 16** — External signature plugin host (contracts, PluginLoader, OTP prompt, plugin GUI hook; ArubaSign lives in an external repo)

### Phase 2 Checkpoint
- [ ] All three formats working in B-B

## Phase 3 ? Avalonia GUI

- [x] **Task 11** — GUI shell, file/token picker, masked PIN, native bitmap PDF viewer + Canvas box placement + freehand mouse/touch signature pad
- [ ] **Task 12** ? Sign/Verify/Extract/Countersign actions + report
- [ ] **Task 13** ? README and Linux packaging

### Phase 3 Checkpoint
- [ ] GUI usable and documented

## Phase 4 ? B-T / B-LT / B-LTA

- [ ] **Task 14** ? Timestamp and LTV (requires TSA URL)
- [ ] **Task 15** ? Trust anchors and policy

### Final Checkpoint
- [ ] All spec success criteria satisfied
