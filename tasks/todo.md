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
- [x] Manual test on Linux/WSL with SoftHSM2 or OpenSC (requires real environment/token)

## Phase 2 ? PAdES and XAdES B-B

- [x] **Task 8** — PAdES B-B (sign, verify, sequential signatures, visible text+image/invisible, coordinates & existing AcroForm fields)
- [x] **Task 9** — XAdES B-B (sign, verify, countersign)
- [x] **Task 10** — Extend CLI to PAdES/XAdES (including coordinate/field/image flags)
- [x] **Task 16** — External signature plugin host (contracts, PluginLoader, OTP prompt, plugin GUI hook; provider code lives in an external repo)

### Phase 2 Checkpoint
- [x] All three formats working in B-B

## Phase 3 ? Avalonia GUI

- [x] **Task 11** — GUI shell, file/token picker, masked PIN, native bitmap PDF viewer + Canvas box placement + freehand mouse/touch signature pad
- [x] **Task 12** ? Sign/Verify/Extract/Countersign actions + report
- [x] **Task 13** ? README and Linux packaging

- [ ] **Task 17** — GUI polish and UX hardening (after functional consolidation)
  - Acceptance: coherent layout/status/errors on Windows/Linux; keyboard/focus/accessibility pass; new strings localized
  - Verify: GUI/ViewModel tests green + manual smoke test on Windows and Linux
  - Files: `src/P7mLinuxToolbox.Gui/**`, `src/P7mLinuxToolbox.Core/Localization/*`
- [ ] **Task 18** — External signature plugin support (first remote provider, CLI + GUI)
  - Acceptance: plugin discovered from CLI and GUI; login/OTP prompt works in both; sign/countersign via `IRemoteSigner` for CAdES/PAdES/XAdES; GUI adds its own dialog/controls to the current UI; secrets never logged
  - Verify: `PluginSystemTests`, `PluginOtpTests`, CLI end-to-end + GUI smoke test
  - Files: host wiring in `src/P7mLinuxToolbox.Cli/**`, `src/P7mLinuxToolbox.Gui/**`, external plugin repo + `templates/plugin/` docs
- [ ] **Task 19** — Plugin localization
  - Acceptance: plugins ship their own localized strings (IT at minimum); host Config/Sign pages show plugin strings in the active language; language switch refreshes plugin views without restart
  - Verify: GUI/ViewModel tests under `it` culture + manual EN/IT switch with a plugin loaded
  - Files: Core contract additions, `UiStrings`/refresh hook, `templates/plugin/` docs, external plugin repos
- [x] **Task 20** — Config page redesign: General/Signing structure, scrollable tabs (signing side completed)
  - Acceptance: Config page has `General | Signing | TSA` tabs; Signing exposes `PKCS#11 | PFX | <one tab per plugin>`; PKCS#11 detects plugged smart cards (PC/SC) and keeps a saved ATR-to-driver catalog; PFX keeps a named file list (name + path only, never passwords); every signing tab scrolls vertically, so no control is unreachable at 800x600 or smaller
  - Verify: `SigningProfileCatalogTests`, `PluginSettingsConfigTests`, full offline suite, manual smoke test at small window size on Linux
  - Files: `src/P7mLinuxToolbox.Gui/Views/ConfigView.axaml`, `Pkcs11ConfigView.axaml`, `PfxConfigView.axaml`, `ViewModels/HomeConfigViewModels.cs`, `ViewModels/SigningConfigViewModels.cs`, `Core/Abstractions/SigningProfileCatalog.cs`, `Gui/Services/*SmartCard*`, localization resources
  - Note: TSA tab/catalog editor exists; remaining TSA/plugin-config work is tracked in Task 20b.
- [ ] **Task 20b** — TSA config polish and plugin signing-config contracts (pending)
  - Acceptance: TSA config UX is finalized (scrolling/validation/edge cases as needed); plugin config contract supports plugin-defined remote-signing configuration without hardcoding provider fields in the host (candidate needs: multiple endpoints, multiple accounts per endpoint, per-account OTP-required flag/flow). Contract decision recorded before implementation.
  - Verify: contract tests + GUI/ViewModel tests + manual smoke test
  - Files: `src/P7mLinuxToolbox.Core/Abstractions/*Plugin*`, `src/P7mLinuxToolbox.Gui/**`; plugin implementation tracked in the plugin repo's own todo (not in this repo)

- [ ] **Task 21** — External (post-deploy editable) localization resources
  - Acceptance: decision recorded — keep compiled `.resx`/satellite assemblies or move to external editable files (JSON/XML beside the binary); translators can update strings without recompiling
  - Verify: decision in `docs/spec.md`; if external, edit-file smoke test (change string, restart, UI reflects it)
  - Files: `docs/spec.md`, `src/P7mLinuxToolbox.Core/Localization/*`, `src/P7mLinuxToolbox.Gui/ViewModels/UiStrings.cs`
- [x] **Task 22** — Plugin packaging rules and MVVM Toolkit migration (0.3.0)
  - Acceptance: plugin version must equal host (`+build` ignored); per-plugin folder load context; host-owned assemblies from host, private deps from folder; host/template/plugin view models on `CommunityToolkit.Mvvm`
  - Verify: `PluginSystemTests` (version normalize, subfolder load, mismatch discard) + full host/plugin suites
- [x] **Task 23** — Tag-triggered release assets
  - Acceptance: pushing a `v*` tag produces a GitHub Release with the expected assets (host: 4 CLI+GUI archives + checksums; plugin: `plugins/<plugin-id>/` zip + checksums)
  - Verify: `scripts/package-release.sh <version>` checksums pass + packaged CLI discovers the plugin; CI `release` job observed on the next tag
  - Verified 2026-12-05: `v0.3.0` CI run 47302008299 succeeded; GitHub Release has the 4 archives + `SHA256SUMS.txt`
- [x] **Task 24** — GUI branding: app icon, startup banner, theme-aware top-bar logo
  - Acceptance: suitably licensed icon/banner/logo (Light + Dark variants) shipped under `Gui/Assets/`; icon on window and packages, banner on Home, logo in top bar switching with the theme
  - Verify: manual smoke test on Windows and Linux x light/dark + GUI/ViewModel tests green
  - Implemented: original MIT-licensed P7m/signature/seal artwork; Light = beige + red, Dark = graphite + cyan; the Home banner reuses the top-bar lockup instead of a separate watermark; `BrandingTests` cover embedded assets and theme switching
- [x] **Task 25** — Runtime Light/Dark theme switch and language persistence
  - Acceptance: top-bar toggle changes the active theme immediately; theme and selected language are saved in `gui-settings.json` and restored at launch; labels are localized
  - Verify: `ThemeSwitchTests` + full offline suite green
  - Files: `MainWindow.axaml(.cs)`, `GuiSettingsStore.cs`, `MainWindowViewModel.cs`, localization resources, tests

### Phase 3 Checkpoint
- [ ] GUI usable, documented, polished, and an external signature plugin reachable from CLI and GUI

## Phase 4 ? B-T / B-LT / B-LTA

- [x] **Task 14** — B-T/LT/LTA timestamps + user-configurable TSA catalog
  - Acceptance: B-T/LT/LTA signatures validated; TSA catalog JSON under AppData/.config seeded with FreeTSA plus explicit non-qualified warning; CLI/GUI select a saved TSA; paid TSA auth deferred as separate plugin territory
  - Verify: offline default with `--filter "Category!=Token&Category!=Tsa"`; opt-in network test via `P7M_TSA_URL` + `Category=Tsa`
  - Files: Core TSA config/options, CLI `--tsa`, GUI Config page, localization, tests ? Timestamp and LTV (requires TSA URL)
  - Hardening: catalog saves use unique temp files plus bounded retry, so parallel savers (GUI/CLI/tests, same or other processes) never collide on Windows replace
- [x] **Task 15** — Trust anchors and policy (minimal: `--trust-system` opt-in, `--report` JSON export with policy name, offline `TrustPolicyTests`; no revocation/validation-policy change)

### Final Checkpoint
- [ ] All spec success criteria satisfied
