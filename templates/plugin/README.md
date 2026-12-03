# Plugin template

Skeleton for an **external** signature plugin (e.g., ArubaSign via HTTPS).
Copy this folder to a **new repository** — provider code must not live in the host repo.

## Reference the host contracts

Default: NuGet package (requires published `P7mLinuxToolbox.Core 0.1.0` or later on nuget.org):

```xml
<PackageReference Include="P7mLinuxToolbox.Core" Version="0.1.0" />
```

Local development before first publish (or against an unreleased checkout):
comment the `PackageReference` in `P7mLinuxToolbox.Plugin.Template.csproj`
and uncomment the `ProjectReference` fallback.

## Use it

1. Copy `templates/plugin/` to your new repo, rename the project/classes/ids
   (e.g., `template-remote` → `aruba-sign`).
2. Declare what the GUI should collect via `IPluginAuthRequirements`:
   the template uses `Custom` and ships its own login view (a copy of the host
   standard form: `TemplateLoginView*.*.example` — rename to real files, restyle
   freely). If you delete the custom view, declare `UsernamePassword` or
   `UsernamePasswordOtp` instead and the host shows its own standard control.
   Both paths pass `username`, `password`, and `otp` options (same keys work
   from CLI `--plugin-opt`).
3. Implement in `TemplateSignaturePlugin.ConnectAsync`:
   - your HTTPS login (`base-url`, `credential-id`, OAuth2 tokens),
   - the OTP step (collected `otp` option first, `prompt` callback fallback),
   - certificate/chain download.
4. Implement in `TemplateRemoteSigner.SignAsync`: the HTTPS `signHash` call
   returning raw signature bytes. Never log secrets, PINs, OTPs, or tokens.
5. Optional GUI: see `TemplatePluginViewProvider.cs.example` — implement
   `ISignaturePluginViewProvider` **on the plugin class** (a separate provider
   class is never discovered) and return your login/config `Control` from your
   own repo. Add `<PackageReference Include="Avalonia" Version="12.0.4" />`
   there (never in the host), matching the host version exactly, or the host
   will not recognize your view as a `Control`. If that view implements
   `IPluginOptionsSource`, its `GetOptions()` dictionary is passed
   to `ConnectAsync`.
6. Ship the plugin DLL: the host loads `*.dll` from its `plugins/` folder via
   `PluginLoader.LoadFromDirectory` and calls `ConnectAsync`. CLI/GUI select it
   by `Id` (`--plugin <id> --plugin-opt key=value`).

## Verify

```bash
dotnet build <YourPlugin>.csproj -c Release
# drop the DLL into the host's plugins/ folder and sign with --plugin <id>
```
