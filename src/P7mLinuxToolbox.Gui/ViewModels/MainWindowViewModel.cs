// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.ComponentModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.Services;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Shell navigator: home chooser plus Sign/Verify/Extract/Config views.</summary>
public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly Action<string>? _persistLanguage;
    private ViewModelBase _currentView;
    private string _selectedLanguage = "en";

    public MainWindowViewModel(
        IPdfPreviewService? preview = null,
        string? pluginsDir = null,
        Func<IReadOnlyList<ISignaturePlugin>>? pluginSource = null,
        string? catalogPath = null,
        string? initialLanguage = null,
        Action<string>? persistLanguage = null,
        string? signingProfilesPath = null,
        ISmartCardReaderService? smartCardReader = null)
    {
        Languages = ["en", "it"];
        _selectedLanguage = NormalizeLanguage(initialLanguage);
        _persistLanguage = persistLanguage;
        var culture = CultureInfo.GetCultureInfo(_selectedLanguage);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Strings = new UiStrings();
        Config = new ToolConfig();
        Home = new HomeViewModel(Strings, ShowSign, ShowVerify, ShowExtract, ShowConfig);
        Sign = new SignViewModel(
            Strings, Config, preview, catalogPath, pluginSource: pluginSource, pluginsDir: pluginsDir);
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
            smartCardReader: smartCardReader);
        ConfigView.SyncLanguage(_selectedLanguage);
        ShowHomeCommand = new RelayCommand(ShowHome);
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

    public ViewModelBase CurrentView
    {
        get => _currentView;
        private set
        {
            if (ReferenceEquals(_currentView, value))
                return;
            switch (_currentView)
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
            if (_currentView is INotifyPropertyChanged oldNpc)
                oldNpc.PropertyChanged -= ForwardStatus;
            _currentView = value;
            if (_currentView is INotifyPropertyChanged npc)
                npc.PropertyChanged += ForwardStatus;
            Raise();
            Raise(nameof(StatusMessage));
            Raise(nameof(CanGoBack));
        }
    }

    public string StatusMessage => _currentView switch
    {
        SignViewModel s => s.StatusMessage,
        _ => Strings.StatusReady
    };

    public string SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (Set(ref _selectedLanguage, value))
                ApplyLanguage(value);
        }
    }

    public IRelayCommand ShowHomeCommand { get; }

    public bool CanGoBack => !ReferenceEquals(_currentView, Home);

    public void ShowHome() => CurrentView = Home;

    public void ShowSign()
    {
        Sign.RefreshTsas();
        CurrentView = Sign;
    }

    public void ShowVerify() => CurrentView = Verify;

    public void ShowExtract() => CurrentView = Extract;

    public void ShowConfig() => CurrentView = ConfigView;

    private void ApplyLanguage(string language)
    {
        // Persist process-wide, not just on the current async flow: CurrentUICulture alone
        // reverts to the startup default on later dispatcher messages (fresh Sign views came up English).
        _selectedLanguage = language;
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
        Raise(nameof(SelectedLanguage));
        Raise(nameof(StatusMessage));
        _persistLanguage?.Invoke(language);
    }

    private string NormalizeLanguage(string? language)
        => language is not null && Languages.Contains(language, StringComparer.OrdinalIgnoreCase)
            ? language.ToLowerInvariant()
            : "en";

    private void ForwardStatus(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SignViewModel.StatusMessage))
            Raise(nameof(StatusMessage));
    }
}
