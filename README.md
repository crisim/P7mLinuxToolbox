# P7mLinuxToolbox

Cross-platform .NET toolbox for **CAdES/P7M** signatures (B-B): sign, verify, extract, and countersign with PKCS#11 hardware tokens. Built with SimpleSign 0.19.0.

## Requirements

- .NET SDK 10+ (project targets `net10.0`, verified with SDK 11.0.100)
- Windows or Linux (primary target: Linux)

## Build and test

```bash
dotnet build P7mLinuxToolbox.slnx -c Release
dotnet test P7mLinuxToolbox.slnx -c Release
```

Token tests are opt-in and never fail when hardware/virtual token deps are missing:

```bash
# run only non-token tests (default CI/dev path)
dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category!=Token"

# run token tests (requires env vars below)
dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category=Token"
```

## PKCS#11 token dependencies (Task 5)

Token tests use `P7M_PKCS11_LIBRARY` and `P7M_PKCS11_PIN`. If these are not set, the test is reported as passed/skipped-by-guard with an explanatory message.

### Windows (SoftHSM2 + OpenSC)

1. Install **SoftHSM2 for Windows**  
   https://github.com/disig/SoftHSM2-for-Windows/releases  
   Typical DLL: `C:\SoftHSM2\lib\softhsm2-x64.dll`
2. Install **OpenSC** (provides `pkcs11-tool`)  
   https://github.com/OpenSC/OpenSC/releases  
   Typical tool: `C:\Program Files\OpenSC Project\OpenSC\tools\pkcs11-tool.exe`
3. (Optional, for cert/key generation) Install OpenSSL or use Git for Windows OpenSSL.

Initialize a test token and import a signing cert+key:

```powershell
$softhsm = "C:\SoftHSM2\lib\softhsm2-x64.dll"
softhsm2-util --init-token --free --label P7mTest --so-pin 0000 --pin 1234

# create self-signed cert + PKCS#8 key
openssl req -new -x509 -newkey rsa:2048 -nodes -keyout key.pem -out cert.der -outform DER -subj "/CN=P7mTest" -days 365
openssl pkcs8 -topk8 -inform PEM -outform DER -nocrypt -in key.pem -out key.p8

# import into token
pkcs11-tool --module $softhsm -l --pin 1234 --write-object key.p8 --type privkey --id 01 --label testsign
pkcs11-tool --module $softhsm -l --pin 1234 --write-object cert.der --type cert --id 01 --label testsign

# verify objects
pkcs11-tool --module $softhsm -l --pin 1234 --list-objects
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

openssl req -new -x509 -newkey rsa:2048 -nodes -keyout key.pem -out cert.der -outform DER -subj "/CN=P7mTest" -days 365
openssl pkcs8 -topk8 -inform PEM -outform DER -nocrypt -in key.pem -out key.p8
pkcs11-tool --module "$SOFTHSM2_LIB" -l --pin 1234 --write-object key.p8 --type privkey --id 01 --label testsign
pkcs11-tool --module "$SOFTHSM2_LIB" -l --pin 1234 --write-object cert.der --type cert --id 01 --label testsign
pkcs11-tool --module "$SOFTHSM2_LIB" -l --pin 1234 --list-objects
```

3. Run tests:

```bash
export P7M_PKCS11_LIBRARY=/usr/lib/softhsm/libsofthsm2.so
export P7M_PKCS11_PIN=1234
dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category=Token"
```

## Notes

- Private keys never leave the PKCS#11 device; signing goes through `SimpleSign.Signers.Pkcs11`.
- Do not commit PINs, private keys, or token config. `.gitignore` excludes common secret/key patterns.
- Current implemented scope: CAdES B-B sign/verify (Task 3) + PKCS#11 token plumbing/tests gated by env (Task 5). Extraction/countersign/CLI/GUI follow plan tasks.

## License

MIT. See [LICENSE](LICENSE).
