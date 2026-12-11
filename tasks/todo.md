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
- [x] **Task 19** — Plugin localization
  - Acceptance: plugins ship their own localized strings (one or more languages, at least one; EN/IT supported by Aruba plugin); host broadcasts language changes so plugin views refresh without restart; missing/invalid locale falls back to the plugin default/key
  - Verify: `PluginLocalizationTests` (7) + full offline suite (203) green; Aruba plugin built with en+it locale and staged in GUI build output for manual EN/IT switch
  - Files: `Core/Abstractions/IPluginLocalization.cs`, `Core/Localization/PluginLocalizer.cs`, `PluginLoader` diagnostics, `MainWindowViewModel` broadcast, Aruba plugin locale/views/viewmodels
- [x] **Task 20** — Config page redesign: separate Signing and TSA, scrollable tabs
  - Acceptance: Config page has `General | Signing | TSA` tabs; Signing exposes `PKCS#11 | PFX | <one tab per plugin>`; PKCS#11 detects plugged smart cards (PC/SC) and keeps a saved ATR-to-driver catalog; PFX keeps a named file list (name + path only, never passwords); TSA keeps the provider catalog editor; every tab scrolls vertically, so no control is unreachable at 800x600 or smaller
  - Verify: `SigningProfileCatalogTests`, `PluginSettingsConfigTests`, full offline suite, manual smoke test at small window size on Linux
  - Files: `src/P7mLinuxToolbox.Gui/Views/ConfigView.axaml`, `Pkcs11ConfigView.axaml`, `PfxConfigView.axaml`, `ViewModels/HomeConfigViewModels.cs`, `ViewModels/SigningConfigViewModels.cs`, `Core/Abstractions/SigningProfileCatalog.cs`, `Gui/Services/*SmartCard*`, localization resources
  - Verified 2026-12-07: tabs, PC/SC + software-token scan, ATR catalog, PFX list, TSA editor and parent-ScrollViewer wrapping all present; `SigningProfileCatalogTests` + `PluginSettingsConfigTests` + `ConfigViewTests` (rendered at 800x600) + full offline suite (188) green; user ran the small-window manual smoke test on Linux — passed.
- [ ] **Task 20b** — TSA config polish and plugin signing-config contracts (pending, needs product decision)
  - Context: some remote services (e.g. ARSS) can timestamp while signing. Today the host uses hash-sign (`IRemoteSigner` returns raw signature bytes) and applies the TSA itself for B-T/LT/LTA; ARSS plugin uses `signhash` (no server-side timestamp). A service-side timestamp applies to "sign the document/container" APIs, which the current contract cannot represent.
  - Decision to take with primary app user (record before implementation):
    1. **Timestamp owner per signing method** — host TSA (current, hash-sign) vs provider timestamps during signing vs none (B-B). Avoid double-timestamping.
    2. **Contract shape** — keep `IRemoteSigner` (hash-sign, host timestamps) as default; add optional capability/contract for provider-signed+timestamped artifacts (e.g. document-sign returning bytes + achieved level / `timestampProvidedByProvider`) so host skips local TSA/container build for that path. Existing plugins unchanged.
    3. **Config/UI** — for level >= B-T show timestamp source: "Host TSA (catalog)" or "Provider" (only if plugin declares capability). Block/warn only when B-T+ requested but no valid source.
    4. **Plugin config scope** — plugin-defined remote-signing config (multiple endpoints, multiple accounts per endpoint, per-account OTP-required flag/flow) without hardcoding provider fields in host.
  - Acceptance: decision recorded in `docs/spec.md`; TSA UX finalized; chosen contract implemented; no double timestamp; secrets never logged/persisted.
  - Verify: contract tests + GUI/ViewModel tests + manual smoke (host-TSA path and provider-timestamped path)
  - Files: `docs/spec.md`, `src/P7mLinuxToolbox.Core/Abstractions/*Plugin*`, `src/P7mLinuxToolbox.Core/*Operations.cs`, `src/P7mLinuxToolbox.Gui/**`; provider-specific work tracked in plugin repo todo

- [x] **Task 21** — External (post-deploy editable) localization resources
  - Acceptance: decision recorded — hybrid: EN/IT stay compiled `.resx`, extra languages (or hot-fixes) load at runtime from JSON in a `locale/` subfolder; translators can update strings without recompiling
  - Verify: decision in `docs/spec.md`; `LocaleOverrideTests` (override wins, missing/malformed fallback, unknown-key behavior, deployed `en.json` parity spot-checks) + full offline suite green; smoke test: drop a JSON in the binary's `locale/`, restart, UI reflects it
  - Files: `docs/spec.md`, `src/P7mLinuxToolbox.Core/Localization/*`, `src/P7mLinuxToolbox.Gui/ViewModels/UiStrings.cs`
  - Verified 2026-12-07: `LocalizationStore` override layer, `locale/en.json` + translator README deployed to every binary output, `LocaleOverrideTests` (7) + full offline suite (195) green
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
- [ ] **Task 26** — EU Trusted List (EUTL/LOTL) consumption for eIDAS trust anchors (opt-in)
  - Context: system trust stores (`ca-certificates` on Linux, Windows cert stores) usually do not contain EU qualified trust-service anchors. eIDAS trust is based on the EC LOTL (signed by EC LOTL-signing certs, used only to verify the LOTL) pointing to national Trusted Lists, which carry QTSP service/CA certificates used as anchors for signature validation.
  - Acceptance: opt-in only, **disabled by default**; a user explicitly enables it (EU/eIDAS mode) before any LOTL/TL fetch or trust use. When enabled, fetch/cache/refresh LOTL + national TLs, extract QTSP CA/service certs, and expose them as selectable trust anchors for verification (without replacing explicit anchors/system roots unless chosen). Clear trust/update policy (source URL(s), cache location, refresh interval, failure/offline behavior, pinned/verified LOTL signer). No silent trust changes; network use is explicit and user-visible.
  - Verify: parsing/selection tests with fixture LOTL/TL data; cache/refresh/failure tests; GUI/CLI opt-in gating tests; manual smoke with a real qualified signature
  - Files: `src/P7mLinuxToolbox.Core/**` (trust-list fetch/parse/cache), `src/P7mLinuxToolbox.Cli/Program.cs`, `src/P7mLinuxToolbox.Gui/**`, `docs/spec.md`, `src/P7mLinuxToolbox.Core/Localization/*`

- [ ] **Task 27** — Plugin-provided timestamping / provider B-T+ support (full scope; incremental)
  - Context: plugins may support timestamping separately (raw RFC 3161 TSR, host embeds) and/or produce provider-signed+timestamped artifacts in one call (e.g. ARSS `pdfsign`/`pkcs7sign` with `tsa_identity`). Hash-sign (`IRemoteSigner`) cannot embed provider timestamps; full-document signing contract is needed for provider-applied timestamps. Must avoid double-timestamping and keep credentials shared by default (ARSS TSR uses user/password only, no OTP).
  - [ ] **27a (small step, no contract bump)** — "Use signing plugin (TSA)" Mode 1 (started)
    - Acceptance: when selected signature plugin also implements `ITimestampPlugin`, CLI/GUI can select "use signing plugin TSA" for B-T/LT/LTA; host obtains TSR from plugin and embeds it during one-go signing (existing host wiring). Same plugin/account by default; no extra TSA config page.
    - Verify: CLI `--tsa-plugin` accepts `signing-plugin` alias (or selected plugin id) + tests; GUI shows option only when applicable + ViewModel tests; manual smoke with Aruba plugin.
    - Files: `src/P7mLinuxToolbox.Cli/Program.cs`, `src/P7mLinuxToolbox.Gui/ViewModels/SignViewModel.cs`, `src/P7mLinuxToolbox.Gui/Views/SignView.axaml`, localization/resources, tests.
  - [ ] **27b (contract bump, additive)** — timestamp/signing capability advertisement
    - Acceptance: add optional capability interface(s) (no breaking change) so plugins declare timestamp mode (`HostEmbedsTsr` vs `ProviderEmbeds`), supported AdES levels per format, companion timestamp plugin id/self, `TimestampUsesSameCredentials` / `SupportsSeparateTimestampCredentials`, supported hash algos; host uses capabilities for UI/validation.
    - Verify: contract/loader tests, existing plugins unchanged.
    - Files: `PluginContracts/Abstractions/*`, `Core/PluginLoader.cs`, docs.
  - [ ] **27c (Mode 2, full-document contract)** — provider-applied timestamp/signature
    - Acceptance: new optional full-document signing contract for providers that can return signed/timestamped artifact in one call (B-T/LT/LTA as supported); host passes requested level and does not add its own TSA when `ProviderEmbeds`; result reports achieved level / timestamp-applied-by-provider.
    - Verify: fake plugin tests + Aruba `pdfsign`/`pkcs7sign` path evaluation; no double timestamp.
    - Files: `PluginContracts/Abstractions/*`, `Core/*Operations*`/facade, CLI/GUI selection.
  - [ ] **27d** — credential override + UX/policy
    - Acceptance: default shared credentials; optional separate timestamp credentials/account when plugin declares support (company case: sign allowed, timestamp different account). No silent auth bypass. Explicit "Signing plugin (TSA)" (host embeds TSR) vs "Provider applies timestamp" (Mode 2) labels.
    - Verify: config/UI tests; secrets never logged/persisted.
  - [ ] **27e** — guards/docs
    - Acceptance: fail fast on conflicting config (provider-applied timestamp + host TSA/URL); B-T+ blocked only when no valid source; decision recorded in docs (ties into Task 20b).
    - Verify: unit tests + manual smoke.
    - Files: `docs/spec.md`, `tasks/plan.md` as needed.

- [ ] **Task 28** — B-LT/B-LTA preflight: gather validation material before signing
  - Context: B-LT/LTA signing can fail at sign time when revocation/cert material is missing or unreachable. SimpleSign collects LT/LTA material internally (`LtvEvidenceCollector` is internal in 0.19), so preflight can reduce failures but cannot guarantee identical embedded material.
  - Acceptance: optional preflight/dry-run gathers signer+chain validation material before `SignAsync`; clear early error when required OCSP/CRL/AIA material cannot be obtained. Shared `IHttpClientProvider` + `IRevocationCache` passed via `LongTermValidationOptions` so signing reuses warmed cache (currently `LongTermValidationOptions(null)`).
  - Details: resolve cert+chain first (PFX may need `X509Chain` build; PKCS#11/plugin already expose chain); use public `ChainRevocationChecker`/revocation primitives to fetch OCSP/CRL; consider cache directory/persistence option; do not consume one-time OTP before actual sign when avoidable; no secrets/cert private material logged.
  - Verify: unit tests with fake revocation endpoints/cache; manual smoke with real LT/LTA signing.
  - Files: `src/P7mLinuxToolbox.Core/*Operations.cs`, `src/P7mLinuxToolbox.Cli/Program.cs`, `src/P7mLinuxToolbox.Gui/**`, `docs/spec.md`.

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
