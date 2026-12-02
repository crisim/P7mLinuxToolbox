# AGENTS.md — P7mLinuxToolbox

## Comandi verificati
- `dotnet build P7mLinuxToolbox.slnx -c Release`
- `dotnet test P7mLinuxToolbox.slnx -c Release`
- Test singola classe: `dotnet test tests/P7mLinuxToolbox.Tests/P7mLinuxToolbox.Tests.csproj -c Release --filter FullyQualifiedName~CoreContractsTests`
- Elenco test: aggiungere `--list-tests` allo stesso comando sul progetto test.
- La soluzione è `P7mLinuxToolbox.slnx` (XML di SDK 11). `tasks/todo.md` cita ancora `.sln`: non usare quel nome.

## Struttura reale
- `src/P7mLinuxToolbox.Core` contiene solo `Abstractions/` (nessuna implementazione). CLI e GUI referenziano Core, mai il contrario.
- `src/P7mLinuxToolbox.Cli/Program.cs` è ancora `Hello, World!`: i comandi `sign/verify/extract/countersign/tokens` sono pianificati, non esistenti.
- GUI Avalonia 12.0.4: bootstrap in `src/P7mLinuxToolbox.Gui/Program.cs` (`UsePlatformDetect`, `WithInterFont`, compiled bindings). Il `WinExe` è cross-platform.

## Decisioni da non ridevidere
- TFM `net10.0` con SDK 11.0.100; SimpleSign 0.19.0 supporta net8/net10, non passare a net11 senza verifica.
- SimpleSign è il motore ETSI per CAdES/XAdES/PAdES; BouncyCastle 2.7.0 solo per estrazione/ispezione `.p7m`. Non reimplementare gli standard a mano.
- Token via `SimpleSign.Signers.Pkcs11` (`IExternalSigner`), non con un adattatore Pkcs11Interop.
- Prima di aggiungere/aggiornare pacchetti NuGet o cambiare policy di firma/validazione, chiedere (`docs/spec.md` → Boundaries).

## Documenti vs codice
- I nomi e l'esempio in `docs/spec.md`/`tasks/plan.md` sono indicativi e in parte non compilabili. Il contratto vero è `src/P7mLinuxToolbox.Core/Abstractions/`: `CadesSignOptions(Content, Pkcs11SignerSpec Signer, CadesContentType ContentType, AdesLevel Level)`, `CadesSignResult`, `SignerValidationResult`.

## Test e segreti
- I test token pianificati usano trait `Category=Token` e variabile `P7M_PKCS11_LIBRARY`; senza la variabile vanno saltati, non falliti.
- PIN e chiavi private mai in log, test o commit. `.gitignore` esclude `*.pem`, `*.pfx`, `*.key`, `*.pin`, `samples/`.
- Non esistono ancora CI, lockfile o README: la verifica è locale build+test.

## Fonti di verità
- `docs/spec.md` (ambito/vincoli), `tasks/plan.md` (architettura), `tasks/todo.md` (stato task e checkpoint).
