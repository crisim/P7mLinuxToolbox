// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.Services;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Shell navigator: home chooser plus Sign/Verify/Extract/Config views.</summary>
public sealed partial class MainWindowViewModel : ViewModelBase
{
    private readonly Action<string>? _persistLanguage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusMessage))]
    [NotifyPropertyChangedFor(nameof(CanGoBack))]
    private ViewModelBase _currentView;

    [ObservableProperty]
    private string _selectedLanguage = "en";

    public MainWindowViewModel(
        IPdfPreviewService? preview = null,
        string? pluginsDir = null,
        Func<IReadOnlyList<ISignaturePlugin>>? pluginSource = null,
        string? catalogPath = null,
        string? initialLanguage = null,
        Action<string>? persistLanguage = null,
        string? signingProfilesPath = null,
        ISmartCardReaderService? smartCardReader = null,
        IPkcs11TokenScanner? tokenScanner = null,
        IPkcs11CardTester? cardTester = null,
        IPfxCertificateTester? pfxTester = null)
    {
        Languages = BuildLanguages();
        _selectedLanguage = NormalizeLanguage(initialLanguage, Languages);
        _persistLanguage = persistLanguage;
        var culture = CultureInfo.GetCultureInfo(_selectedLanguage);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Strings = new UiStrings();
        Config = new ToolConfig();
        Home = new HomeViewModel(Strings, ShowSign, ShowVerify, ShowExtract, ShowConfig);
        Verify = new VerifyViewModel(Strings);
        Extract = new ExtractViewModel(Strings);
        ConfigView = new ConfigViewModel(
            Strings,
            Config,
            Languages,
            ApplyLanguage,
            catalogPath,
            pluginSource: pluginSource,
            pluginsDir: pluginsDir,
            signingProfilesPath: signingProfilesPath,
            smartCardReader: smartCardReader,
            tokenScanner: tokenScanner,
            cardTester: cardTester,
            pfxTester: pfxTester);
        // Share one catalog instance so cards saved in Config appear on the Sign page without a restart.
        Sign = new SignViewModel(
            Strings,
            Config,
            preview,
            catalogPath,
            pluginSource: pluginSource,
            pluginsDir: pluginsDir,
            signingProfiles: ConfigView.SigningProfiles,
            smartCardReader: smartCardReader,
            tokenScanner: tokenScanner);
        ConfigView.SyncLanguage(_selectedLanguage);
        _currentView = Home;
    }

    public UiStrings Strings { get; }

    public ToolConfig Config { get; }

    public IReadOnlyList<string> Languages { get; }

    public HomeViewModel Home { get; }

    public SignViewModel Sign { get; }

    public VerifyViewModel Verify { get; }

    public ExtractViewModel Extract { get; }

    public ConfigViewModel ConfigView { get; }

    public string StatusMessage => CurrentView switch
    {
        SignViewModel s => s.StatusMessage,
        _ => Strings.StatusReady
    };

    public bool CanGoBack => !ReferenceEquals(CurrentView, Home);

    /// <summary>Resets the outgoing page and forwards its status line to the shell.</summary>
    partial void OnCurrentViewChanged(ViewModelBase? oldValue, ViewModelBase newValue)
    {
        switch (oldValue)
        {
            case SignViewModel leavingSign:
                leavingSign.Reset();
                break;
            case VerifyViewModel leavingVerify:
                leavingVerify.Reset();
                break;
            case ExtractViewModel leavingExtract:
                leavingExtract.Reset();
                break;
        }

        if (oldValue is INotifyPropertyChanged oldNpc)
            oldNpc.PropertyChanged -= ForwardStatus;
        if (newValue is INotifyPropertyChanged npc)
            npc.PropertyChanged += ForwardStatus;
    }

    partial void OnSelectedLanguageChanged(string value) => ApplyLanguageCore(value);

    [RelayCommand]
    public void ShowHome() => CurrentView = Home;

    public void ShowSign()
    {
        Sign.RefreshTsas();
        Sign.RefreshSavedCards();
        Sign.RefreshSavedPfxFiles();
        _ = Sign.RefreshCardPresenceAsync();
        CurrentView = Sign;
    }

    public void ShowVerify() => CurrentView = Verify;

    public void ShowExtract() => CurrentView = Extract;

    public void ShowConfig() => CurrentView = ConfigView;

    private void ApplyLanguage(string language)
    {
        // Persist process-wide, not just on the current async flow: CurrentUICulture alone
        // reverts to the startup default on later dispatcher messages (fresh Sign views came up English).
        if (!string.Equals(SelectedLanguage, language, StringComparison.Ordinal))
        {
            SelectedLanguage = language;
            return;
        }

        ApplyLanguageCore(language);
    }

    private void ApplyLanguageCore(string language)
    {
        var culture = CultureInfo.GetCultureInfo(language);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Strings.Refresh();
        ConfigView.SyncLanguage(language);
        Sign.RefreshLevels();
        Sign.RefreshMethods();
        Sign.RefreshImageSources();
        Sign.RefreshCardPresenceText();
        Sign.RefreshPfxPresenceText();
        Sign.RefreshPdfAComplianceWarning();
        P7mLinuxToolbox.Core.Localization.PluginLocalizer.BroadcastLanguage(language);
        OnPropertyChanged(nameof(StatusMessage));
        _persistLanguage?.Invoke(language);
    }

    private static string NormalizeLanguage(string? language, IReadOnlyList<string> languages)
    {
        var code = language?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(code) && languages.Contains(code))
        {
            try
            {
                _ = CultureInfo.GetCultureInfo(code);
                return code;
            }
            catch (CultureNotFoundException)
            {
                // Falls through to English below.
            }
        }
        return "en";
    }

    /// <summary>Built-in English and Italian plus every extra language dropped as JSON in <c>locale/</c>.</summary>
    /// <remarks>Users add a language by copying a file next to the binary — no code change. A stale
    /// persisted choice (JSON since removed) normalizes back to English.</remarks>
    private static IReadOnlyList<string> BuildLanguages()
    {
        var languages = new List<string> { "en", "it" };
        try
        {
            var dir = P7mLinuxToolbox.Core.Localization.LocalizationStore.Directory;
            if (System.IO.Directory.Exists(dir))
            {
                foreach (var file in System.IO.Directory.EnumerateFiles(dir, "*.json"))
                {
                    var code = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                    if (code.Length == 2 && code.All(char.IsLetter) && !languages.Contains(code))
                        languages.Add(code);
                }
            }
        }
        catch
        {
            // Discovery is best-effort: the app always starts with at least en/it.
        }
        return languages;
    }

    private void ForwardStatus(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SignViewModel.StatusMessage))
            OnPropertyChanged(nameof(StatusMessage));
    }
}
