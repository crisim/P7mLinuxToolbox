# Plugin template

Skeleton for an **external** signature plugin (e.g., ArubaSign via HTTPS).
Copy this folder to a **new repository** — provider code must not live in the host repo.

## Use it

1. Copy `templates/plugin/` to your new repo, rename the project/classes/ids
   (e.g., `template-remote` → `aruba-sign`).
2. Reference the host contracts: keep the `ProjectReference` to
   `P7mLinuxToolbox.Core` while developing, or a `P7mLinuxToolbox.Core`
   NuGet `PackageReference` once published.
3. Implement in `TemplateSignaturePlugin.ConnectAsync`:
   - your HTTPS login (`base-url`, `credential-id`, OAuth2 tokens),
   - the OTP step via the `prompt` callback (Aruba-style),
   - certificate/chain download.
4. Implement in `TemplateRemoteSigner.SignAsync`: the HTTPS `signHash` call
   returning raw signature bytes. Never log secrets, PINs, OTPs, or tokens.
5. Optional GUI: see `TemplatePluginViewProvider.cs.example` — add an Avalonia
   reference in **your** repo and return your login/config `Control`.
6. Ship the plugin DLL: the host loads `*.dll` from its `plugins/` folder via
   `PluginLoader.LoadFromDirectory` and calls `ConnectAsync`. CLI/GUI select it
   by `Id` (`--plugin <id> --plugin-opt key=value`).

## Verify

```bash
dotnet build <YourPlugin>.csproj -c Release
# drop the DLL into the host's plugins/ folder and sign with --plugin <id>
```
