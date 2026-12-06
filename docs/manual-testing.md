# Manual testing: SoftHSM2 token and test PFX

This page creates a **throwaway PKCS#11 token** and **test PKCS#12 files** for manual checks of
P7mLinuxToolbox. Everything runs locally with self-signed certificates; nothing here is suitable
for production. Generated keys and PFX files are covered by `.gitignore` (`*.pfx`, `*.p12`,
`*.pem`, `*.p8`, `*.der`, `.local/`), but never commit or share them anyway.

Use the sample values (`1234`, `0000`, `test1234`) only for these local tests.

## 1. Prerequisites

- .NET SDK 10+ (see the main [README](../README.md) for build instructions)
- On Linux: SoftHSM2, OpenSC (`pkcs11-tool`) and OpenSSL

```bash
# Debian / Ubuntu
sudo apt-get update
sudo apt-get install -y softhsm2 opensc openssl

# Fedora
sudo dnf install -y softhsm opensc openssl

# Arch
sudo pacman -S softhsm opensc openssl
```

Check that the tools are present and locate the PKCS#11 module:

```bash
softhsm2-util --version
pkcs11-tool --version
openssl version

for p in \
  /usr/lib/softhsm/libsofthsm2.so \
  /usr/lib/x86_64-linux-gnu/softhsm/libsofthsm2.so \
  /usr/lib64/pkcs11/libsofthsm2.so
do
  [ -f "$p" ] && echo "PKCS#11 module: $p"
done
```

On Windows, use the SoftHSM2 and OpenSC setup in the main README (section *PKCS#11 token
dependencies*); the rest of this page focuses on Linux.

## 2. Isolate SoftHSM in a local configuration

Do not modify the system token store. Use a per-user directory so you can delete everything at
the end without `sudo`:

```bash
export P7M_TEST_DIR="$HOME/.local/share/p7m-manual-test"
mkdir -p "$P7M_TEST_DIR/tokens"

cat > "$P7M_TEST_DIR/softhsm2.conf" <<EOF
directories.tokendir = $P7M_TEST_DIR/tokens
objectstore.backend = file
log.level = ERROR
slots.removable = false
EOF

export SOFTHSM2_CONF="$P7M_TEST_DIR/softhsm2.conf"
```

> **Important:** every shell that starts the CLI, the GUI or the token tests must have
> `SOFTHSM2_CONF` set. A GUI launched from the desktop menu usually does **not** inherit it —
> either launch the GUI from the same terminal or export the variable in `~/.profile`.

If you prefer the system configuration, use `/etc/softhsm/softhsm2.conf` and the token directory
`/var/lib/softhsm/tokens`; those paths need write access, which is why the local setup above is
recommended.

## 3. Initialize a token and import a signing certificate

Set the module path discovered above:

```bash
export SOFTHSM2_LIB=/usr/lib/softhsm/libsofthsm2.so

softhsm2-util --init-token --free --label P7mTest --so-pin 0000 --pin 1234
softhsm2-util --show-slots
```

`P7mTest` and key/certificate id `01` are the values expected by the opt-in token test, so keep
them unless you also update `P7M_PKCS11_*`/the test expectations.

Generate a self-signed signing certificate with extensions the app accepts:

```bash
mkdir -p "$P7M_TEST_DIR/out"
cd "$P7M_TEST_DIR/out"

openssl req -new -x509 -newkey rsa:2048 -nodes \
  -keyout key.pem -out cert.pem -days 365 \
  -subj "/CN=P7mTest/OU=Manual testing/O=P7mLinuxToolbox" \
  -addext "basicConstraints = critical, CA:FALSE" \
  -addext "keyUsage = critical, digitalSignature, nonRepudiation"

openssl x509 -in cert.pem -outform DER -out cert.der
openssl pkcs8 -topk8 -inform PEM -outform DER -nocrypt -in key.pem -out key.p8
```

The two extensions matter:

- `basicConstraints = critical, CA:FALSE` marks the certificate as a leaf certificate.
- `keyUsage = critical, digitalSignature, nonRepudiation` allows signing. A CA certificate
  (`CA:TRUE`) without `keyCertSign` makes CAdES validation `Indeterminate`, so do not use one as
  the signing certificate.

Import the private key and certificate into the token:

```bash
pkcs11-tool --module "$SOFTHSM2_LIB" -l --pin 1234 \
  --write-object key.p8 --type privkey --id 01 --label testsign --usage-sign

pkcs11-tool --module "$SOFTHSM2_LIB" -l --pin 1234 \
  --write-object cert.der --type cert --id 01 --label testsign
```

Verify both objects:

```bash
pkcs11-tool --module "$SOFTHSM2_LIB" -l --pin 1234 --list-objects
```

You should see a `Private Key Object` and a `Certificate Object`, both with label `testsign` and
id `01`, and the certificate subject `CN=P7mTest`.

### Use the token in the app

- **GUI:** open `Config → Signing → PKCS#11`. The scan normally finds the SoftHSM token; the saved
  card appears as `SoftHSM · P7mTest`. Save the card with the detected module path. On the Sign
  page select the token method: the saved card combo box shows the card with a green **Ready to
  sign** indicator while the token is visible, and the driver path from the card profile is shown
  read-only (signing always uses it). Launching the GUI with a different `SOFTHSM2_CONF`
  makes the token disappear and the same page shows the yellow not-detected hint instead; press
  **Refresh** after restoring the configuration. Enter PIN `1234` and certificate label `testsign`.
- **CLI:** from the repository root:

  ```bash
  dotnet run --project src/P7mLinuxToolbox.Cli -c Release -- test-files --out .local

  dotnet run --project src/P7mLinuxToolbox.Cli -c Release -- \
    tokens --library "$SOFTHSM2_LIB"

  dotnet run --project src/P7mLinuxToolbox.Cli -c Release -- \
    sign --input .local/plain.pdf --output .local/plain.pdf.p7m \
    --library "$SOFTHSM2_LIB" --pin 1234 --cert-label testsign
  ```

- **Token tests:**

  ```bash
  export P7M_PKCS11_LIBRARY="$SOFTHSM2_LIB"
  export P7M_PKCS11_PIN=1234
  dotnet test P7mLinuxToolbox.slnx -c Release --filter "Category=Token"
  ```

  Without `P7M_PKCS11_LIBRARY`/`P7M_PKCS11_PIN` the test passes with an explanatory
  skipped-by-guard message.

## 4. Create a test PFX file

Two useful variants: a standalone PFX, or a PFX that reuses the same identity as the token.

### Standalone PFX

```bash
cd "$P7M_TEST_DIR/out"

openssl req -new -x509 -newkey rsa:2048 -nodes \
  -keyout pfx-key.pem -out pfx-cert.pem -days 365 \
  -subj "/CN=P7m PFX Test/OU=Manual testing/O=P7mLinuxToolbox" \
  -addext "basicConstraints = critical, CA:FALSE" \
  -addext "keyUsage = critical, digitalSignature, nonRepudiation"

openssl pkcs12 -export \
  -inkey pfx-key.pem -in pfx-cert.pem \
  -out manual-signer.pfx \
  -name "P7m PFX Test" \
  -passout pass:test1234
```

### Same identity as the token

If you still have `key.pem`/`cert.pem` from section 3, export them before deleting the key
material:

```bash
cd "$P7M_TEST_DIR/out"
openssl pkcs12 -export -inkey key.pem -in cert.pem \
  -out p7m-token.pfx -name "P7mTest" -passout pass:test1234
```

### Inspect the PFX

```bash
openssl pkcs12 -info -noout -in manual-signer.pfx -passin pass:test1234
```

The output should list the MAC and both the certificate bag and the *Shrouded Keybag* (the encrypted
private key). Show the certificate subject separately:

```bash
openssl pkcs12 -in manual-signer.pfx -clcerts -nokeys -passin pass:test1234 \
  | openssl x509 -noout -subject
```

To check that the private key is readable:

```bash
openssl pkcs12 -in manual-signer.pfx -nodes -passin pass:test1234 \
  | openssl pkey -noout -text >/dev/null && echo "private key OK"
```

Modern OpenSSL 3 uses PBES2/AES-256 and PBKDF2, which .NET 10 reads fine. Only add `-legacy` to
the export if another older consumer cannot read the file.

### Optional: PFX with a CA chain

This is useful for checking that the PFX test lists only the leaf signing certificate. The CA is
included in the file but has no private key and is filtered out.

```bash
cd "$P7M_TEST_DIR/out"

# CA
openssl req -new -x509 -newkey rsa:2048 -nodes \
  -keyout ca-key.pem -out ca.pem -days 365 \
  -subj "/CN=P7m Test CA" \
  -addext "basicConstraints = critical, CA:TRUE" \
  -addext "keyUsage = critical, keyCertSign, cRLSign"

# Leaf signed by the CA
openssl req -new -newkey rsa:2048 -nodes \
  -keyout chain-key.pem -out chain.csr \
  -subj "/CN=P7m Chain Signer/OU=Manual testing/O=P7mLinuxToolbox"

printf '%s\n' \
  'basicConstraints = critical, CA:FALSE' \
  'keyUsage = critical, digitalSignature, nonRepudiation' \
  > leaf.ext

openssl x509 -req -in chain.csr -CA ca.pem -CAkey ca-key.pem -CAcreateserial \
  -days 365 -extfile leaf.ext -out chain-cert.pem

openssl pkcs12 -export \
  -inkey chain-key.pem -in chain-cert.pem -certfile ca.pem \
  -out chain-signer.pfx -name "P7m Chain Signer" -passout pass:test1234
```

### Failure-path files

| File | How to create | Expected PFX test result |
|---|---|---|
| Wrong password | use `manual-signer.pfx` with another password | *“The file could not be opened with this password”* |
| No private key | `openssl pkcs12 -export -nokeys -in pfx-cert.pem -out cert-only.pfx -passout pass:test1234` | *“No signing certificate was found in the PFX file”* |
| CA only | create `ca.pem` with the optional chain recipe, then `openssl pkcs12 -export -nokeys -in ca.pem -out ca-only.pfx -passout pass:test1234` | *“No signing certificate was found in the PFX file”* |
| CA:TRUE with key | export a certificate created with `basicConstraints = critical, CA:TRUE` | skipped by the signing-certificate filter |
| No signing key usage | create a certificate with only `keyUsage = keyEncipherment` | skipped by the signing-certificate filter |

## 5. Use the PFX in the app

### GUI

1. Start the GUI:

   ```bash
   dotnet run --project src/P7mLinuxToolbox.Gui -c Release
   ```

2. Open **Config → Signing → PFX**, enter a display name and the path to `manual-signer.pfx`, and
   save it.
3. In **Test certificate file**, enter `test1234` and click **Test certificate file**. The dialog
   must list `CN=P7m PFX Test` with issuer, validity, thumbprint and label.
4. Try a wrong password in the same box: the status must explain that the file could not be
   opened, and the password must not appear in the message.
5. On the Sign page choose the PFX method, pick the saved file from the combo box (green
   **Ready to sign** while the file exists; rename it away to see the yellow not-found hint,
   then **Refresh**), enter `test1234`, and sign a PDF.
6. Verify the result; a self-signed certificate gives `Indeterminate` unless you trust it.

### Satellite plugin (Aruba)

The external plugin lives in the satellite repo (`../p7m-plugin-aruba`). To test it with the GUI:

```bash
dotnet build ../p7m-plugin-aruba/P7mPluginAruba.slnx -c Release
GUI_OUT=src/P7mLinuxToolbox.Gui/bin/Release/net10.0
mkdir -p "$GUI_OUT/plugins/aruba-sign"
cp ../p7m-plugin-aruba/src/P7mLinuxToolbox.Plugin.Aruba/bin/Release/net10.0/P7mLinuxToolbox.Plugin.Aruba.dll \
  "$GUI_OUT/plugins/aruba-sign/"
```

Only the plugin DLL goes in the folder (never `P7mLinuxToolbox.Core`, Avalonia or MVVM toolkit
DLLs — the host supplies those). Verify discovery before launching the GUI:

```bash
dotnet run --project src/P7mLinuxToolbox.Cli -c Release --no-build -- \
  plugins --plugins-dir src/P7mLinuxToolbox.Gui/bin/Release/net10.0/plugins
```

It must list `aruba-sign` / `Aruba Remote Sign`. The Sign page method combo then offers the
plugin alongside hardware token and certificate file. Note: `bin/` is git-ignored, so repeat
the copy after a clean rebuild.
### CLI

```bash
cd "$P7M_TEST_DIR/out"

# sample input
dotnet run --project /path/to/P7mLinuxToolbox/src/P7mLinuxToolbox.Cli -c Release -- \
  test-files --out .

dotnet run --project /path/to/P7mLinuxToolbox/src/P7mLinuxToolbox.Cli -c Release -- \
  sign --input plain.pdf --output plain.pdf.p7m \
  --pfx manual-signer.pfx --pfx-password test1234

dotnet run --project /path/to/P7mLinuxToolbox/src/P7mLinuxToolbox.Cli -c Release -- \
  verify --input plain.pdf.p7m
```

For a fully positive verification, trust the self-signed certificate explicitly:

```bash
openssl x509 -in pfx-cert.pem -outform DER -out pfx-cert.der
dotnet run --project /path/to/P7mLinuxToolbox/src/P7mLinuxToolbox.Cli -c Release -- \
  verify --input plain.pdf.p7m --trust "$PWD/pfx-cert.der"
```

The self-signed case is expected to be `Indeterminate` without `--trust`; with the trust anchor it
becomes `TotalPassed`.

> The CLI takes the password on the command line. In a shared shell this is visible in the process
> list; pass a variable (`--pfx-password "$PFX_PASSWORD"`) and read it without echo (`read -rs`) for
> manual checks. Never put a real password in a script or shell history.

## 6. Clean up

```bash
rm -rf "$P7M_TEST_DIR"
unset SOFTHSM2_CONF SOFTHSM2_LIB P7M_PKCS11_LIBRARY P7M_PKCS11_PIN
```

The PFX, key and certificate files are deleted with the directory. If you used the system-wide
SoftHSM configuration instead, delete the token with:

```bash
softhsm2-util --delete-token --token P7mTest
```

## 7. Manual checklist

- [ ] `softhsm2-util --show-slots` lists the `P7mTest` token.
- [ ] `pkcs11-tool --list-objects` shows the private key and certificate with id `01`.
- [ ] GUI **Config → Signing → PKCS#11 → Test smart card** lists `CN=P7mTest`.
- [ ] GUI **Sign → Hardware token** shows the saved card with a green **Ready to sign** indicator;
      hiding the SoftHSM token shows the yellow not-detected hint, and **Refresh** restores it.
- [ ] `dotnet test --filter "Category=Token"` passes with the token environment variables set.
- [ ] GUI **Config → Signing → PFX → Test certificate file** lists `CN=P7m PFX Test`.
- [ ] GUI **Sign → Certificate file** shows the saved PFX with a green **Ready to sign** indicator;
      renaming the file away shows the yellow not-found hint, and **Refresh** restores it.
- [ ] A wrong PFX password shows an error without echoing the password.
- [ ] Signing a PDF with the PFX password works; verification is `TotalPassed` with `--trust`.
- [ ] The chain PFX lists only the leaf signer, not `CN=P7m Test CA`.
- [ ] `plugins --plugins-dir <gui-output>/plugins` lists `aruba-sign` after staging the satellite DLL.

## 8. Troubleshooting

| Symptom | Likely cause / fix |
|---|---|
| `softhsm2-util` cannot open the library or finds no slots | `SOFTHSM2_CONF` is not set or points to a missing file; re-export it in the current shell |
| GUI sees no token, CLI/tests do | the GUI was launched from the desktop and did not inherit `SOFTHSM2_CONF`; launch it from the terminal |
| `CKR_PIN_INCORRECT` | wrong PIN; reinitialize the token or use the PIN from section 3 |
| **No signing certificate was found in the PFX file** | the file has no private key or the certificate is a CA / lacks `digitalSignature`; regenerate it as shown above |
| PFX cannot be opened despite a correct password | older algorithms or a corrupted file; re-export it (optionally with `-legacy`) and inspect it with `openssl pkcs12 -info` |
| CAdES/XAdES verification is `Indeterminate` | the certificate is self-signed; add `--trust <cert.der>` or install the certificate in the system trust store |
| `pkcs11-tool` rejects the key import | module/certificate mismatch; use the same `SOFTHSM2_LIB` and re-check `--list-objects` |
