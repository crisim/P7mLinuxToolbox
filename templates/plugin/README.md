# Plugin template

Skeleton for an **external** signature plugin (e.g., ArubaSign via HTTPS).
Copy this folder to a **new repository** — provider code must not live in the host repo.

## Reference the host contracts

Default: NuGet package (requires published `P7mLinuxToolbox.Core 0.1.0-alpha` or later on nuget.org):

```xml
<PackageReference Include="P7mLinuxToolbox.Core" Version="0.1.0-alpha" />
```

Local development before first publish (or against an unreleased checkout):
comment the `PackageReference` in `P7mLinuxToolbox.Plugin.Template.csproj`
and uncomment the `ProjectReference` fallback.

## Use it

1. Copy `templates/plugin/` to your new repo, rename the project/classes/ids
   (e.g., `template-remote` → `aruba-sign`).
2. Implement in `TemplateSignaturePlugin.ConnectAsync`:
   - your HTTPS login (`base-url`, `credential-id`, OAuth2 tokens),
   - the OTP step via the `prompt` callback (Aruba-style),
   - certificate/chain download.
3. Implement in `TemplateRemoteSigner.SignAsync`: the HTTPS `signHash` call
   returning raw signature bytes. Never log secrets, PINs, OTPs, or tokens.
4. Optional GUI: see `TemplatePluginViewProvider.cs.example` — add an Avalonia
   reference in **your** repo and return your login/config `Control`.
5. Ship the plugin DLL: the host loads `*.dll` from its `plugins/` folder via
   `PluginLoader.LoadFromDirectory` and calls `ConnectAsync`. CLI/GUI select it
   by `Id` (`--plugin <id> --plugin-opt key=value`).

## Verify

```bash
dotnet build <YourPlugin>.csproj -c Release
# drop the DLL into the host's plugins/ folder and sign with --plugin <id>
```
