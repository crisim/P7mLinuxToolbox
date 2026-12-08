# Spec: P7mLinuxToolbox

## Objective

Cross-platform .NET toolbox for managing **CAdES/P7M**, **PAdES**, and **XAdES** envelopes with signing on hardware devices (token/smart card/HSM via PKCS#11).

Target user: anyone working on Linux with electronic signatures who needs to sign, countersign, verify, and extract the original document from an envelope. Development on Windows, **Linux production target**.

Expected outcome: a reusable library + a CLI + an Avalonia GUI, with a working first increment backed by automated tests.

### Assumptions (correct now if wrong)

1. Target framework `net10.0` (LTS, cross-platform); local SDK is 11.0.100 with runtime 10.0.15 installed.
2. Project/assembly/package name: `P7mLinuxToolbox`; folder remains `D:\repos\Pcks11LinuxToolbox`.
3. CAdES/XAdES/PAdES engine: **SimpleSign 0.19.0** (MIT, net8/net10, ETSI EN 319 122/132/142).
4. Token access: **`SimpleSign.Signers.Pkcs11`** package (uses vendor PKCS#11 driver; no Pkcs11Interop, confirmed choice).
5. BouncyCastle.Cryptography remains as an **interoperability layer** for legacy `.p7m` content extraction/inspection (initial idea remains useful, but we do not reimplement ETSI standards from scratch).
6. GUI: **Avalonia 12.x** (Windows + Linux + macOS). PAdES requires PDF viewing and visible signature field placement.
7. First increment: **CAdES B-B / P7M** only (sign, verify, extract, countersign). Timestamp/LTV (B-T/B-LT/B-LTA) are a later phase.
8. Without a configured TSA, signatures are **B-B** (no timestamp): conservative and testable offline.
9. PAdES countersignature is modeled as **subsequent signatures in the same PDF** (usual format semantics), not as CMS `counterSignature` attribute.
10. **External signature plugins**: this repository defines only the host contract (`ISignaturePlugin`, `IRemoteSigner`, `PluginPromptHandler`, `ISignaturePluginViewProvider`, `IPluginSettingsViewProvider`) plus `PluginLoader` discovery. No provider implementation lives here; each provider is a separate repository/package. Interactive login/OTP goes through the host prompt callback (CLI console, GUI dialog) or the plugin's own configuration view. Non-secret connection settings (endpoint, tenant/domain, certificate id) are contributed to the host Config page via `IPluginSettingsViewProvider`; the plugin owns their persistence.
    - **Packaging rules (0.3.0)**: the plugin informational version must exactly match `P7mLinuxToolbox.Core` (build metadata after `+` ignored); mismatches are discarded with a `PluginLoadDiagnostic`.
    - Each plugin is deployed in `plugins/<plugin-id>/` (loose top-level DLLs remain supported for compatibility).
    - One collectible `AssemblyLoadContext` per plugin folder. Host-owned assemblies (`P7mLinuxToolbox.Core`, `Avalonia*`, `CommunityToolkit.Mvvm`, BCL/runtime) always resolve from the host; any other DLL is probed in the plugin folder and then falls back to the host application.
    - Contract-boundary types must come from Core; provider DTOs/HTTP helpers stay internal. Avalonia must match the host exactly (`12.0.4`); the MVVM toolkit is `8.4.2`.
    - The GUI view models use `CommunityToolkit.Mvvm` (`ObservableObject` plus toolkit relay commands) instead of a hand-rolled base class.
10. **PAdES visible signature fields & PDF viewer**:
    - Signatures can be invisible or visible (**text** metadata: signer, date, reason, location + **optional image** from file or **drawn via mouse/touchscreen** in GUI).
    - Placement supports all three modes: **interactive drag-box** on the native Avalonia bitmap + `Canvas` PDF preview, **existing empty AcroForm signature fields**, and **explicit coordinates** (page, X, Y, width, height) in CLI/GUI.
    - Ask before adding a PDF rasterizer NuGet package for the GUI viewer (Task 11).

## Tech Stack

| Component | Choice | Why |
|---|---|---|
| Language / TFM | C# / `net10.0` | LTS, cross-platform, compatible with SimpleSign |
| Signing engine | `SimpleSign` (`CAdES`, `PAdES`, `XAdES`) 0.19.0 | Covers CAdES/XAdES/PAdES B-B/T/LT/LTA + ETSI validation |
| Token | `SimpleSign.Signers.Pkcs11` 0.19.0 | Ready `IExternalSigner`, cross-platform, no extra native deps |
| P7M interop | `BouncyCastle.Cryptography` 2.7.0 | Content extraction and legacy CMS inspection |
| GUI | Avalonia 12.2.x + Avalonia.Desktop + Themes.Fluent | Real Linux target |
| PDF viewer (PAdES) | Native Avalonia bitmap + `Canvas` overlay | Cross-platform (Linux + Windows) page rendering, drag-box placement, and freehand mouse/touchscreen signature pad |
| Tests | xUnit + Microsoft.NET.Test.Sdk | .NET standard |
| Linux runtime deps | `opensc`, `pcscd`, `libpcsclite1`, token driver | Required for PKCS#11 on Linux |

## Commands

```bash
# Build and test (from solution root)
dotnet build P7mLinuxToolbox.slnx -c Release
dotnet test  P7mLinuxToolbox.slnx -c Release

# CLI (examples)
dotnet run --project src/P7mLinuxToolbox.Cli -- sign --input document.pdf --output document.pdf.p7m --library /usr/lib/opensc-pkcs11.so --pin "$PIN"
dotnet run --project src/P7mLinuxToolbox.Cli -- verify --input document.pdf.p7m
dotnet run --project src/P7mLinuxToolbox.Cli -- extract --input document.pdf.p7m --output document.pdf
dotnet run --project src/P7mLinuxToolbox.Cli -- countersign --input document.pdf.p7m --signer-index 0 --output document.counter.p7m --library /usr/lib/opensc-pkcs11.so --pin "$PIN"
dotnet run --project src/P7mLinuxToolbox.Cli -- tokens --library /usr/lib/opensc-pkcs11.so

# GUI
dotnet run --project src/P7mLinuxToolbox.Gui

# Linux publishing (packaging phase)
dotnet publish src/P7mLinuxToolbox.Cli -c Release -r linux-x64 --self-contained false
```

## Project Structure

```
Pcks11LinuxToolbox/
?? docs/spec.md              # this spec
?? tasks/plan.md             # implementation plan
?? tasks/todo.md             # task checklist
?? README.md                 # Linux/Windows prerequisites, examples
?? P7mLinuxToolbox.slnx
?? src/
?  ?? P7mLinuxToolbox.Core/  # API: CAdES/PAdES/XAdES facade + P7M interop + models
?  ?? P7mLinuxToolbox.Cli/   # sign/verify/extract/countersign/tokens commands
?  ?? P7mLinuxToolbox.Gui/   # Avalonia app
?? tests/
?  ?? P7mLinuxToolbox.Tests/ # xUnit, in-memory self-signed certs + optional SoftHSM2
?? samples/                  # sample files generated by tests (not committed)
```

## Code Style

- File-scoped namespaces: `namespace P7mLinuxToolbox.Core;`; public types in dedicated files.
- Options as immutable `record`s; results as `record`s with ETSI `Indication`/`SubIndication`.
- Async everywhere there is I/O: `Task`/`ValueTask` + `CancellationToken`.
- No PINs or passwords in logs; exceptions with messages that do not reveal secrets.
- Example:

```csharp
using P7mLinuxToolbox.Core;

var result = await CadesOperations.SignAsync(
    new CadesSignOptions(
        Content: File.ReadAllBytes("document.pdf"),
        LibraryPath: "/usr/lib/opensc-pkcs11.so",
        Pin: pin,
        Level: AdesLevel.BasicB,
        Enveloped: true),
    cancellationToken);

await File.WriteAllBytesAsync("document.pdf.p7m", result.Signature);
```

## Localization

- Default language: **English** for CLI, GUI, and docs.
- Plan translation from the start: user-facing strings must be externalized in resource files (e.g., `.resx`/localization infrastructure) so locales can be added without changing code.

### Task 21 decision: compiled .resx + runtime JSON overrides (chosen)

External editable files were evaluated against keeping compiled `.resx`/satellite assemblies.
Decision: a hybrid.

- English and Italian stay compiled (`.resx` satellite assemblies): zero deployment risk, the
  app always starts with complete strings.
- Any further language — or a hot-fix to a shipped string — is a flat JSON file dropped in a
  `locale/` subfolder next to the binary (`locale/<two-letter-code>.json`, e.g. `fr.json`).
  `LocalizationStore` loads it at runtime and it overrides the compiled values; a missing or
  invalid file silently falls back to the compiled strings.
- `locale/en.json` ships beside the binary as the translator reference (full key set with
  English values, plus `locale/README.md` instructions). Chosen format is JSON: no new
  dependencies (`System.Text.Json` is already used), trivial to validate and diff.
- The GUI language list is English and Italian plus every extra language discovered as
  `locale/*.json` next to the binary at startup — users add a language with no code change
  (a persisted choice whose file was removed falls back to English).
- Plugin localization (Task 19) uses the same JSON pattern per plugin folder: a plugin declares
  supported languages via `IPluginLocalization` (at least one; first is the default), ships
  `locale/<code>.json` next to the plugin DLL, and binds through `PluginLocalizer` (which
  refreshes on host `BroadcastLanguage`). Legacy plugins without the interface keep working.

## Testing Strategy

- **Unit**: B-B sign/verify/extract/countersign with in-memory self-signed certificate (no hardware). Target coverage: >=80% on Core.
- **Token integration**: SoftHSM2 via `P7M_PKCS11_LIBRARY` env var; if not configured the test is skipped with `[Trait("Category","Token")]`.
- **Conformance**: validation with SimpleSign `CadesSignatureValidator`; byte-identical check for extracted content.
- **GUI**: ViewModel construction smoke tests (no UI automation in first increment).
- Every increment must end with green `dotnet test` and clean `dotnet build`.

## Boundaries

- **Always**: run build/test before every commit; validate input (path, sizes, empty PIN); dispose sessions/tokens; use only public package APIs.
- **Ask first**: add NuGet dependencies, change signing/validation policy, configure TSA/trust anchors, modify CI or packaging.
- **Never**: commit PINs/passwords/private certificates; disable SimpleSign policy checks; modify vendor directory; remove failing tests without approval.

## Success Criteria

1. `dotnet build P7mLinuxToolbox.slnx -c Release` without errors.
2. `dotnet test P7mLinuxToolbox.slnx -c Release` green.
3. CLI `sign` produces an enveloped `.p7m` verifiable by `verify`.
4. `extract` returns byte-identical original file.
5. `countersign` adds a CAdES countersignature validated as such.
6. With `P7M_PKCS11_LIBRARY` configured, signing happens via token and the private key never leaves the device.
7. The Avalonia GUI opens a file, shows the validation report, and performs sign/extract.

## Resolved Decisions

- TSA selection is user-configurable via a JSON catalog under `%APPDATA%/P7mLinuxToolbox` (Windows) or `~/.config/P7mLinuxToolbox` (Linux), seeded with FreeTSA and an explicit non-qualified warning.
- Network-dependent TSA tests are opt-in via `P7M_TSA_URL` and the `Category=Tsa` trait; default CI/dev filters exclude them.
- Paid/eIDAS-qualified TSA authentication is deferred as separate plugin territory; it is not the signing plugin (`ISignaturePlugin`) contract.
- Release automation: pushing a `v*` tag runs `scripts/package-release.sh` in CI and attaches the
  assets to a GitHub Release (host: CLI+GUI archives; plugin: `plugins/<plugin-id>/` zip). Host
  NuGet publishing stays in the workflow's `publish` job.
- The Config page is split into `General | Signing | TSA`; Signing uses `PKCS#11 | PFX | <plugin>`
  tabs, where each plugin that implements `IPluginSettingsViewProvider` contributes its own tab.
- Smart-card ATR recognition uses PC/SC through the `PCSC` package (7.0.1, BSD-2-Clause); PKCS#11
  exposes slots/tokens but not the ATR. Card profiles persist ATR, friendly name and PKCS#11 driver
  path in `signing-profiles.json` next to the TSA catalog. The Config page can test a card with a
  transient PIN and show the certificates that can sign.
- PFX profiles persist only display name and file path; passwords are never stored. The Config page
  can test a file with a transient password, and the signing page requests it per session.
- The Sign page lists saved card profiles in PKCS#11 mode and shows whether the selected card or
  software token is currently present. Presence uses the same PC/SC plus software-token scan as
  Config, matching ATRs (or synthetic software-token ATRs): green "Ready to sign" when found, yellow
  "card not detected" guidance when absent. Selecting a card also selects its PKCS#11 driver: the
  driver path is shown read-only on the Sign page and signing always uses the selected profile's
  driver, falling back to the configured library only when no card is selected. A
  Refresh action repeats the scan, which never logs in and never asks for a PIN.
- The Sign page lists saved certificate files in PFX mode and shows whether the selected file
  exists on disk: green "Ready to sign" when found, yellow "file was not found" guidance when
  absent. Selecting a file fills the path box; typing or browsing a path that matches a saved file
  selects it. Presence re-checks on every selection or path change, plus a Refresh action.
- Third-party licenses and required notices are recorded in `THIRD-PARTY-NOTICES.md`, included in
  release archives and the Core NuGet package.

## Open Questions

- Which CA/trust anchors to trust (system roots, corporate bundle, eIDAS LOTL?).
- Token models to certify (OpenSC, SafeNet, YubiKey, HSM).
- GUI languages/locales to ship beyond English (and Italian sample).
