// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Collections.ObjectModel;
using System.Security.Cryptography.X509Certificates;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.Services;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Home chooser: Sign, Verify, Extract, Config.</summary>
public sealed partial class HomeViewModel : ViewModelBase
{
    private readonly Action _showSign;
    private readonly Action _showVerify;
    private readonly Action _showExtract;
    private readonly Action _showConfig;

    public HomeViewModel(UiStrings strings, Action showSign, Action showVerify, Action showExtract, Action showConfig)
    {
        Strings = strings;
        _showSign = showSign;
        _showVerify = showVerify;
        _showExtract = showExtract;
        _showConfig = showConfig;
    }

    public UiStrings Strings { get; }

    [RelayCommand]
    private void ShowSign() => _showSign();

    [RelayCommand]
    private void ShowVerify() => _showVerify();

    [RelayCommand]
    private void ShowExtract() => _showExtract();

    [RelayCommand]
    private void ShowConfig() => _showConfig();
}

/// <summary>Verify view: validates a signature and shows the ETSI report.</summary>
/// <remarks>The verification method is set automatically from the file type: .p7m/.p7s is CAdES, .pdf is PAdES, .xml is XAdES.</remarks>
public sealed partial class VerifyViewModel : ViewModelBase
{
    private readonly CadesOperations _cades = new();
    private readonly PadesOperations _pades = new();
    private readonly XadesOperations _xades = new();

    [ObservableProperty]
    private string _inputPath = string.Empty;

    [ObservableProperty]
    private string _trustAnchorPath = string.Empty;

    [ObservableProperty]
    private string _overallIndication = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _detectedMethod = string.Empty;

    public VerifyViewModel(UiStrings strings)
    {
        Strings = strings ?? throw new ArgumentNullException(nameof(strings));
        ReportLines = [];
        StatusMessage = Strings.StatusReady;
    }

    public UiStrings Strings { get; }

    public ObservableCollection<string> ReportLines { get; }

    partial void OnInputPathChanged(string value) => UpdateDetectedMethod();

    /// <summary>Detects the verification method from the file extension. A .p7m wrapping a signed PDF still verifies as CAdES (outer layer).</summary>
    public static DocumentFormat DetectMethod(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        if (ext.Equals(".p7m", StringComparison.OrdinalIgnoreCase) || ext.Equals(".p7s", StringComparison.OrdinalIgnoreCase))
            return DocumentFormat.Cades;
        if (ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            return DocumentFormat.Pades;
        if (ext.Equals(".xml", StringComparison.OrdinalIgnoreCase))
            return DocumentFormat.Xades;
        throw new InvalidOperationException($"Unsupported file type '{ext}'.");
    }

    public static string MethodDisplayName(DocumentFormat format) => format switch
    {
        DocumentFormat.Cades => "CAdES",
        DocumentFormat.Pades => "PAdES",
        DocumentFormat.Xades => "XAdES",
        _ => format.ToString().ToUpperInvariant()
    };

    /// <summary>Clears the form and report (Back navigation), so re-entering Verify starts fresh.</summary>
    public void Reset()
    {
        InputPath = string.Empty;
        TrustAnchorPath = string.Empty;
        OverallIndication = string.Empty;
        DetectedMethod = string.Empty;
        ReportLines.Clear();
        StatusMessage = Strings.StatusReady;
    }

    public async Task VerifyAsync(string inputPath, CancellationToken cancellationToken = default)
    {
        ReportLines.Clear();
        InputPath = inputPath;
        try
        {
            var method = DetectMethod(inputPath);
            var document = await File.ReadAllBytesAsync(inputPath, cancellationToken);
            var anchors = LoadTrustAnchor();
            var report = method switch
            {
                DocumentFormat.Cades => await _cades.VerifyAsync(new CadesVerifyOptions(document, null, false, anchors), cancellationToken),
                DocumentFormat.Pades => await _pades.VerifyAsync(new PadesVerifyOptions(document, false, anchors), cancellationToken),
                DocumentFormat.Xades => await _xades.VerifyAsync(new XadesVerifyOptions(document, null, false, anchors), cancellationToken),
                _ => throw new ArgumentOutOfRangeException(nameof(method))
            };
            OverallIndication = Overall(report).ToString();
            ReportLines.Add(OverallIndication);
            foreach (var signer in report.Signers)
            {
                ReportLines.Add($"[{signer.Index}] {signer.Indication} {signer.SignerSubject}");
                ReportLines.Add($"  signature valid: {signer.IsSignatureValid}, chain trusted: {signer.IsChainTrusted}");
                if (signer.SigningTime is { } time)
                    ReportLines.Add($"  signing time: {time:u}");
                if (!string.IsNullOrWhiteSpace(signer.SubIndication))
                    ReportLines.Add($"  sub-indication: {signer.SubIndication}");
                foreach (var error in signer.Errors)
                    ReportLines.Add($"  ! {error}");
                foreach (var warning in signer.Warnings)
                    ReportLines.Add($"  ~ {warning}");
                foreach (var counter in signer.CounterSignatures)
                    ReportLines.Add($"  counter [{counter.Index}] {counter.Indication} {counter.SignerSubject}");
            }
            StatusMessage = OverallIndication;
        }
        catch (Exception ex)
        {
            OverallIndication = string.Empty;
            ReportLines.Add($"Error: {ex.Message}");
            StatusMessage = ex.Message;
        }
    }

    private void UpdateDetectedMethod()
    {
        try
        {
            DetectedMethod = MethodDisplayName(DetectMethod(InputPath));
        }
        catch (InvalidOperationException)
        {
            DetectedMethod = string.Empty;
        }
    }

    private IReadOnlyList<X509Certificate2>? LoadTrustAnchor()
    {
        if (string.IsNullOrWhiteSpace(TrustAnchorPath))
            return null;
        return [X509CertificateLoader.LoadCertificate(File.ReadAllBytes(TrustAnchorPath))];
    }

    private static ValidationIndication Overall(ValidationReport report)
    {
        if (report.Signers.Count == 0)
            return ValidationIndication.Indeterminate;
        if (report.Signers.Any(s => s.Indication == ValidationIndication.TotalFailed))
            return ValidationIndication.TotalFailed;
        if (report.Signers.All(s => s.Indication == ValidationIndication.TotalPassed))
            return ValidationIndication.TotalPassed;
        return ValidationIndication.Indeterminate;
    }
}

/// <summary>Extract view: extracts the original document from an enveloped CAdES signature, or strips signatures from an XML file.</summary>
public sealed partial class ExtractViewModel : ViewModelBase
{
    private readonly CadesOperations _cades = new();
    private readonly XadesOperations _xades = new();

    [ObservableProperty]
    private string _inputPath = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public ExtractViewModel(UiStrings strings)
    {
        Strings = strings ?? throw new ArgumentNullException(nameof(strings));
        StatusMessage = Strings.StatusReady;
    }

    public UiStrings Strings { get; }

    /// <summary>Extracts the original document from a .p7m envelope, or strips signatures from an .xml file.</summary>
    /// <summary>Clears the form (Back navigation), so re-entering Extract starts fresh.</summary>
    public void Reset()
    {
        InputPath = string.Empty;
        StatusMessage = Strings.StatusReady;
    }

    public async Task ExtractAsync(string inputPath, string outputPath, CancellationToken cancellationToken = default)
    {
        try
        {
            var ext = Path.GetExtension(inputPath);
            var bytes = await File.ReadAllBytesAsync(inputPath, cancellationToken);
            byte[] content;
            if (ext.Equals(".p7m", StringComparison.OrdinalIgnoreCase) || ext.Equals(".p7s", StringComparison.OrdinalIgnoreCase))
                content = (await _cades.ExtractAsync(bytes, cancellationToken)).Content;
            else if (ext.Equals(".xml", StringComparison.OrdinalIgnoreCase))
                content = await _xades.StripSignaturesAsync(bytes, cancellationToken);
            else
                throw new InvalidOperationException($"Cannot extract from '{ext}' files: extraction supports .p7m envelopes, signature stripping supports .xml files. PDF signature removal is not supported.");
            await File.WriteAllBytesAsync(outputPath, content, cancellationToken);
            StatusMessage = outputPath;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }
}

/// <summary>Config: token library, PIN, language, the persisted TSA catalog and plugin settings views.</summary>
/// <remarks>Plugin settings (endpoint, tenant/domain, certificate id) belong here, not on the sign
/// form: signing only needs credentials, and the OTP is collected at sign time. Plugins persist
/// these values themselves; the host only renders the view they expose.</remarks>
public sealed partial class ConfigViewModel : ViewModelBase
{
    private readonly Action<string> _applyLanguage;
    private readonly string? _catalogPath;
    private readonly Action<TsaCatalog>? _saveCatalog;
    private readonly Func<IReadOnlyList<ISignaturePlugin>>? _pluginSource;
    private readonly string? _pluginsDir;
    private readonly TsaCatalog _catalog;
    private readonly SigningProfileCatalog _profiles;
    private readonly string? _signingProfilesPath;
    private readonly Action<SigningProfileCatalog>? _saveSigningProfiles;
    private bool _suppressLanguageApply;

    [ObservableProperty]
    private string _selectedLanguage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveTsaCommand))]
    private TsaProvider? _selectedTsa;

    [ObservableProperty]
    private string _tsaName = string.Empty;

    [ObservableProperty]
    private string _tsaUrl = string.Empty;

    [ObservableProperty]
    private string _tsaDescription = string.Empty;

    [ObservableProperty]
    private bool _tsaQualifiedClaim;

    [ObservableProperty]
    private string _tsaStatusMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPluginSettingsError))]
    private string _pluginSettingsStatusMessage = string.Empty;

    public ConfigViewModel(
        UiStrings strings,
        ToolConfig config,
        IReadOnlyList<string> languages,
        Action<string> applyLanguage,
        string? catalogPath = null,
        Action<TsaCatalog>? saveCatalog = null,
        Func<IReadOnlyList<ISignaturePlugin>>? pluginSource = null,
        string? pluginsDir = null,
        string? signingProfilesPath = null,
        ISmartCardReaderService? smartCardReader = null,
        Action<SigningProfileCatalog>? saveSigningProfiles = null,
        IPkcs11TokenScanner? tokenScanner = null,
        IPkcs11CardTester? cardTester = null,
        IPfxCertificateTester? pfxTester = null)
    {
        Strings = strings ?? throw new ArgumentNullException(nameof(strings));
        Config = config ?? throw new ArgumentNullException(nameof(config));
        Languages = languages;
        _selectedLanguage = languages.Count > 0 ? languages[0] : "en";
        _applyLanguage = applyLanguage;
        _catalogPath = catalogPath;
        _saveCatalog = saveCatalog;
        _pluginSource = pluginSource;
        _pluginsDir = pluginsDir;
        _saveSigningProfiles = saveSigningProfiles;
        // Keep test/custom catalogs self-contained: when a TSA catalog path is injected,
        // put the signing profiles beside it instead of writing to the real app data folder.
        _signingProfilesPath = signingProfilesPath
            ?? (catalogPath is not null
                ? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(catalogPath))!, "signing-profiles.json")
                : null);
        _catalog = TsaCatalogStore.LoadOrCreate(catalogPath);
        _profiles = SigningProfileStore.LoadOrCreate(_signingProfilesPath);
        Tsas = new ObservableCollection<TsaProvider>(_catalog.Providers);
        PluginSettings = [];
        Pkcs11 = new Pkcs11ConfigViewModel(Strings, Config, _profiles, PersistProfiles, smartCardReader, tokenScanner, cardTester);
        Pfx = new PfxConfigViewModel(Strings, _profiles, PersistProfiles, pfxTester);
        SigningTabs =
        [
            new ConfigTab(Strings, "Gui_ConfigSigningPkcs11", Pkcs11),
            new ConfigTab(Strings, "Gui_ConfigSigningPfx", Pfx)
        ];
        _selectedTsa = _catalog.SelectedProvider;
        LoadEditor(_selectedTsa);
        ApplyConfigTsa();
        LoadPluginSettings();
    }

    public UiStrings Strings { get; }

    public ToolConfig Config { get; }

    public IReadOnlyList<string> Languages { get; }

    /// <summary>Signing sub-tabs: built-in PKCS#11 and PFX, then one tab per plugin with a settings view.</summary>
    public ObservableCollection<ConfigTab> SigningTabs { get; }

    public Pkcs11ConfigViewModel Pkcs11 { get; }

    public PfxConfigViewModel Pfx { get; }

    public TsaCatalog Catalog => _catalog;

    /// <summary>Signing profiles shared with the Sign page (cards and PFX files).</summary>
    public SigningProfileCatalog SigningProfiles => _profiles;

    public ObservableCollection<TsaProvider> Tsas { get; }

    /// <summary>Plugin-provided settings sections, in plugin discovery order.</summary>
    public ObservableCollection<PluginSettingsEntry> PluginSettings { get; }

    public bool HasPluginSettings => PluginSettings.Count > 0;

    public bool HasPluginSettingsError => !string.IsNullOrWhiteSpace(PluginSettingsStatusMessage);

    internal void SyncLanguage(string language)
    {
        _suppressLanguageApply = true;
        try
        {
            SelectedLanguage = language;
        }
        finally
        {
            _suppressLanguageApply = false;
        }
        foreach (var tab in SigningTabs)
            tab.RefreshHeader();
    }

    partial void OnSelectedLanguageChanged(string value)
    {
        if (!_suppressLanguageApply)
            _applyLanguage(value);
    }

    partial void OnSelectedTsaChanged(TsaProvider? value)
    {
        if (value is not null)
            _catalog.SelectedId = value.Id;
        LoadEditor(value);
        ApplyConfigTsa();
        Persist();
    }

    /// <summary>Discovers plugins once and keeps only those that expose a settings view.</summary>
    private void LoadPluginSettings()
    {
        IReadOnlyList<ISignaturePlugin> plugins;
        var diagnostics = new List<PluginLoadDiagnostic>();
        try
        {
            plugins = _pluginSource is not null
                ? _pluginSource()
                : PluginLoader.LoadFromDirectory(
                    _pluginsDir ?? Path.Combine(AppContext.BaseDirectory, "plugins"),
                    diagnostics.Add);
        }
        catch (Exception ex)
        {
            PluginSettingsStatusMessage = ex.Message;
            return;
        }

        if (diagnostics.Count > 0)
            PluginSettingsStatusMessage = string.Join(
                Environment.NewLine,
                diagnostics.Select(d => Strings.PluginSkipped(Path.GetFileName(d.Path), d.Message)));

        foreach (var plugin in plugins)
        {
            if (plugin is not IPluginSettingsViewProvider provider)
                continue;

            try
            {
                var entry = new PluginSettingsEntry(
                    plugin.Id,
                    plugin.DisplayName,
                    provider.CreateSettingsView());
                PluginSettings.Add(entry);
                SigningTabs.Add(new ConfigTab(entry.DisplayName, entry.View));
            }
            catch (Exception ex)
            {
                PluginSettingsStatusMessage = $"{plugin.DisplayName}: {ex.Message}";
            }
        }

        OnPropertyChanged(nameof(HasPluginSettings));
    }

    private void LoadEditor(TsaProvider? provider)
    {
        TsaName = provider?.Name ?? string.Empty;
        TsaUrl = provider?.Url ?? string.Empty;
        TsaDescription = provider?.Description ?? string.Empty;
        TsaQualifiedClaim = provider?.QualifiedClaim ?? false;
    }

    [RelayCommand]
    private void AddTsa()
    {
        try
        {
            var id = GenerateId(TsaName);
            var provider = new TsaProvider(id, TsaName, TsaUrl, TsaDescription, TsaQualifiedClaim);
            _catalog.Providers.Add(provider);
            Tsas.Add(provider);
            _catalog.SelectedId = provider.Id;
            SelectedTsa = provider;
            TsaStatusMessage = Strings.TsaStatus;
        }
        catch (Exception ex)
        {
            TsaStatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void SaveTsa()
    {
        try
        {
            if (SelectedTsa is null)
            {
                AddTsa();
                return;
            }

            var provider = new TsaProvider(
                SelectedTsa.Id,
                TsaName,
                TsaUrl,
                TsaDescription,
                TsaQualifiedClaim);
            var catalogIndex = _catalog.Providers.FindIndex(p => string.Equals(p.Id, provider.Id, StringComparison.OrdinalIgnoreCase));
            if (catalogIndex >= 0)
                _catalog.Providers[catalogIndex] = provider;
            var listIndex = Tsas.IndexOf(SelectedTsa);
            if (listIndex >= 0)
                Tsas[listIndex] = provider;
            SelectedTsa = provider;
            TsaStatusMessage = Strings.TsaStatus;
        }
        catch (Exception ex)
        {
            TsaStatusMessage = ex.Message;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRemoveTsa))]
    private void RemoveTsa()
    {
        var provider = SelectedTsa;
        if (provider is null)
            return;
        _catalog.Providers.Remove(provider);
        Tsas.Remove(provider);
        SelectedTsa = Tsas.FirstOrDefault();
        TsaStatusMessage = Strings.TsaStatus;
    }

    private bool CanRemoveTsa() => SelectedTsa is not null;

    private string GenerateId(string name)
    {
        var slug = new string((name ?? string.Empty)
            .ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray())
            .Trim('-');
        if (string.IsNullOrWhiteSpace(slug))
            slug = "tsa";
        var id = slug;
        var suffix = 2;
        while (_catalog.Providers.Any(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)))
            id = $"{slug}-{suffix++}";
        return id;
    }

    private void ApplyConfigTsa() => Config.TsaUrl = _catalog.SelectedProvider?.Url;

    private void Persist()
    {
        if (_saveCatalog is not null)
            _saveCatalog(_catalog);
        else
            TsaCatalogStore.Save(_catalog, _catalogPath);
    }

    private void PersistProfiles()
    {
        if (_saveSigningProfiles is not null)
            _saveSigningProfiles(_profiles);
        else
            SigningProfileStore.Save(_profiles, _signingProfilesPath);
    }
}

/// <summary>One plugin-owned settings section shown on the host Config page.</summary>
public sealed class PluginSettingsEntry
{
    public PluginSettingsEntry(string id, string displayName, object view)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
        View = view ?? throw new ArgumentNullException(nameof(view));
    }

    public string Id { get; }

    public string DisplayName { get; }

    /// <summary>Plugin-created view; the host only places it in a <c>ContentControl</c>.</summary>
    public object View { get; }
}
