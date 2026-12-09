<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="src/P7mLinuxToolbox.Gui/Assets/logo-dark.png" />
    <img src="src/P7mLinuxToolbox.Gui/Assets/logo-light.png" alt="P7mLinuxToolbox" width="450" />
  </picture>
</p>

# P7mLinuxToolbox

Cross-platform .NET toolbox for **CAdES/P7M**, **PAdES**, and **XAdES** signatures: sign, verify, extract, and countersign with PKCS#11 hardware tokens or local PFX files. Built with SimpleSign 0.19.0.

## Requirements

- .NET SDK 10+ (project targets `net10.0`; CI builds with 10.0.x and 11.0.x)
- Windows or Linux (primary target: Linux)
- Linux tokens/smart cards: `opensc`, `pcscd`, `libpcsclite1`, plus the vendor PKCS#11 driver

## Build and test

```bash
dotnet build P7mLinuxToolbox.slnx -c Release
dotnet test P7mLinuxToolbox.slnx -c Release
```

Token and network-TSA tests are opt-in:

```bash
# offline suite (skips both opt-in categories)
dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category!=Token&Category!=Tsa"

# token tests (requires env vars below)
dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category=Token"

# real-TSA smoke test (requires P7M_TSA_URL)
dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category=Tsa"
```

When the corresponding environment variables are not set, the opt-in tests pass with an explanatory message. When they are set but the library/token/TSA cannot be reached, the test fails with the underlying error.

## Publish for Linux

```bash
# framework-dependent (requires the .NET 10 runtime on the target)
dotnet publish src/P7mLinuxToolbox.Cli -c Release -r linux-x64 --self-contained false -o ./publish/cli
dotnet publish src/P7mLinuxToolbox.Gui -c Release -r linux-x64 --self-contained false -o ./publish/gui

./publish/cli/P7mLinuxToolbox.Cli --help
./publish/gui/P7mLinuxToolbox.Gui
```

Add `--self-contained true` to bundle the runtime with the app (no .NET install needed, larger output). The `publish/` directory is git-ignored.

### Release assets and GitHub releases

- `scripts/package-release.sh <version>` builds the four release archives (CLI + GUI for
  `linux-x64`/`win-x64`, framework-dependent and self-contained) plus `SHA256SUMS.txt` under
  `artifacts/release/<version>/assets/` (git-ignored).
- Pushing a tag `v*` runs the same script in CI and attaches the assets to a GitHub Release
  (the `release` job in `.github/workflows/build.yml`). The `publish` job still publishes
  `P7mLinuxToolbox.Core` to NuGet via OIDC.

## CLI quick start

```bash
dotnet run --project src/P7mLinuxToolbox.Cli -- sign --input document.pdf --output document.pdf.p7m --pfx signer.pfx
dotnet run --project src/P7mLinuxToolbox.Cli -- verify --input document.pdf.p7m --trust signer.cer --json
dotnet run --project src/P7mLinuxToolbox.Cli -- extract --input document.pdf.p7m --output document.pdf
dotnet run --project src/P7mLinuxToolbox.Cli -- countersign --input document.pdf.p7m --output document.counter.p7m --pfx countersigner.pfx
dotnet run --project src/P7mLinuxToolbox.Cli -- pades sign --input document.pdf --output document.signed.pdf --pfx signer.pfx --page 1 --x 40 --y 40 --width 180 --height 60 --reason Approval
dotnet run --project src/P7mLinuxToolbox.Cli -- pades verify --input document.signed.pdf --trust signer.cer --json
dotnet run --project src/P7mLinuxToolbox.Cli -- pades fields --input document.pdf
dotnet run --project src/P7mLinuxToolbox.Cli -- xades sign --input document.xml --output document.signed.xml --pfx signer.pfx
dotnet run --project src/P7mLinuxToolbox.Cli -- xades verify --input document.signed.xml --trust signer.cer --json

# Timestamps, trust policy and reports
dotnet run --project src/P7mLinuxToolbox.Cli -- tsa list
dotnet run --project src/P7mLinuxToolbox.Cli -- sign --input document.pdf --output document.pdf.p7m --pfx signer.pfx --level B-T --tsa freetsa
dotnet run --project src/P7mLinuxToolbox.Cli -- verify --input document.pdf.p7m --trust-system --report report.json

# Plugins, tokens and manual test files
dotnet run --project src/P7mLinuxToolbox.Cli -- plugins --plugins-dir ./plugins
dotnet run --project src/P7mLinuxToolbox.Cli -- tokens --library /usr/lib/opensc-pkcs11.so
# generates sample PDFs in .local/ (git-ignored; use --out <dir> to change)
dotnet run --project src/P7mLinuxToolbox.Cli -- test-files

# GUI
dotnet run --project src/P7mLinuxToolbox.Gui -c Release
```

The GUI has a **Dark theme** toggle in the top bar. The selected theme and language are saved in
`%APPDATA%/P7mLinuxToolbox/gui-settings.json` (Windows) or
`~/.config/P7mLinuxToolbox/gui-settings.json` (Linux) and restored at launch.

`--level` and `--tsa` apply to the CAdES, PAdES and XAdES `sign`/`countersign` commands. `--trust-system` and `--report` apply to every `verify` command. Plugin signers use `--plugin <id> --plugin-opt key=value` instead of `--pfx`/`--library`.

## PKCS#11 token dependencies (Task 5)

Token tests use `P7M_PKCS11_LIBRARY` and `P7M_PKCS11_PIN`. If these are not set, the test is reported as passed/skipped-by-guard with an explanatory message.

For an isolated per-user SoftHSM2 setup, a self-signed signing certificate and instructions to export a test PFX, see [docs/manual-testing.md](docs/manual-testing.md).

### Windows (SoftHSM2 + OpenSC)

1. Install **SoftHSM2 for Windows**  
   https://github.com/disig/SoftHSM2-for-Windows/releases  
   Typical DLL: `C:\SoftHSM2\lib\softhsm2-x64.dll`
   Default token store (recent disig builds): `C:\SoftHSM2\var\softhsm2\tokens` (override with a `SOFTHSM2_CONF` config file)
2. Install **OpenSC** (provides `pkcs11-tool`)  
   https://github.com/OpenSC/OpenSC/releases  
   Typical tool: `C:\Program Files\OpenSC Project\OpenSC\tools\pkcs11-tool.exe`
3. (Optional, for cert/key generation) Install OpenSSL or use Git for Windows OpenSSL.

Initialize a test token and import a signing cert+key:

```powershell
$softhsm = "C:\SoftHSM2\lib\softhsm2-x64.dll"
softhsm2-util --init-token --free --label P7mTest --so-pin 0000 --pin 1234

# create self-signed cert + PKCS#8 key
openssl req -new -x509 -newkey rsa:2048 -nodes -keyout key.pem -out cert.der -outform DER -subj "/CN=P7mTest" -days 365 -addext "basicConstraints = critical, CA:FALSE" -addext "keyUsage = critical, digitalSignature, nonRepudiation"
openssl pkcs8 -topk8 -inform PEM -outform DER -nocrypt -in key.pem -out key.p8

# import into token
pkcs11-tool --module $softhsm -l --pin 1234 --write-object key.p8 --type privkey --id 01 --label testsign
pkcs11-tool --module $softhsm -l --pin 1234 --write-object cert.der --type cert --id 01 --label testsign

# verify objects
pkcs11-tool --module $softhsm -l --pin 1234 --list-objects

# remove local key material once imported
Remove-Item key.pem, key.p8, cert.der
```

Run tests:

```powershell
$env:P7M_PKCS11_LIBRARY = "C:\SoftHSM2\lib\softhsm2-x64.dll"
$env:P7M_PKCS11_PIN = "1234"
dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category=Token"
```

### Linux (SoftHSM2 + OpenSC)

1. Install packages:

```bash
# Debian/Ubuntu
sudo apt-get update
sudo apt-get install -y softhsm2 opensc openssl libengine-pkcs11-openssl

# Fedora
sudo dnf install -y softhsm opensc openssl

# Arch
sudo pacman -S softhsm opensc openssl
```

2. Initialize token (path may be `/usr/lib/softhsm/libsofthsm2.so` or `/usr/lib/x86_64-linux-gnu/softhsm/libsofthsm2.so`):

```bash
export SOFTHSM2_LIB=/usr/lib/softhsm/libsofthsm2.so
softhsm2-util --init-token --free --label P7mTest --so-pin 0000 --pin 1234

openssl req -new -x509 -newkey rsa:2048 -nodes -keyout key.pem -out cert.der -outform DER -subj "/CN=P7mTest" -days 365 -addext "basicConstraints = critical, CA:FALSE" -addext "keyUsage = critical, digitalSignature, nonRepudiation"
openssl pkcs8 -topk8 -inform PEM -outform DER -nocrypt -in key.pem -out key.p8
pkcs11-tool --module "$SOFTHSM2_LIB" -l --pin 1234 --write-object key.p8 --type privkey --id 01 --label testsign
pkcs11-tool --module "$SOFTHSM2_LIB" -l --pin 1234 --write-object cert.der --type cert --id 01 --label testsign
pkcs11-tool --module "$SOFTHSM2_LIB" -l --pin 1234 --list-objects

# remove local key material once imported
rm -f key.pem key.p8 cert.der
```

3. Run tests:

```bash
export P7M_PKCS11_LIBRARY=/usr/lib/softhsm/libsofthsm2.so
export P7M_PKCS11_PIN=1234
dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category=Token"
```

## Config page

The GUI Config page is split into `General`, `Signing` and `TSA` tabs:

- **Signing → PKCS#11** scans connected PC/SC readers (requires `pcscd` and `libpcsclite1` on Linux), shows each card's ATR, and saves a friendly name with the PKCS#11 driver that supports it. *Use driver* copies the saved driver into the shared library path used by the Sign page. *Test smart card* logs in with an in-memory PIN and lists the certificates that can sign.
- **Signing → PFX** keeps a named list of `.pfx`/`.p12` files (display name and path only). Passwords are never persisted; *Test certificate file* opens the selected file with an in-memory password and lists its signing certificates, and the Sign page asks for the password again at signing time.
- **Signing → \\<plugin\\>** shows the settings view supplied by an installed plugin, one tab per plugin.
- **TSA** edits the timestamp-provider catalog (FreeTSA by default, with a non-qualified warning).

## Localization

- The GUI starts in **English** regardless of OS locale and can switch to Italian from the Config page; the choice is saved and restored at launch.
- The CLI follows the process culture: with `LANG=it_IT.UTF-8` it prints Italian, otherwise it falls back to English.
- Translations use standard .NET `.resx` resources under `src/P7mLinuxToolbox.Core/Localization/` (`Strings.resx` neutral/English, `Strings.<culture>.resx` for additional locales). Extra languages — or hot-fixes to a shipped string — can also be dropped as JSON in a `locale/` folder next to the binary (`locale/<code>.json`, loaded at runtime, overriding the compiled values; see `Localization/locale/README.md`).

## Development Tooling

This repository is developed using:

- **OpenCode** — AI coding agent harness
- **Visual Studio Code** — editor and local MCP client
- **.NET SDK** (`net10.0` target), **SimpleSign 0.19.0**, **BouncyCastle.Cryptography 2.7.0**, **Avalonia 12**, **xUnit**
- **SoftHSM2** & **OpenSC** (`pkcs11-tool`) — virtual/hardware PKCS#11 testing

Local IDE, AI agent, and MCP configuration files (`.vscode/`, `opencode.json`, `AGENTS.md`, `.opencode/`) are intentionally excluded via `.gitignore` so no local tooling artifacts enter the Git repository.

## Notes

- Private keys never leave the PKCS#11 device; signing goes through `SimpleSign.Signers.Pkcs11`.
- Do not commit PINs, private keys, or token config. `.gitignore` excludes common secret/key patterns.
- Current implemented scope: CAdES B-B/B-T/B-LT/B-LTA (sign/verify/extract/countersign), PAdES B-B/B-T/B-LT/B-LTA (invisible, coordinate/field placement, visible text/image/handwriting, sequential signatures), XAdES B-B/B-T/B-LT/B-LTA (sign/verify/countersign), external signature plugin host (login/OTP prompt, optional plugin-owned Avalonia view, and plugin settings on the Config page), CLI for all formats, Avalonia GUI (sign/verify/extract/countersign with ETSI report, level/TSA selection, trust-anchor input and a persisted Light/Dark theme toggle), and `.resx` localization infrastructure. Trust policy is intentionally minimal: `--trust-system` is opt-in and `--report` exports JSON, but revocation checking is not implemented.

## NuGet packages

Two NuGet packages are published (lockstep version, same `v*` tag):

- **`P7mLinuxToolbox.PluginContracts`** — plugin-facing ABI (`ISignaturePlugin`, remote signer, prompt/auth/localization, host view-provider contracts). **Plugins reference this package (not Core).** This is the plugin compatibility gate.
- **`P7mLinuxToolbox.Core`** — embeddable CAdES/PAdES/XAdES signing and verification engine (PKCS#11, PFX, TSA, plugin host). Depends on `P7mLinuxToolbox.PluginContracts`.

Current line: **`0.4.1`** (target `net10.0`, MIT, symbols included). `0.4.1` extracts plugin contracts into `P7mLinuxToolbox.PluginContracts` (lockstep versioning) and includes the non-blocking PDF/A eIDAS PAdES warning. `0.4.0` added runtime-editable JSON localization and the plugin localization contract; `0.3.5` added PFX certificate testing and profile-driven PKCS#11 signing.

```bash
# build the packages locally
dotnet pack src/P7mLinuxToolbox.PluginContracts/P7mLinuxToolbox.PluginContracts.csproj -c Release -o ./artifacts/packages
dotnet pack src/P7mLinuxToolbox.Core/P7mLinuxToolbox.Core.csproj -c Release -o ./artifacts/packages

# publish to nuget.org (CI does this on a v* tag; manual push needs a nuget.org API key)
dotnet nuget push ./artifacts/packages/P7mLinuxToolbox.PluginContracts.0.4.1.nupkg --source https://api.nuget.org/v3/index.json
dotnet nuget push ./artifacts/packages/P7mLinuxToolbox.Core.0.4.1.nupkg --source https://api.nuget.org/v3/index.json
```

External plugins (see `templates/plugin/`) reference the contracts package:

```xml
<PackageReference Include="P7mLinuxToolbox.PluginContracts" Version="0.4.1" />
```

To develop against an unreleased checkout, point the template at the project via the commented `ProjectReference` fallback, or restore against a local feed:

```bash
dotnet build templates/plugin/P7mLinuxToolbox.Plugin.Template.csproj -c Release -p:RestoreAdditionalProjectSources=$PWD/artifacts/packages
```

### Plugin packaging rules

1. **Version match.** The plugin assembly's informational version must equal the host's
   `P7mLinuxToolbox.PluginContracts` version (`0.4.1`, lockstep with the app). Build metadata after `+` is ignored. A mismatch is
   discarded with a diagnostic instead of being loaded.
2. **One folder per plugin.** Deploy `plugins/<plugin-id>/` containing the plugin DLL and any private
   dependencies. Loose `plugins/*.dll` files are still accepted for backward compatibility.
3. **Shared from the host.** `P7mLinuxToolbox.PluginContracts`, `P7mLinuxToolbox.Core`, `Avalonia*`, `CommunityToolkit.Mvvm`, and the
   BCL/runtime (`System.*`, `Microsoft.Win32.*`, `netstandard`, `mscorlib`) always resolve to the
   host's copy. Do not ship these in the plugin folder.
4. **Private dependencies.** Any other DLL in the plugin folder is loaded privately in that plugin's
   `AssemblyLoadContext`. If it is absent, the host application fallback still applies, so a plugin
   can use any assembly already available to the main program.
5. **Types on the contract boundary** must come from `P7mLinuxToolbox.PluginContracts` (not `Core`); provider-specific DTOs
   and HTTP/JSON helpers stay internal to the plugin.
6. **Avalonia** must match the host version exactly (`12.0.4`); the toolkit must match `8.4.2`.
7. **Secrets** (PINs, passwords, OTPs, tokens) are never logged or persisted.

## License

MIT. See [LICENSE](LICENSE).

The GUI and CLI bundles third-party components; their licenses and required
notices are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md), which is
also shipped inside every release archive.
