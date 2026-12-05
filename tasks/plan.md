# Implementation Plan: P7mLinuxToolbox

## Overview

Build a cross-platform .NET toolbox (Windows development, Linux target) for signing, countersigning, verifying, and extracting CAdES/P7M, PAdES, and XAdES with keys on PKCS#11 devices. The first increment delivers the full CAdES B-B cycle with token and automated tests; then extends to PAdES/XAdES, Avalonia GUI, and LTV levels.

## Architecture Decisions

- `net10.0` as the single TFM (compatible with SimpleSign and installed SDK 11).
- SimpleSign as ETSI engine: avoid reimplementing CAdES/XAdES/PAdES on top of BouncyCastle CMS alone.
- `SimpleSign.Signers.Pkcs11` for hardware (user choice): no custom Pkcs11Interop adapter.
- BouncyCastle limited to legacy `.p7m` extraction/inspection.
- Core API as facade: CLI and GUI depend only on Core, not third-party packages.
- Vertical slicing: each task delivers a usable path (sign ? verify ? extract ? countersign).

## Dependency Graph

```
Foundation (solution, projects, models)
        ?
        ??? CAdES B-B (sign/verify with in-memory cert)
        ?        ??? P7M extraction (SimpleSign/BouncyCastle as needed)
        ?        ??? PKCS#11 token (SimpleSign.Signers.Pkcs11 + SoftHSM2)
        ?        ??? CAdES countersignature
        ?        ??? CLI end-to-end
        ?
        ??? PAdES B-B ??? CLI
        ??? XAdES B-B ??? CLI
        ?
        ??? Avalonia GUI (uses Core facade)
        ?
        ??? B-T / B-LT / B-LTA (TSA, OCSP/CRL, trust anchors)
```

## Task List

### Phase 0 ? Foundation

**Task 1 ? Solution and projects**
- Create `P7mLinuxToolbox.slnx`, Core/CLI/GUI/Tests projects, `Directory.Build.props`, `.gitignore`.
- Add packages: SimpleSign.CAdES 0.19.0, SimpleSign.Signers.Pkcs11 0.19.0, BouncyCastle.Cryptography 2.7.0, xUnit.
- Acceptance: `dotnet build` green with all four projects.
- Verify: `dotnet build P7mLinuxToolbox.slnx -c Release`.
- Files: ~8. Scope: M.

**Task 2 ? Core public contract**
- Models/records: `CadesSignOptions`, `CadesSignResult`, `ValidationReport`, `AdesLevel`, `SignerValidationResult`, `Pkcs11SignerSpec`.
- Interface `ICadesOperations` with `SignAsync`, `VerifyAsync`, `ExtractAsync`, `CounterSignAsync`; `IPkcs11TokenProvider.ListAsync`.
- Acceptance: interfaces compiled and tested with in-memory fake.
- Verify: `dotnet test --filter CoreContracts`.
- Files: ~6. Scope: M.

**Foundation Checkpoint**: build + tests green; no GUI dependency in Core.

### Phase 1 ? CAdES/P7M B-B (first working increment)

**Task 3 ? CAdES B-B sign and verify with in-memory certificate**
- Implement `CadesOperations.SignAsync` (enveloped `.p7m` and detached `.p7s`) and `VerifyAsync` via `CadesSignatureValidator`.
- Acceptance: B-B signature validated; content unchanged; SHA-1/weak keys rejected per SimpleSign policy.
- Verify: xUnit tests `CadesBasicTests`.
- Files: ~4. Scope: M.

**Task 4 ? Extract content from P7M envelope**
- `ExtractAsync` via SimpleSign `ExtractContent` (BouncyCastle fallback only if needed for legacy fixtures).
- Acceptance: byte-identical to original; clear error if signature is detached.
- Verify: `CadesExtractionTests`.
- Files: ~3. Scope: S.

**Task 5 ? Sign with PKCS#11 token**
- `Pkcs11TokenProvider` using `Pkcs11Signer.ListTokens`; sign via `CadesOperations` + `Pkcs11SignerSpec`.
- Acceptance: if `P7M_PKCS11_LIBRARY`/`PIN` are set, sign via SoftHSM2; otherwise test passes with explicit message.
- Verify: `dotnet test --filter Category=Token` (with SoftHSM2) or controlled guard.
- Files: ~4. Scope: M.

**Task 6 ? CAdES countersignature**
- `CounterSignAsync` via `CadesSigner.CounterSign(p7m, signerIndex)` with same token/cert signer.
- Acceptance: countersignature appears in SimpleSign validation report.
- Verify: `CadesCounterSignTests`.
- Files: ~3. Scope: S.

**Task 7 ? CLI end-to-end**
- Commands `sign`, `verify`, `extract`, `countersign`, `tokens`; optional JSON output for `verify`.
- Acceptance: sign?verify?extract?countersign sequence from command line with test certificate.
- Verify: `dotnet run -- ...` script + argument parsing tests.
- Files: ~6. Scope: M.

**Phase 1 Checkpoint**: complete CAdES cycle; `dotnet test` green; manual test on Linux with SoftHSM2/OpenSC.

### Phase 2 ? PAdES and XAdES B-B

**Task 8 — PAdES B-B**
- `PadesOperations` (using `SimpleSign.PAdES` 0.19.0): sign PDF, verify with `PdfSignatureValidator`, list existing AcroForm signature fields, and append sequential signatures for countersign.
- Support invisible signatures and visible signatures with text (signer/date/reason/location) + optional image bytes (PNG/handwritten stroke export), placed either by explicit coordinates (page/X/Y/width/height) or into an existing empty signature field.
- Acceptance: valid signed PDF (invisible, coordinate box, image, and existing field); adding a second signature does not invalidate the first.
- Verify: `PadesBasicTests`.
- Files: ~5. Scope: M.

**Task 9 ? XAdES B-B**
- `XadesOperations`: sign XML, verify, `XadesSigner.CounterSign`.
- Acceptance: signed XML validated; countersignature reported in result.
- Verify: `XadesBasicTests`.
- Files: ~4. Scope: M.

**Task 10 — Extend CLI to new formats**
- Commands `pades sign|verify|fields`, `xades sign|verify`, unified token options, plus PAdES flags for `--page`, `--rect`/`--x/--y/--width/--height`, `--field-name`, `--reason`, `--location`, `--image`.
- Acceptance: CLI handles all three formats with same token options.
- Verify: CLI end-to-end tests.
- Files: ~4. Scope: M.

**Task 16 — External signature plugin host (external repo, provider-agnostic)**
- Host-only contracts in Core: `ISignaturePlugin`, `IRemoteSigner`, `RemoteSignRequest`, `PluginPromptHandler` (OTP/login), `ISignaturePluginViewProvider` (plugin-owned GUI), `PluginLoader`, `RemoteSignerAdapter`; accept `IRemoteSigner` in CAdES/PAdES/XAdES sign/countersign options.
- No provider code in this repo; each provider lives in its own repository and consumes the host contract over HTTPS.
- Acceptance: fake in-memory plugin signs all three formats; OTP-via-prompt flow covered by tests.
- Verify: `PluginSystemTests`, `PluginOtpTests`.
- Files: ~8 (+ `templates/plugin/` skeleton). Scope: M.

**Phase 2 Checkpoint**: all three formats in B-B, sign/verify/countersign working.

### Phase 3 ? Avalonia GUI

**Task 11 — GUI shell and file/token selection**
- Avalonia window with file picker, PKCS#11 library field, masked PIN, format selection, and language switcher.
- For PAdES: native Avalonia bitmap PDF viewer + `Canvas` overlay to drag-place signature boxes, select existing AcroForm fields, enter manual coordinates, or draw a handwritten signature image via mouse/touchscreen.
- Acceptance: starts on Windows and Linux; file selection works; PDF preview supports box placement, existing field selection, and freehand signature drawing.
- Verify: `dotnet run --project src/P7mLinuxToolbox.Gui`.
- Files: ~6. Scope: M.

**Task 12 ? Actions and report**
- Sign/Verify/Extract/Countersign buttons; ETSI report view (indication, sub-indication, checks).
- Acceptance: actions call Core; errors shown without PIN.
- Verify: ViewModel tests + manual test.
- Files: ~5. Scope: M.

**Task 13 ? Documentation and Linux packaging**
- README with prerequisites (`opensc`, `pcscd`), `dotnet publish linux-x64`, token driver notes.
- Acceptance: instructions tested on Linux machine or WSL.
- Verify: README review + local publish.
- Files: ~3. Scope: S.

**Task 17 — GUI polish and UX hardening**
- Start after functional consolidation (CAdES visible-image semantics, PKCS#11 slot/cert selection, and sign/verify/extract/countersign edge cases from Linux testing).
- Pass over the Avalonia UI: layout/spacing/typography, empty/loading/error states, file-type and status messaging, keyboard/focus/accessibility, preview/placement ergonomics.
- All new user-facing strings via `.resx`; default English, Italian sample maintained.
- Acceptance: coherent GUI on Windows and Linux; no functional regressions; key actions have clear status/errors.
- Verify: existing GUI/ViewModel tests green + manual smoke test on Windows and Linux.
- Files: ~6. Scope: M.

**Task 18 — External signature plugin support (first remote provider)**
- Build the first concrete provider plugin on the Task 16 host contract (`IRemoteSigner`, `PluginPromptHandler`, `ISignaturePluginViewProvider`) in a separate repository/package; keep provider secrets out of this repo.
- CLI: plugin discovery/selection, console login/OTP prompt, and `sign`/`countersign` through `IRemoteSigner` for CAdES/PAdES/XAdES; endpoint/config supplied via CLI/config/env, never logged.
- GUI: plugin contributes dialog/controls to the existing window via `ISignaturePluginViewProvider` (no wholesale UI rewrite); login/OTP prompt shown in-host; plugin status/errors surfaced in the shell status bar.
- Acceptance: plugin discovered and usable from both CLI and GUI; a fake remote-signing service signs all three formats in tests; GUI controls open/close cleanly; no PIN/OTP in logs.
- Verify: `PluginSystemTests`, `PluginOtpTests`, CLI end-to-end test, GUI smoke test.
- Files: ~8 host/CLI/GUI + external plugin repo; `templates/plugin/` docs updated. Scope: L.

**Task 19 — Plugin localization**
- External plugins need their own localized strings (Italian at minimum): define how a plugin ships translations (`.resx`/satellite assemblies in the plugin DLL vs. host-provided lookup) and how the host refreshes plugin views on language switch.
- Acceptance: plugin sign + settings views render in the active language; switching EN/IT updates them without restart.
- Verify: GUI/ViewModel tests under `it` culture + manual EN/IT switch with a plugin loaded.
- Files: Core contract additions, `UiStrings`/refresh hook, `templates/plugin/` docs, external plugin repos. Scope: M.

**Task 20 — Config page redesign: Signing / TSA split**
- The flat Config page mixes signing inputs, plugin sections and the TSA catalog. Split it into `General | Signing | TSA`; Signing gets `PKCS#11 | PFX | <plugin>` tabs (one per `IPluginSettingsViewProvider`).
- PKCS#11: detect connected smart cards through PC/SC (`PCSC` package) because PKCS#11 exposes no ATR; keep a persisted catalog of ATR -> friendly name -> driver. PFX: keep a named list of files (display name + path only; never passwords).
- Acceptance: all three sections and inner signing tabs render; each tab scrolls vertically and stays reachable at 800x600 or smaller; card and PFX profiles survive restart.
- Verify: `SigningProfileCatalogTests`, `ConfigViewTests`, `PluginSettingsConfigTests`, full offline suite, manual smoke test at small window size on Linux.
- Files: `src/P7mLinuxToolbox.Gui/Views/ConfigView.axaml`, `Pkcs11ConfigView.axaml`, `PfxConfigView.axaml`, `ViewModels/SigningConfigViewModels.cs`, `Core/Abstractions/SigningProfileCatalog.cs`, `Gui/Services/*SmartCard*`. Scope: M.

**Task 21 — External (post-deploy editable) localization resources**
- Decide whether UI strings stay compiled (`.resx`/satellite assemblies) or move to an external editable format (JSON/XML beside the binary) that translators can update without recompiling; record the decision.
- Candidate Avalonia libraries to evaluate: `Jeek.Avalonia.Localization` and `DynamicLocalization.Avalonia`. Target model: load the active locale at runtime from an external folder such as `locale/it.json`.
- Evaluation criteria: Avalonia 12 compatibility, runtime language switching, JSON support, maintenance/activity, license compatibility, and packaging impact.
- Acceptance: decision recorded in `docs/spec.md`; if external, editing the file changes the UI after restart.
- Verify: spec review + (if external) edit-file smoke test.
- Files: `docs/spec.md`, `src/P7mLinuxToolbox.Core/Localization/*`, `UiStrings.cs`. Scope: S.

**Task 22 — Plugin packaging rules and MVVM Toolkit migration (0.3.0)**
- Enforce plugin/host version equality using informational versions (ignore `+build` metadata) and report mismatches through `PluginLoadDiagnostic`.
- Load `plugins/<plugin-id>/*.dll` in one collectible `AssemblyLoadContext` per folder; resolve `P7mLinuxToolbox.Core`, `Avalonia*`, `CommunityToolkit.Mvvm` and BCL/runtime from the host, private dependencies from the plugin folder, then fall back to the host application.
- Migrate host, template, and external plugin view models from the hand-rolled base/commands to `CommunityToolkit.Mvvm` 8.4.2.
- Acceptance: matching plugin loads from a subfolder; mismatched version is discarded with a diagnostic; host builds/tests green; template and satellite docs updated.
- Verify: `PluginSystemTests` (version normalization, subfolder load, mismatch discard) and the full host/plugin suites.
- Files: `PluginLoader.cs`, GUI/template/plugin view models, `README.md`, `docs/spec.md`, `templates/plugin/README.md`. Scope: M.

**Task 23 — Tag-triggered release assets**
- Reusable packaging scripts (`scripts/package-release.sh`) reproduce the 0.3.0 assets locally:
  host builds CLI+GUI archives for `linux-x64`/`win-x64` (framework-dependent and self-contained)
  plus `SHA256SUMS.txt`; the plugin builds the `plugins/<plugin-id>/` zip plus `SHA256SUMS.txt`.
- A `release` job in each repo's `.github/workflows/build.yml` runs on `v*` tags and attaches
  the script output to a GitHub Release. Host NuGet publishing stays in the `publish` job.
- Acceptance: next `v*` tag push produces a GitHub Release with the expected assets attached.
- Verify: `scripts/package-release.sh <version>` output checksums pass and the packaged CLI
  discovers the plugin; CI release job observed on the next tag.
- Files: `scripts/package-release.sh` (both repos), `.github/workflows/build.yml` (both repos), `README.md` (both repos). Scope: S.

**Task 24 — GUI branding: app icon, startup banner, theme-aware top-bar logo**
- Source or create suitably licensed artwork (original or MIT/CC0-compatible; no third-party
  copyrighted assets): an app/window icon, a Home (startup) banner, and a compact top-bar logo
  with separate Light and Dark variants.
- Ship the files under `src/P7mLinuxToolbox.Gui/Assets/` as `AvaloniaResource`; set the window
  icon, show the banner on the Home view, and place the logo in the `MainWindow` top bar,
  switching variants with the Fluent theme (actual theme variant), with a sensible default while
  following the system theme.
- Acceptance: icon shows on the window and packaged builds; banner visible on startup/Home;
  top-bar logo legible in both Light and Dark themes on Windows and Linux.
- Verify: manual smoke test on Windows and Linux x light/dark, plus GUI/ViewModel tests green.
- Files: `src/P7mLinuxToolbox.Gui/Assets/**`, `MainWindow.axaml`, `Views/HomeView.axaml`,
  `App.axaml`, GUI `csproj`. Scope: S.

**Task 25 — Runtime Light/Dark theme switch and persisted UI preferences**
- Add a localized top-bar toggle for the active theme; apply the change immediately through `Application.RequestedThemeVariant`.
- Persist the selected theme and language in `gui-settings.json` under `%APPDATA%/P7mLinuxToolbox` (Windows) or `~/.config/P7mLinuxToolbox` (Linux), and restore them when the main window is created.
- Keep the system theme and English until the user makes an explicit choice; once chosen, launch with the saved Light or Dark variant and language.
- Acceptance: toggle changes the whole shell and branding immediately; restart restores the saved theme and language; no unlocalized UI text.
- Verify: `ThemeSwitchTests` cover save/load, runtime switching, and launch behavior; full offline suite green.
- Files: `src/P7mLinuxToolbox.Gui/MainWindow.axaml(.cs)`, `GuiSettingsStore.cs`, `MainWindowViewModel.cs`, localization resources, `UiStrings.cs`, tests. Scope: S.

**Phase 3 Checkpoint**: GUI usable, documented, polished, and an external signature plugin reachable from CLI and GUI.

### Phase 4 ? B-T / B-LT / B-LTA (after TSA confirmation)

**Task 14 — B-T/LT/LTA timestamps and user-configurable TSA catalog**
- Add a TSA catalog persisted as JSON under `%APPDATA%/P7mLinuxToolbox` (Windows) or `~/.config/P7mLinuxToolbox` (Linux); seed it with FreeTSA and a clear statement that it is not eIDAS-qualified and gives no legal presumption.
- Add TSA options to CAdES/PAdES/XAdES sign/countersign contracts and map `AdesLevel.TimestampedT/LongTermLt/ArchiveLta` to `AdesBaselineProfile.Timestamped/LongTerm/Archive` via `TimestampOptions(Uri)`.
- CLI: `--tsa <id-or-url>` plus a `tsa list` command; GUI Config page: add/edit/remove/select TSAs with localized non-qualified warning.
- Network-dependent TSA tests use `[Trait("Category","Tsa")]` and require `P7M_TSA_URL`; default CI/dev filter excludes them like Token tests.
- Acceptance: B-T/LT/LTA signatures validated; default offline suite green; opt-in real-TSA smoke test passes; no PIN/API secret logged.
- Verify: `dotnet test --filter "Category!=Token&Category!=Tsa"` offline; opt-in `Category=Tsa` with `P7M_TSA_URL`.
- Files: ~10. Scope: L.
- Deferred: paid/eIDAS-qualified TSA authentication is separate plugin territory, not the `ISignaturePlugin` signing contract.

**Task 15 — Trust anchors and policy (minimal, offline)**
- Core `ValidationPolicy.Name` (`basic-signatures; revocation=off`) reported as `ValidationReport.PolicyName` by all verify operations; no revocation/validation-policy change.
- CLI: `--trust-system` opt-in flag (default off) plus `--report <file.json>` export for all three `verify` commands; JSON includes indication, policy, trust flags, and anchor count.
- Acceptance: custom anchor trusts self-signed cert; without anchor the chain is untrusted; system roots off by default.
- Verify: `TrustPolicyTests` (offline).
- Files: ~8. Scope: M.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| SimpleSign is 0.x: APIs may change | Medium | Pin version 0.19.0; Core isolates dependencies |
| No real token in development | High | SoftHSM2 with env var; tests explicitly skipped |
| BouncyCastle and SimpleSign interpret CMS differently | Medium | Interoperability tests on real `.p7m` fixtures |
| SDK 11 with TFM 10 | Low | Runtime 10 installed; verify ref pack at first build |
| Avalonia GUI on Linux requires native libs | Medium | Document dependencies and use `Avalonia.Desktop` |

## Open Questions

- See `docs/spec.md` ? Open Questions (TSA, trust, token models, GUI languages, PAdES visible fields).
