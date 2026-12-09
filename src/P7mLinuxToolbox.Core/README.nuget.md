# P7mLinuxToolbox.Core

Core CAdES/PAdES/XAdES signing and verification engine for [P7mLinuxToolbox](https://github.com/crisim/P7mLinuxToolbox) (`net10.0`, MIT).

Use this package to embed P7mLinuxToolbox signing/verification in a .NET application. **For plugin development, reference [`P7mLinuxToolbox.PluginContracts`](https://www.nuget.org/packages/P7mLinuxToolbox.PluginContracts) instead.**

## What's inside

- CAdES B-B/B-T/B-LT/B-LTA: sign, verify, extract, countersign.
- PAdES B-B/B-T/B-LT/B-LTA: invisible/visible signatures, field/coordinate placement, sequential signatures.
- XAdES B-B/B-T/B-LT/B-LTA: sign, verify, countersign (enveloped/enveloping/detached).
- PKCS#11 token signing and PFX signing.
- External plugin host (`PluginLoader`) and remote-signer integration.
- TSA catalog / timestamp integration.

## Packages

- `P7mLinuxToolbox.PluginContracts` — plugin ABI (reference this from plugins). Plugin compatibility gate, lockstep with the app.
- `P7mLinuxToolbox.Core` — this package; depends on `P7mLinuxToolbox.PluginContracts`.

## Notes

- Private keys never leave the PKCS#11 device.
- Trust policy is minimal (`TrustSystemRoots` is opt-in); revocation checking is not implemented.
- Never log or persist secrets (PINs, passwords, OTPs, tokens).

Source, CLI/GUI, and plugin template: https://github.com/crisim/P7mLinuxToolbox
