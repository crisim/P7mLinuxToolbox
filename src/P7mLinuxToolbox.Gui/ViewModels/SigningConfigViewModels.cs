// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Collections.ObjectModel;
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

    public void RefreshHeader() => Raise(nameof(Header));
}

/// <summary>A detected smart card, annotated with the saved profile that matches its ATR.</summary>
public sealed class DetectedCardEntry
{
    public DetectedCardEntry(DetectedSmartCard card, SmartCardProfile? savedProfile)
    {
        ReaderName = card.ReaderName;
        Atr = card.Atr;
        SavedProfile = savedProfile;
    }

    public string ReaderName { get; }
    public string Atr { get; }
    public SmartCardProfile? SavedProfile { get; }
    public bool IsKnown => SavedProfile is not null;
    public string KnownAs => SavedProfile?.Name ?? string.Empty;
    public string DriverPath => SavedProfile?.DriverPath ?? string.Empty;
}

/// <summary>Config / Signing / PKCS#11: detect cards through PC/SC and keep ATR-to-driver profiles.</summary>
public sealed class Pkcs11ConfigViewModel : ViewModelBase
{
    private readonly UiStrings _strings;
    private readonly ToolConfig _config;
    private readonly SigningProfileCatalog _catalog;
    private readonly Action? _persistProfiles;
    private readonly ISmartCardReaderService? _readerService;
    private bool _isScanning;
    private string _statusMessage = string.Empty;
    private DetectedCardEntry? _selectedDetectedCard;
    private SmartCardProfile? _selectedSavedCard;
    private string _cardName = string.Empty;
    private string _cardAtr = string.Empty;
    private string _cardDriverPath = string.Empty;

    public Pkcs11ConfigViewModel(
        UiStrings strings,
        ToolConfig config,
        SigningProfileCatalog catalog,
        Action? persistProfiles = null,
        ISmartCardReaderService? readerService = null)
    {
        _strings = strings ?? throw new ArgumentNullException(nameof(strings));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _persistProfiles = persistProfiles;
        _readerService = readerService;

        DetectedCards = [];
        SavedCards = [];

        ScanCommand = new AsyncRelayCommand(ScanAsync, () => !IsScanning);
        SaveCardCommand = new RelayCommand(SaveCard);
        RemoveCardCommand = new RelayCommand(RemoveCard, () => SelectedSavedCard is not null);
        UseDriverCommand = new RelayCommand(UseDriver, () => SelectedSavedCard is not null);
        ReloadSavedCards();
        StatusMessage = Strings.StatusReady;
    }

    public UiStrings Strings => _strings;

    public ToolConfig Config => _config;

    public ObservableCollection<DetectedCardEntry> DetectedCards { get; }

    public ObservableCollection<SmartCardProfile> SavedCards { get; }

    public bool HasDetectedCards => DetectedCards.Count > 0;

    public bool HasSavedCards => SavedCards.Count > 0;

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (Set(ref _isScanning, value))
                ScanCommand.NotifyCanExecuteChanged();
        }
    }

    public string StatusMessage { get => _statusMessage; private set => Set(ref _statusMessage, value); }

    public DetectedCardEntry? SelectedDetectedCard
    {
        get => _selectedDetectedCard;
        set
        {
            if (!Set(ref _selectedDetectedCard, value) || value is null)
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
                if (string.IsNullOrWhiteSpace(CardDriverPath))
                    CardDriverPath = _config.LibraryPath;
            }
        }
    }

    public SmartCardProfile? SelectedSavedCard
    {
        get => _selectedSavedCard;
        set
        {
            if (!Set(ref _selectedSavedCard, value))
                return;
            if (value is not null)
            {
                CardName = value.Name;
                CardAtr = value.Atr;
                CardDriverPath = value.DriverPath;
            }
            RemoveCardCommand.NotifyCanExecuteChanged();
            UseDriverCommand.NotifyCanExecuteChanged();
        }
    }

    public string CardName { get => _cardName; set => Set(ref _cardName, value); }
    public string CardAtr { get => _cardAtr; set => Set(ref _cardAtr, value); }
    public string CardDriverPath { get => _cardDriverPath; set => Set(ref _cardDriverPath, value); }

    public IAsyncRelayCommand ScanCommand { get; }
    public IRelayCommand SaveCardCommand { get; }
    public IRelayCommand RemoveCardCommand { get; }
    public IRelayCommand UseDriverCommand { get; }

    /// <summary>Scans PC/SC readers; failures are shown in the status line instead of escaping the UI.</summary>
    public async Task ScanAsync()
    {
        if (_readerService is null)
        {
            StatusMessage = _strings.SmartCardUnavailable;
            return;
        }

        IsScanning = true;
        StatusMessage = _strings.SmartCardScanning;
        try
        {
            var cards = await _readerService.GetCardsAsync();
            DetectedCards.Clear();
            foreach (var card in cards)
                DetectedCards.Add(new DetectedCardEntry(card, _catalog.FindCard(card.Atr)));
            Raise(nameof(HasDetectedCards));
            StatusMessage = cards.Count == 0
                ? _strings.SmartCardNone
                : _strings.SmartCardFound(cards.Count);
        }
        catch (Exception ex)
        {
            DetectedCards.Clear();
            Raise(nameof(HasDetectedCards));
            StatusMessage = _strings.SmartCardScanFailed(ex.Message);
        }
        finally
        {
            IsScanning = false;
        }
    }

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

    private void UseDriver()
    {
        if (SelectedSavedCard is not { } profile)
            return;
        _config.LibraryPath = profile.DriverPath;
        StatusMessage = _strings.SmartCardDriverApplied(profile.Name);
    }

    private void ReloadSavedCards(SmartCardProfile? select = null)
    {
        SavedCards.Clear();
        foreach (var profile in _catalog.Cards)
            SavedCards.Add(profile);
        _selectedSavedCard = select;
        Raise(nameof(SelectedSavedCard));
        Raise(nameof(HasSavedCards));
        RemoveCardCommand.NotifyCanExecuteChanged();
        UseDriverCommand.NotifyCanExecuteChanged();
    }
}

/// <summary>Config / Signing / PFX: remembered PFX files by display name and path.</summary>
public sealed class PfxConfigViewModel : ViewModelBase
{
    private readonly UiStrings _strings;
    private readonly SigningProfileCatalog _catalog;
    private readonly Action? _persistProfiles;
    private PfxProfile? _selectedProfile;
    private string _profileName = string.Empty;
    private string _profilePath = string.Empty;
    private string _statusMessage = string.Empty;

    public PfxConfigViewModel(UiStrings strings, SigningProfileCatalog catalog, Action? persistProfiles = null)
    {
        _strings = strings ?? throw new ArgumentNullException(nameof(strings));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _persistProfiles = persistProfiles;

        Profiles = [];
        AddCommand = new RelayCommand(AddProfile);
        RemoveCommand = new RelayCommand(RemoveProfile, () => SelectedProfile is not null);
        ReloadProfiles();
        StatusMessage = Strings.StatusReady;
    }

    public UiStrings Strings => _strings;

    public ObservableCollection<PfxProfile> Profiles { get; }

    public bool HasProfiles => Profiles.Count > 0;

    public PfxProfile? SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            if (!Set(ref _selectedProfile, value))
                return;
            if (value is not null)
            {
                ProfileName = value.Name;
                ProfilePath = value.Path;
            }
            RemoveCommand.NotifyCanExecuteChanged();
        }
    }

    public string ProfileName { get => _profileName; set => Set(ref _profileName, value); }
    public string ProfilePath { get => _profilePath; set => Set(ref _profilePath, value); }
    public string StatusMessage { get => _statusMessage; private set => Set(ref _statusMessage, value); }

    public IRelayCommand AddCommand { get; }
    public IRelayCommand RemoveCommand { get; }

    private void AddProfile()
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

    private void RemoveProfile()
    {
        if (SelectedProfile is not { } profile)
            return;
        _catalog.PfxFiles.RemoveAll(p => string.Equals(p.Id, profile.Id, StringComparison.OrdinalIgnoreCase));
        ReloadProfiles();
        _persistProfiles?.Invoke();
        StatusMessage = _strings.PfxRemovedStatus;
    }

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
        _selectedProfile = select;
        Raise(nameof(SelectedProfile));
        Raise(nameof(HasProfiles));
        RemoveCommand.NotifyCanExecuteChanged();
    }
}
