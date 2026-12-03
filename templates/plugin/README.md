# Plugin template

Skeleton for an **external** signature plugin (e.g., ArubaSign via HTTPS).
Copy this folder to a **new repository** — provider code must not live in the host repo.

## Reference the host contracts

Default: NuGet package (requires published `P7mLinuxToolbox.Core 0.2.0` or later on nuget.org):

```xml
<PackageReference Include="P7mLinuxToolbox.Core" Version="0.2.0" />
```

Local development before first publish (or against an unreleased checkout):
comment the `PackageReference` in `P7mLinuxToolbox.Plugin.Template.csproj`
and uncomment the `ProjectReference` fallback.

## Use it

1. Copy `templates/plugin/` to your new repo, rename the project/classes/ids
   (e.g., `template-remote` → `aruba-sign`).
2. Declare what the GUI should collect via `IPluginAuthRequirements`:
   the template uses `Custom` and ships its own working login view
   (`TemplateLoginView*` — a copy of the host standard form, restyle freely).
   If you delete the custom view (and the `ISignaturePluginViewProvider`
   implementation on the plugin class), declare `UsernamePassword` or
   `UsernamePasswordOtp` instead and the host shows its own standard control.
   Both paths pass `username`, `password`, and `otp` options (same keys work
   from CLI `--plugin-opt`).
3. Implement in `TemplateSignaturePlugin.ConnectAsync`:
   - your HTTPS login (`base-url`, `credential-id`, OAuth2 tokens),
   - the OTP step (collected `otp` option first, `prompt` callback fallback),
   - certificate/chain download.
4. Implement in `TemplateRemoteSigner.SignAsync`: the HTTPS `signHash` call
   returning raw signature bytes. Never log secrets, PINs, OTPs, or tokens.
5. Custom GUI view: `TemplateLoginView*` is live — the plugin class implements
   `ISignaturePluginViewProvider` (a separate provider class is never
   discovered) and returns it. It implements `IPluginOptionsSource`, so its
   `GetOptions()` dictionary is passed to `ConnectAsync`. The template
   references `<PackageReference Include="Avalonia" Version="12.0.4" />`
   (matching the host exactly, or the host will not recognize your view as a
   `Control`); no `Avalonia.Desktop` or theme package is needed.
   Additionally, implement `IPluginSettingsViewProvider` on the plugin class
   to contribute a **Config-page** settings view for non-secret connection
   options (endpoint, tenant/domain, certificate id); `TemplateSettingsView*`
   is a one-field (endpoint) sample. Keep credentials and OTP on the sign-time
   view; the plugin persists its own settings and the host never reads or
   stores them.
6. Ship the plugin DLL: the host loads `*.dll` from its `plugins/` folder via
   `PluginLoader.LoadFromDirectory` and calls `ConnectAsync`. CLI/GUI select it
   by `Id` (`--plugin <id> --plugin-opt key=value`).

## Verify

```bash
dotnet build <YourPlugin>.csproj -c Release
# drop the DLL into the host's plugins/ folder and sign with --plugin <id>
```
