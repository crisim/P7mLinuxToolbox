# Plugin template

Skeleton for an **external** signature plugin (for example, an HTTPS remote signer).
Copy this folder to a **new repository** — provider code must not live in the host repo.

## Reference the host contracts

Default: NuGet package (requires published `P7mLinuxToolbox.PluginContracts 0.4.1` or later on nuget.org):

```xml
<PackageReference Include="P7mLinuxToolbox.PluginContracts" Version="0.4.1" />
```

Local development before first publish (or against an unreleased checkout):
comment the `PackageReference` in `P7mLinuxToolbox.Plugin.Template.csproj`
and uncomment the `ProjectReference` fallback.

## Packaging rules

1. **Version match is enforced.** Your plugin assembly's informational version must equal the host
   plugin-contracts version. The template sets `<Version>0.4.1</Version>`; keep it in sync with the host/contracts release.
   `PluginLoader` discards a plugin whose version differs and reports the mismatch.
2. **One folder per plugin.** Deploy `plugins/<plugin-id>/<YourPlugin>.dll` plus any private
   dependencies. Do not put Core, Avalonia, the MVVM toolkit, or BCL DLLs there: the host supplies
   them.
3. **Private dependencies are allowed.** Any other DLL next to your plugin is loaded in your
   plugin's isolated `AssemblyLoadContext`; if it is missing there, the host application fallback
   still resolves assemblies already available to the main program.
4. **Shared assemblies** are `P7mLinuxToolbox.PluginContracts`, `P7mLinuxToolbox.Core`, `Avalonia*`, `CommunityToolkit.Mvvm`, and the
   BCL/runtime (`System.*`, `Microsoft.Win32.*`, `netstandard`, `mscorlib`). They always come from
   the host, so use the host's exact versions.
5. **Keep provider types private.** Only host-contract types may cross the boundary; HTTP/JSON DTOs,
   SOAP helpers, and provider-specific types stay inside the plugin.

## Use it

1. Copy `templates/plugin/` to your new repo, rename the project/classes/ids
   (e.g., `template-remote` → `remote-sign`).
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
   `Control`); no `Avalonia.Desktop` or theme package is needed. View models
   derive from `CommunityToolkit.Mvvm.ObservableObject` (package version
   `8.4.2`, same as the host); the loader always resolves the toolkit from the
   host process.
   Additionally, implement `IPluginSettingsViewProvider` on the plugin class
   to contribute a **Config-page** settings view for non-secret connection
   options (endpoint, tenant/domain, certificate id); `TemplateSettingsView*`
   is a one-field (endpoint) sample. Keep credentials and OTP on the sign-time
   view; the plugin persists its own settings and the host never reads or
   stores them.
6. Ship the plugin: copy the built DLL (and any private dependencies) to
   `plugins/<plugin-id>/`. The host loads each subfolder via
   `PluginLoader.LoadFromDirectory` and calls `ConnectAsync`. CLI/GUI select it
   by `Id` (`--plugin <id> --plugin-opt key=value`).

## Verify

```bash
dotnet build <YourPlugin>.csproj -c Release
# copy the DLL into the host's plugins/<plugin-id>/ folder and sign with --plugin <id>
```
