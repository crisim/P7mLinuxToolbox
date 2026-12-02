# AGENTS.md — P7mLinuxToolbox

## Gortex
- Usare i tool MCP Gortex (`tools.gortex.*`) per esplorazione, lettura, ricerca e analisi del codice; non sostituirli con shell grep/read quando il grafo può servire. Mai usare `gortex call` come CLI.
- Sequenza: `explore({operation:"task", task:...})` → `search({operation:"symbols"|"text"})` → `read({operation:"source"|"symbols"})` → `relations`/`trace` → `change({operation:"impact"})` prima di modificare → `change({operation:"detect"|"guards"|"tests"})` dopo.
- Se il grafo è `repo_loading` o stale, usare `workspace({operation:"index"})` per lo stato e, se serve, `workspace_admin({operation:"reindex"})`; non avviare daemon, non ritrackare il repo.
- `output:{format:"gcx"}` mantiene compatte le risposte Gortex.

## Workflow
- Fare **commit incrementali per task**: ogni task completato e verificato va committato separatamente, con `tasks/todo.md` aggiornato nello stesso commit o in commit docs strettamente collegato.

## Comandi verificati
- `dotnet build P7mLinuxToolbox.slnx -c Release`
- `dotnet test P7mLinuxToolbox.slnx -c Release`
- Test singola classe: `dotnet test tests/P7mLinuxToolbox.Tests/P7mLinuxToolbox.Tests.csproj -c Release --filter FullyQualifiedName~CoreContractsTests`
- Elenco test: aggiungere `--list-tests` allo stesso comando sul progetto test.
- La soluzione è `P7mLinuxToolbox.slnx` (XML di SDK 11): non usare il nome `.sln`.

## Struttura reale
- `src/P7mLinuxToolbox.Core/Abstractions/` sono i contratti; `CadesOperations.cs` è la facade reale su SimpleSign (sign/verify/extract/countersign). CLI e GUI referenziano Core, mai il contrario.
- CLI implementata in `src/P7mLinuxToolbox.Cli/Program.cs`: comandi `sign/verify/extract/countersign/tokens`, supporto `--pfx` per test/offline e `--library/--pin` per token PKCS#11.
- GUI Avalonia 12.0.4: bootstrap in `src/P7mLinuxToolbox.Gui/Program.cs` (`UsePlatformDetect`, `WithInterFont`, compiled bindings). Il `WinExe` è cross-platform.

## Decisioni da non ridevidere
- TFM `net10.0` con SDK 11.0.100; SimpleSign 0.19.0 supporta net8/net10, non passare a net11 senza verifica.
- SimpleSign è il motore ETSI per CAdES/XAdES/PAdES; BouncyCastle 2.7.0 solo per estrazione/ispezione `.p7m`. Non reimplementare gli standard a mano.
- Token via `SimpleSign.Signers.Pkcs11` (`IExternalSigner`), non con un adattatore Pkcs11Interop. `CadesOperations` supporta certificato in memoria o token PKCS#11 per sign/verify/extract/countersign; `Pkcs11TokenProvider` lista token/certificati. Solo `AdesLevel.BasicB` è implementato: gli altri livelli lanciano `NotSupportedException`.
- Prima di aggiungere/aggiornare pacchetti NuGet o cambiare policy di firma/validazione, chiedere (`docs/spec.md` → Boundaries).

## Documenti vs codice
- I nomi e l'esempio in `docs/spec.md`/`tasks/plan.md` sono indicativi e in parte non compilabili. Contratti veri in `src/P7mLinuxToolbox.Core/Abstractions/`: `CadesSignOptions(..., Certificate?)`, `CadesVerifyOptions(..., TrustAnchors?)`, `CadesCounterSignOptions(Signature, Signer?, SignerIndex, Certificate?)`, `CadesSignResult(...)`, `ExtractionResult(Content, WasEnveloped)`.

## Test e segreti
- I test token usano `[Trait("Category","Token")]` e variabili `P7M_PKCS11_LIBRARY` + `P7M_PKCS11_PIN`; senza variabili passano con messaggio esplicito (no fail).
- PIN e chiavi private mai in log, test o commit. `.gitignore` esclude `*.pem`, `*.pfx`, `*.key`, `*.pin`, `samples/`.
- Non esistono ancora CI, lockfile o README: la verifica è locale build+test.

## Fonti di verità
- `docs/spec.md` (ambito/vincoli), `tasks/plan.md` (architettura), `tasks/todo.md` (stato task e checkpoint).
