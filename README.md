# P7mLinuxToolbox

Cross-platform .NET toolbox for **CAdES/P7M**, **PAdES**, and **XAdES** signatures: sign, verify, extract, and countersign with PKCS#11 hardware tokens or local PFX files. Built with SimpleSign 0.19.0.

## Requirements

- .NET SDK 10+ (project targets `net10.0`, verified with SDK 11.0.100)
- Windows or Linux (primary target: Linux)
- Linux tokens/smart cards: `opensc`, `pcscd`, `libpcsclite1`, plus the vendor PKCS#11 driver

## Build and test

```bash
dotnet build P7mLinuxToolbox.slnx -c Release
dotnet test P7mLinuxToolbox.slnx -c Release
```

Token tests are opt-in:

```bash
# run only non-token tests (default CI/dev path)
dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category!=Token"

# run token tests (requires env vars below)
dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category=Token"
```

When `P7M_PKCS11_LIBRARY` and `P7M_PKCS11_PIN` are not set, the token test passes with an explanatory message. When they are set but the library or token cannot be opened, it fails with the underlying PKCS#11 error.

## Publish for Linux

```bash
# framework-dependent (requires the .NET 10 runtime on the target)
dotnet publish src/P7mLinuxToolbox.Cli -c Release -r linux-x64 --self-contained false -o ./publish/cli
dotnet publish src/P7mLinuxToolbox.Gui -c Release -r linux-x64 --self-contained false -o ./publish/gui

./publish/cli/P7mLinuxToolbox.Cli --help
./publish/gui/P7mLinuxToolbox.Gui
```

Add `--self-contained true` to bundle the runtime with the app (no .NET install needed, larger output). The `publish/` directory is git-ignored.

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
dotnet run --project src/P7mLinuxToolbox.Cli -- plugins
dotnet run --project src/P7mLinuxToolbox.Cli -- tokens --library /usr/lib/opensc-pkcs11.so
```

## PKCS#11 token dependencies (Task 5)

Token tests use `P7M_PKCS11_LIBRARY` and `P7M_PKCS11_PIN`. If these are not set, the test is reported as passed/skipped-by-guard with an explanatory message.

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

## Localization

- Default UI/CLI language is **English**.
- Translations use standard .NET `.resx` resources under `src/P7mLinuxToolbox.Core/Localization/` (`Strings.resx` neutral/English, `Strings.<culture>.resx` for additional locales).

## Development Tooling

This repository is developed using:

- **OpenCode** — AI coding agent harness
- **Gortex** — local MCP code-graph and semantic analysis server
- **Visual Studio Code** — editor and local MCP client
- **.NET SDK** (`net10.0` target), **SimpleSign 0.19.0**, **BouncyCastle.Cryptography 2.7.0**, **Avalonia 12**, **xUnit**
- **SoftHSM2** & **OpenSC** (`pkcs11-tool`) — virtual/hardware PKCS#11 testing

Local IDE, AI agent, and MCP configuration files (`.vscode/`, `opencode.json`, `AGENTS.md`, `.opencode/`, `.gortex/`) are intentionally excluded via `.gitignore` so no local tooling artifacts enter the Git repository.

## Notes

- Private keys never leave the PKCS#11 device; signing goes through `SimpleSign.Signers.Pkcs11`.
- Do not commit PINs, private keys, or token config. `.gitignore` excludes common secret/key patterns.
- Current implemented scope: CAdES B-B (sign/verify/extract/countersign), PAdES B-B (invisible, coordinate/field placement, visible text/image), XAdES B-B (sign/verify/countersign), external signature plugin host, CLI for all three formats, Avalonia GUI (sign/verify/extract/countersign with ETSI report), and `.resx` localization infrastructure. B-T/B-LT/B-LTA, configurable trust anchors, and policy export follow in Phase 4 (see `tasks/plan.md`).

## NuGet package

The plugin host contracts ship as **P7mLinuxToolbox.Core `0.1.0-alpha`** (target `net10.0`, MIT, symbols included).

```bash
# build the package locally
dotnet pack src/P7mLinuxToolbox.Core/P7mLinuxToolbox.Core.csproj -c Release -o ./artifacts/packages

# publish to nuget.org (needs a nuget.org API key; run by the maintainer)
dotnet nuget push ./artifacts/packages/P7mLinuxToolbox.Core.0.1.0-alpha.nupkg --source https://api.nuget.org/v3/index.json
```

External plugins (see `templates/plugin/`) reference the released package:

```xml
<PackageReference Include="P7mLinuxToolbox.Core" Version="0.1.0-alpha" />
```

Until the first release is published, point the template at a local checkout via the commented `ProjectReference` fallback, or restore against a local feed:

```bash
dotnet build templates/plugin/P7mLinuxToolbox.Plugin.Template.csproj -c Release -p:RestoreAdditionalProjectSources=$PWD/artifacts/packages
```

## License

MIT. See [LICENSE](LICENSE).
