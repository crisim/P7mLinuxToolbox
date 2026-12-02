# Spec: P7mLinuxToolbox

## Objective

Toolbox cross-platform in .NET per gestire buste **CAdES/P7M**, **PAdES** e **XAdES** con firma su dispositivo hardware (token/smart card/HSM via PKCS#11).

Utente target: chi lavora su Linux con firme elettroniche e deve firmare, controfirmare, verificare ed estrarre il documento originale da una busta. Sviluppo su Windows, **target di produzione Linux**.

Risultato atteso: una libreria riutilizzabile + una CLI + una GUI Avalonia, con un primo incremento funzionante sorretto da test automatici.

### Assumption (da correggere ora se sbagliate)

1. Target framework `net10.0` (LTS, cross-platform); SDK locale è 11.0.100 con runtime 10.0.15 installato.
2. Nome progetto/assembly/package: `P7mLinuxToolbox`; la cartella resta `D:\repos\Pcks11LinuxToolbox`.
3. Motore per CAdES/XAdES/PAdES: **SimpleSign 0.19.0** (MIT, net8/net10, ETSI EN 319 122/132/142).
4. Accesso al token: pacchetto **`SimpleSign.Signers.Pkcs11`** (usa il driver PKCS#11 del vendor; niente Pkcs11Interop, scelta confermata).
5. BouncyCastle.Cryptography resta come **layer di interoperabilità** per lettura/estrazione di `.p7m` legacy e ispezione CMS grezza (l'idea iniziale resta utile, ma non implementiamo da zero gli standard ETSI).
6. GUI: **Avalonia 12.x** (Windows + Linux + macOS). PAdES richiede visualizzazione PDF e posizionamento campi firma visibili.
7. Primo incremento: solo **CAdES B-B / P7M** (firma, verifica, estrazione, controfirma). Timestamp/LTV (B-T/B-LT/B-LTA) sono una fase successiva.
8. In assenza di TSA configurato, le firme sono **B-B** (nessun timestamp): scelta conservativa e testabile offline.
9. La controfirma PAdES è modellata come **firme successive nello stesso PDF** (semantica usuale del formato), non come attributo CMS `counterSignature`.

## Tech Stack

| Componente | Scelta | Perché |
|---|---|---|
| Linguaggio / TFM | C# / `net10.0` | LTS, cross-platform, compatibile con SimpleSign |
| Motore firme | `SimpleSign` 0.19.0 | Copre CAdES/XAdES/PAdES B-B/T/LT/LTA + validazione ETSI |
| Token | `SimpleSign.Signers.Pkcs11` 0.19.0 | `IExternalSigner` pronto, cross-platform, no dipendenze native extra |
| Interop P7M | `BouncyCastle.Cryptography` 2.7.0 | Estrazione contenuto e ispezione CMS legacy |
| GUI | Avalonia 12.2.x + Avalonia.Desktop + Themes.Fluent | Target Linux reale |
| PDF viewer (PAdES) | Da scegliere: WebView2+PDF.js o viewer nativo Avalonia | Necessario per visualizzare PDF e piazzare campi firma visibili |
| Test | xUnit + Microsoft.NET.Test.Sdk | Standard .NET |
| Dipendenze Linux runtime | `opensc`, `pcscd`, `libpcsclite1`, driver del token | Servono per PKCS#11 su Linux |

## Commands

```bash
# Build e test (dalla root della soluzione)
dotnet build P7mLinuxToolbox.slnx -c Release
dotnet test  P7mLinuxToolbox.slnx -c Release

# CLI (esempi)
dotnet run --project src/P7mLinuxToolbox.Cli -- sign   --input documento.pdf --output documento.pdf.p7m --library /usr/lib/opensc-pkcs11.so --pin "$PIN"
dotnet run --project src/P7mLinuxToolbox.Cli -- verify --input documento.pdf.p7m
dotnet run --project src/P7mLinuxToolbox.Cli -- extract --input documento.pdf.p7m --output documento.pdf
dotnet run --project src/P7mLinuxToolbox.Cli -- countersign --input documento.pdf.p7m --signer-index 0 --output documento.counter.p7m --library /usr/lib/opensc-pkcs11.so --pin "$PIN"
dotnet run --project src/P7mLinuxToolbox.Cli -- tokens --library /usr/lib/opensc-pkcs11.so

# GUI
dotnet run --project src/P7mLinuxToolbox.Gui

# Pubblicazione Linux (fase packaging)
dotnet publish src/P7mLinuxToolbox.Cli -c Release -r linux-x64 --self-contained false
```

## Project Structure

```
Pcks11LinuxToolbox/
├─ docs/spec.md              # questa specifica
├─ tasks/plan.md             # piano di implementazione
├─ tasks/todo.md             # checklist dei task
├─ README.md                 # prerequisiti Linux/Windows, esempi
├─ P7mLinuxToolbox.slnx
├─ src/
│  ├─ P7mLinuxToolbox.Core/  # API: facade CAdES/PAdES/XAdES + interop P7M + modelli
│  ├─ P7mLinuxToolbox.Cli/   # comandi sign/verify/extract/countersign/tokens
│  └─ P7mLinuxToolbox.Gui/   # app Avalonia
├─ tests/
│  └─ P7mLinuxToolbox.Tests/ # xUnit, certificati self-signed in memoria + SoftHSM2 opzionale
└─ samples/                  # file di esempio generati dai test (non commit)
```

## Code Style

- Namespace file-scoped: `namespace P7mLinuxToolbox.Core;`; tipi pubblici in file dedicati.
- Opzioni come `record` immutabili; risultati come `record` con `Indication`/`SubIndication` ETSI.
- Async ovunque ci sia I/O: `Task`/`ValueTask` + `CancellationToken`.
- Nessun PIN o password nei log; eccezioni con messaggi che non rivelano segreti.
- Esempio:

```csharp
using P7mLinuxToolbox.Core;

var result = await CadesOperations.SignAsync(
    new CadesSignOptions(
        Content: File.ReadAllBytes("documento.pdf"),
        LibraryPath: "/usr/lib/opensc-pkcs11.so",
        Pin: pin,
        Level: AdesLevel.BasicB,
        Enveloped: true),
    cancellationToken);

await File.WriteAllBytesAsync("documento.pdf.p7m", result.Signature);
```

## Testing Strategy

- **Unit**: firma/verifica/estrazione/controfirma B-B con certificato self-signed in memoria (nessun hardware). Copertura obiettivo: ≥80% sul Core.
- **Integrazione token**: SoftHSM2 via variabile `P7M_PKCS11_LIBRARY`; se non configurata il test viene saltato con `[Trait("Category","Token")]`.
- **Conformità**: validazione con `CadesSignatureValidator` di SimpleSign; controllo byte-identico del contenuto estratto.
- **GUI**: smoke test di costruzione ViewModel (no UI automation nel primo incremento).
- Ogni incremento deve finire con `dotnet test` verde e `dotnet build` pulito.

## Boundaries

- **Always**: eseguire build/test prima di ogni commit; validare input (path, dimensioni, PIN vuoto); dispose di sessioni/token; usare solo API pubbliche dei pacchetti.
- **Ask first**: aggiungere dipendenze NuGet, cambiare policy di firma/validazione, configurare TSA/ancore di fiducia, modificare CI o packaging.
- **Never**: committare PIN/password/certificati privati; disattivare i controlli di policy di SimpleSign; modificare vendor directory; rimuovere test che falliscono senza approvazione.

## Success Criteria

1. `dotnet build P7mLinuxToolbox.slnx -c Release` senza errori.
2. `dotnet test P7mLinuxToolbox.slnx -c Release` verde.
3. Una CLI `sign` produce un `.p7m` enveloped verificabile da `verify`.
4. `extract` restituisce byte-identico il file originale.
5. `countersign` aggiunge una controfirma CAdES validata come tale.
6. Con `P7M_PKCS11_LIBRARY` configurato, la firma avviene via token e la chiave privata non lascia il dispositivo.
7. La GUI avalonica apre un file, mostra il report di validazione ed esegue firma/estrazione.

## Open Questions

- URL TSA da usare per B-T/LT/LTA (serve solo dalla fase LTV).
- Quali CA/ancore di fiducia considerare affidabili (system roots, bundle aziendale, eIDAS LOTL?).
- Modelli di token da certificare (OpenSC, SafeNet, YubiKey, HSM).
- Lingua GUI: italiano, inglese o bilingual.
- PAdES: quali campi firma visibili servono (testo, grafica, immagine, posizione/pagina)? Serve preview PDF integrata in GUI con selezione area firma?
