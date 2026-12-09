# P7mLinuxToolbox.PluginContracts

Plugin-facing contracts for [P7mLinuxToolbox](https://github.com/crisim/P7mLinuxToolbox) (`net10.0`, MIT).

Use this package to build external signing plugins. **Do not reference `P7mLinuxToolbox.Core` from a plugin.**

## What's inside

- `ISignaturePlugin` / `IRemoteSigner` / `RemoteSignRequest` — plugin entry point and hash-sign contract.
- `PluginPromptRequest` / `PluginPromptHandler` — host-provided interactive input (username/password/OTP); secrets are never logged.
- `PluginAuthKind` / `IPluginAuthRequirements` — declare which standard auth control the host should show.
- `IPluginOptionsSource` — expose sign-time options from a plugin-owned view.
- `IPluginLocalization` / `PluginLocalizer` — ship `locale/<code>.json` next to the plugin DLL and refresh on host language switch.
- `ISignaturePluginViewProvider` / `IPluginSettingsViewProvider` — optional Avalonia views (sign-time login/OTP and Config-page settings). Returned as `object`; the GUI host casts to `Control`.

## Versioning / compatibility

This package is the **plugin compatibility gate** (lockstep with the P7mLinuxToolbox app release).

Your plugin assembly's informational version must match the host contracts version (`+build` metadata is ignored), or `PluginLoader` discards it with a diagnostic.

When the host Avalonia version changes, the contracts/app version is bumped; plugin-owned Avalonia views must reference the same Avalonia version as the host.

Current host UI stack (match exactly in plugin view projects):
- Avalonia `12.0.4`
- CommunityToolkit.Mvvm `8.4.2`

## Packaging rules

- Deploy as `plugins/<plugin-id>/` containing your plugin DLL and any private dependencies.
- Do **not** ship host-owned assemblies: `P7mLinuxToolbox.PluginContracts`, `P7mLinuxToolbox.Core`, `Avalonia*`, `CommunityToolkit.Mvvm`, or BCL/runtime.
- Keep provider-specific DTOs/HTTP/SOAP helpers internal to the plugin; only contract types cross the boundary.
- Never log or persist secrets (PINs, passwords, OTPs, tokens).

See [`templates/plugin/`](https://github.com/crisim/P7mLinuxToolbox/tree/main/templates/plugin) in the host repository for a working skeleton.
