// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.Services;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>One tab on the Config page. Static tabs use a resource key; plugin tabs use the plugin display name.</summary>
public sealed class ConfigTab : ViewModelBase
{
    private readonly UiStrings? _strings;
    private readonly string? _headerKey;

    public ConfigTab(string header, object content)
    {
        HeaderLiteral = header ?? throw new ArgumentNullException(nameof(header));
        Content = content ?? throw new ArgumentNullException(nameof(content));
    }

    public ConfigTab(UiStrings strings, string headerKey, object content)
    {
        _strings = strings ?? throw new ArgumentNullException(nameof(strings));
        _headerKey = headerKey ?? throw new ArgumentNullException(nameof(headerKey));
        Content = content ?? throw new ArgumentNullException(nameof(content));
    }

    private string? HeaderLiteral { get; }

    public string Header => _headerKey is null ? HeaderLiteral ?? string.Empty : _strings![_headerKey];

    public object Content { get; }

    public void RefreshHeader() => OnPropertyChanged(nameof(Header));
}

/// <summary>A detected smart card, annotated with the saved profile that matches its ATR.</summary>
public sealed class DetectedCardEntry
{
    public DetectedCardEntry(DetectedSmartCard card, SmartCardProfile? savedProfile, ulong? tokenSlotId = null)
    {
        ReaderName = card.ReaderName;
        Atr = card.Atr;
        IsSoftwareToken = card.IsSoftwareToken;
        ModulePath = card.ModulePath ?? string.Empty;
        SavedProfile = savedProfile;
        TokenSlotId = tokenSlotId;
    }

    public string ReaderName { get; }
    public string Atr { get; }
    public bool IsSoftwareToken { get; }
    public string ModulePath { get; }
    public SmartCardProfile? SavedProfile { get; }
    public ulong? TokenSlotId { get; }
    public bool IsKnown => SavedProfile is not null;
    public string KnownAs => SavedProfile?.Name ?? string.Empty;
    public string DriverPath => SavedProfile?.DriverPath ?? string.Empty;
}

/// <summary>Config / Signing / PKCS#11: detect cards through PC/SC and keep ATR-to-driver profiles.</summary>
public sealed partial class Pkcs11ConfigViewModel : ViewModelBase
{
    private readonly UiStrings _strings;
    private readonly ToolConfig _config;
    private readonly SigningProfileCatalog _catalog;
    private readonly Action? _persistProfiles;
    private readonly ISmartCardReaderService? _readerService;
    private readonly IPkcs11TokenScanner? _tokenScanner;
    private readonly IPkcs11CardTester? _cardTester;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    private bool _isScanning;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TestCardCommand))]
    private bool _isTestingCard;

    /// <summary>PIN entered for the card test only; kept in memory and never persisted.</summary>
    [ObservableProperty]
    private string _pin = string.Empty;

    [ObservableProperty]
    private SmartCardSupportState? _supportState;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private DetectedCardEntry? _selectedDetectedCard;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveCardCommand))]
    [NotifyCanExecuteChangedFor(nameof(UseDriverCommand))]
    private SmartCardProfile? _selectedSavedCard;

    [ObservableProperty]
    private string _cardName = string.Empty;

    [ObservableProperty]
    private string _cardAtr = string.Empty;

    [ObservableProperty]
    private string _cardDriverPath = string.Empty;

    public Pkcs11ConfigViewModel(
        UiStrings strings,
        ToolConfig config,
        SigningProfileCatalog catalog,
        Action? persistProfiles = null,
        ISmartCardReaderService? readerService = null,
        IPkcs11TokenScanner? tokenScanner = null,
        IPkcs11CardTester? cardTester = null)
    {
        _strings = strings ?? throw new ArgumentNullException(nameof(strings));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _persistProfiles = persistProfiles;
        _readerService = readerService;
        // Null means "no software-token scan" (tests, unsupported platforms);
        // production wires a real Pkcs11TokenScanner through MainWindow.
        _tokenScanner = tokenScanner;
        _cardTester = cardTester;

        DetectedCards = [];
        SavedCards = [];

        ReloadSavedCards();
        StatusMessage = Strings.StatusReady;
    }

    public UiStrings Strings => _strings;

    public ToolConfig Config => _config;

    public ObservableCollection<DetectedCardEntry> DetectedCards { get; }

    public ObservableCollection<SmartCardProfile> SavedCards { get; }

    public bool HasDetectedCards => DetectedCards.Count > 0;

    public bool HasSavedCards => SavedCards.Count > 0;

    partial void OnSelectedDetectedCardChanged(DetectedCardEntry? value)
    {
        if (value is null)
            return;
        CardAtr = value.Atr;
        if (value.SavedProfile is { } saved)
        {
            CardName = saved.Name;
            CardDriverPath = saved.DriverPath;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(CardName))
                CardName = value.ReaderName;
            if (value.IsSoftwareToken)
                CardDriverPath = value.ModulePath;
            else if (string.IsNullOrWhiteSpace(CardDriverPath))
                CardDriverPath = _config.LibraryPath;
        }
    }

    partial void OnSelectedSavedCardChanged(SmartCardProfile? value)
    {
        if (value is not null)
        {
            CardName = value.Name;
            CardAtr = value.Atr;
            CardDriverPath = value.DriverPath;
        }
    }

    /// <summary>Scans PC/SC readers and software PKCS#11 modules; failures stay in the status line.</summary>
    [RelayCommand(CanExecute = nameof(CanScan))]
    public async Task ScanAsync()
    {
        if (_readerService is null && _tokenScanner is null)
        {
            SupportState = SmartCardSupportState.Unsupported;
            StatusMessage = _strings.SmartCardUnavailable;
            return;
        }

        IsScanning = true;
        StatusMessage = _strings.SmartCardScanning;
        try
        {
            var detection = await SmartCardDetector.DetectAsync(
                _readerService, _tokenScanner, _config.LibraryPath);
            var pcsc = detection.Pcsc;
            var tokens = detection.Tokens;
            var tokenError = detection.TokenError;

            DetectedCards.Clear();
            if (pcsc is not null)
            {
                foreach (var card in pcsc.Cards)
                    DetectedCards.Add(new DetectedCardEntry(card, _catalog.FindCard(card.Atr)));
            }
            foreach (var token in tokens)
            {
                var card = new DetectedSmartCard(
                    SoftwareTokenIdentity.DisplayName(token),
                    SoftwareTokenIdentity.SyntheticAtr(token),
                    IsSoftwareToken: true,
                    ModulePath: token.ModulePath);
                DetectedCards.Add(new DetectedCardEntry(card, _catalog.FindCard(card.Atr), token.SlotId));
            }
            OnPropertyChanged(nameof(HasDetectedCards));

            SupportState = pcsc?.State ?? SmartCardSupportState.Unsupported;
            StatusMessage = DescribeScan(pcsc, tokens.Count, tokenError);
        }
        finally
        {
            IsScanning = false;
        }
    }

    private bool CanScan() => !IsScanning;

    /// <summary>Turns the PC/SC state and software-token count into actionable guidance instead of a raw error.</summary>
    private string DescribeScan(SmartCardScanResult? result, int softwareTokenCount, string? tokenError)
    {
        var parts = new List<string>();
        if (result is not null)
        {
            parts.Add(result.State switch
            {
                SmartCardSupportState.Ready when result.Cards.Count > 0 => _strings.SmartCardFound(result.Cards.Count),
                SmartCardSupportState.Ready when result.ReaderCount == 0 => _strings.SmartCardNoReaders,
                SmartCardSupportState.Ready => _strings.SmartCardNone,
                SmartCardSupportState.LibraryMissing => _strings.SmartCardLibraryMissing,
                SmartCardSupportState.ServiceUnavailable => _strings.SmartCardServiceUnavailable,
                SmartCardSupportState.Unsupported => _strings.SmartCardUnavailable,
                _ => _strings.SmartCardScanFailed(result.Error ?? string.Empty)
            });
        }
        else if (softwareTokenCount == 0)
        {
            parts.Add(_strings.SmartCardUnavailable);
        }

        if (softwareTokenCount > 0)
            parts.Add(_strings.SoftwareTokensFound(softwareTokenCount));
        if (!string.IsNullOrWhiteSpace(tokenError))
            parts.Add(_strings.SoftwareTokenScanFailed(tokenError));

        return string.Join(Environment.NewLine, parts);
    }

    [RelayCommand]
    private void SaveCard()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(CardName))
            {
                StatusMessage = _strings.SmartCardNeedName;
                return;
            }
            if (string.IsNullOrWhiteSpace(CardDriverPath))
            {
                StatusMessage = _strings.SmartCardNeedDriver;
                return;
            }

            var profile = new SmartCardProfile(CardAtr, CardName, CardDriverPath);
            var index = _catalog.Cards.FindIndex(c =>
                string.Equals(c.Atr, profile.Atr, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
                _catalog.Cards[index] = profile;
            else
                _catalog.Cards.Add(profile);

            ReloadSavedCards(profile);
            SelectedSavedCard = profile;
            _persistProfiles?.Invoke();
            StatusMessage = _strings.SmartCardSavedStatus;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRemoveCard))]
    private void RemoveCard()
    {
        var profile = SelectedSavedCard;
        if (profile is null)
            return;
        _catalog.Cards.RemoveAll(c => string.Equals(c.Atr, profile.Atr, StringComparison.OrdinalIgnoreCase));
        ReloadSavedCards();
        _persistProfiles?.Invoke();
        StatusMessage = _strings.SmartCardRemovedStatus;
    }

    private bool CanRemoveCard() => SelectedSavedCard is not null;

    [RelayCommand(CanExecute = nameof(CanUseDriver))]
    private void UseDriver()
    {
        if (SelectedSavedCard is not { } profile)
            return;
        _config.LibraryPath = profile.DriverPath;
        StatusMessage = _strings.SmartCardDriverApplied(profile.Name);
    }

    private bool CanUseDriver() => SelectedSavedCard is not null;

    /// <summary>Raised after the token accepted the PIN, with the certificates that can sign.</summary>
    public event EventHandler<IReadOnlyList<SigningCertificateInfo>>? CertificatesTested;

    /// <summary>Certificates returned by the last successful card test.</summary>
    public IReadOnlyList<SigningCertificateInfo> TestedCertificates { get; private set; } = [];

    [RelayCommand(CanExecute = nameof(CanTestCard))]
    public async Task TestCardAsync()
    {
        var module = ResolveTestModule();
        if (string.IsNullOrWhiteSpace(module))
        {
            StatusMessage = _strings.SmartCardTestNoModule;
            return;
        }
        if (string.IsNullOrWhiteSpace(Pin))
        {
            StatusMessage = _strings.SmartCardTestNoPin;
            return;
        }
        if (_cardTester is null)
        {
            StatusMessage = _strings.SmartCardUnavailable;
            return;
        }

        var pin = Pin;
        IsTestingCard = true;
        StatusMessage = _strings.SmartCardTestTesting;
        try
        {
            var certificates = await _cardTester.TestAsync(
                module,
                pin,
                SelectedDetectedCard?.TokenSlotId);
            TestedCertificates = certificates;
            OnPropertyChanged(nameof(TestedCertificates));
            StatusMessage = _strings.SmartCardTestSuccess(certificates.Count);
            CertificatesTested?.Invoke(this, certificates);
        }
        catch (Pkcs11CardTestException ex) when (ex.IsPinError)
        {
            StatusMessage = _strings.SmartCardTestPinFailed(SanitizeError(ex.Message, pin));
        }
        catch (Exception ex)
        {
            StatusMessage = _strings.SmartCardTestFailed(SanitizeError(ex.Message, pin));
        }
        finally
        {
            IsTestingCard = false;
        }
    }

    private bool CanTestCard() => !IsTestingCard;

    /// <summary>Uses the selected card profile or module; falls back to the configured PKCS#11 library.</summary>
    private string ResolveTestModule()
    {
        if (SelectedDetectedCard is { } detected)
        {
            if (!string.IsNullOrWhiteSpace(detected.ModulePath))
                return detected.ModulePath;
            if (!string.IsNullOrWhiteSpace(detected.DriverPath))
                return detected.DriverPath;
        }

        if (SelectedSavedCard is { } saved && !string.IsNullOrWhiteSpace(saved.DriverPath))
            return saved.DriverPath;

        return _config.LibraryPath;
    }

    private static string SanitizeError(string message, string pin) =>
        string.IsNullOrEmpty(pin)
            ? message
            : message.Replace(pin, "***", StringComparison.Ordinal);

    private void ReloadSavedCards(SmartCardProfile? select = null)
    {
        SavedCards.Clear();
        foreach (var profile in _catalog.Cards)
            SavedCards.Add(profile);
        SelectedSavedCard = select;
        OnPropertyChanged(nameof(HasSavedCards));
        RemoveCardCommand.NotifyCanExecuteChanged();
        UseDriverCommand.NotifyCanExecuteChanged();
    }
}

/// <summary>Config / Signing / PFX: remembers certificate files by name and path only.</summary>
/// <remarks>The PFX password is deliberately not part of this view model's persisted state or the
/// <see cref="PfxProfile"/> record; the password box is transient session input used only for the test.</remarks>
public sealed partial class PfxConfigViewModel : ViewModelBase
{
    private readonly UiStrings _strings;
    private readonly SigningProfileCatalog _catalog;
    private readonly Action? _persistProfiles;
    private readonly IPfxCertificateTester? _tester;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    private PfxProfile? _selectedProfile;

    [ObservableProperty]
    private string _profileName = string.Empty;

    [ObservableProperty]
    private string _profilePath = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>PFX password entered for the test only; kept in memory and never persisted.</summary>
    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TestCommand))]
    private bool _isTesting;

    /// <summary>Certificates returned by the last successful PFX test.</summary>
    public IReadOnlyList<SigningCertificateInfo> TestedCertificates { get; private set; } = [];

    /// <summary>Raised after the file was opened, with the certificates that can sign.</summary>
    public event EventHandler<IReadOnlyList<SigningCertificateInfo>>? CertificatesTested;

    public PfxConfigViewModel(
        UiStrings strings,
        SigningProfileCatalog catalog,
        Action? persistProfiles = null,
        IPfxCertificateTester? tester = null)
    {
        _strings = strings ?? throw new ArgumentNullException(nameof(strings));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _persistProfiles = persistProfiles;
        _tester = tester;

        Profiles = [];
        ReloadProfiles();
        StatusMessage = Strings.StatusReady;
    }

    public UiStrings Strings => _strings;

    public ObservableCollection<PfxProfile> Profiles { get; }

    public bool HasProfiles => Profiles.Count > 0;

    partial void OnSelectedProfileChanged(PfxProfile? value)
    {
        if (value is not null)
        {
            ProfileName = value.Name;
            ProfilePath = value.Path;
        }
    }

    [RelayCommand]
    private void Add()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(ProfileName))
            {
                StatusMessage = _strings.PfxNeedName;
                return;
            }
            if (string.IsNullOrWhiteSpace(ProfilePath))
            {
                StatusMessage = _strings.PfxNeedPath;
                return;
            }
            if (!File.Exists(ProfilePath))
            {
                StatusMessage = _strings.PfxMissing(ProfilePath);
                return;
            }

            var existing = _catalog.PfxFiles.FindIndex(p =>
                string.Equals(p.Path, ProfilePath, StringComparison.OrdinalIgnoreCase));
            var profile = existing >= 0
                ? new PfxProfile(_catalog.PfxFiles[existing].Id, ProfileName, ProfilePath)
                : new PfxProfile(GenerateId(ProfileName), ProfileName, ProfilePath);

            if (existing >= 0)
                _catalog.PfxFiles[existing] = profile;
            else
                _catalog.PfxFiles.Add(profile);

            ReloadProfiles(profile);
            _persistProfiles?.Invoke();
            StatusMessage = _strings.PfxAddedStatus;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRemoveProfile))]
    private void Remove()
    {
        if (SelectedProfile is not { } profile)
            return;
        _catalog.PfxFiles.RemoveAll(p => string.Equals(p.Id, profile.Id, StringComparison.OrdinalIgnoreCase));
        ReloadProfiles();
        _persistProfiles?.Invoke();
        StatusMessage = _strings.PfxRemovedStatus;
    }

    private bool CanRemoveProfile() => SelectedProfile is not null;

    [RelayCommand(CanExecute = nameof(CanTest))]
    public async Task TestAsync()
    {
        if (string.IsNullOrWhiteSpace(ProfilePath) || !File.Exists(ProfilePath))
        {
            StatusMessage = _strings.PfxTestNoFile;
            return;
        }
        if (string.IsNullOrWhiteSpace(Password))
        {
            StatusMessage = _strings.PfxTestNoPassword;
            return;
        }
        if (_tester is null)
        {
            StatusMessage = _strings.PfxTestUnavailable;
            return;
        }

        var password = Password;
        IsTesting = true;
        StatusMessage = _strings.PfxTestTesting;
        try
        {
            var certificates = await _tester.TestAsync(ProfilePath, password);
            TestedCertificates = certificates;
            OnPropertyChanged(nameof(TestedCertificates));
            StatusMessage = _strings.PfxTestSuccess(certificates.Count);
            CertificatesTested?.Invoke(this, certificates);
        }
        catch (PfxCertificateTestException ex) when (ex.IsPasswordError)
        {
            StatusMessage = _strings.PfxTestPasswordFailed(SanitizeError(ex.Message, password));
        }
        catch (Exception ex)
        {
            StatusMessage = _strings.PfxTestFailed(SanitizeError(ex.Message, password));
        }
        finally
        {
            IsTesting = false;
        }
    }

    private bool CanTest() => !IsTesting;

    private static string SanitizeError(string message, string password) =>
        string.IsNullOrEmpty(password)
            ? message
            : message.Replace(password, "***", StringComparison.Ordinal);

    private string GenerateId(string name)
    {
        var slug = new string((name ?? string.Empty)
            .ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray())
            .Trim('-');
        if (string.IsNullOrWhiteSpace(slug))
            slug = "pfx";
        var id = slug;
        var suffix = 2;
        while (_catalog.PfxFiles.Any(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)))
            id = $"{slug}-{suffix++}";
        return id;
    }

    private void ReloadProfiles(PfxProfile? select = null)
    {
        Profiles.Clear();
        foreach (var profile in _catalog.PfxFiles)
            Profiles.Add(profile);
        SelectedProfile = select;
        OnPropertyChanged(nameof(HasProfiles));
        RemoveCommand.NotifyCanExecuteChanged();
    }
}
