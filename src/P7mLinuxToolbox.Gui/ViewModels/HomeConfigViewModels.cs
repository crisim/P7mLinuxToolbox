// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Home chooser: Sign, Verify, Extract, Config.</summary>
public sealed class HomeViewModel : ViewModelBase
{
    public HomeViewModel(UiStrings strings, Action showSign, Action showVerify, Action showExtract, Action showConfig)
    {
        Strings = strings;
        ShowSignCommand = new RelayCommand(_ => showSign());
        ShowVerifyCommand = new RelayCommand(_ => showVerify());
        ShowExtractCommand = new RelayCommand(_ => showExtract());
        ShowConfigCommand = new RelayCommand(_ => showConfig());
    }

    public UiStrings Strings { get; }

    public RelayCommand ShowSignCommand { get; }
    public RelayCommand ShowVerifyCommand { get; }
    public RelayCommand ShowExtractCommand { get; }
    public RelayCommand ShowConfigCommand { get; }
}

/// <summary>Verify placeholder (report UI arrives in Task 12).</summary>
public sealed class VerifyViewModel : ViewModelBase
{
    private string _inputPath = string.Empty;

    public VerifyViewModel(UiStrings strings) => Strings = strings ?? throw new ArgumentNullException(nameof(strings));

    public UiStrings Strings { get; }

    public string InputPath { get => _inputPath; set => Set(ref _inputPath, value); }
}

/// <summary>Extract placeholder (extraction action arrives in Task 12).</summary>
public sealed class ExtractViewModel : ViewModelBase
{
    private string _inputPath = string.Empty;

    public ExtractViewModel(UiStrings strings) => Strings = strings ?? throw new ArgumentNullException(nameof(strings));

    public UiStrings Strings { get; }

    public string InputPath { get => _inputPath; set => Set(ref _inputPath, value); }
}

/// <summary>Config: token library, PIN, language.</summary>
public sealed class ConfigViewModel : ViewModelBase
{
    private string _selectedLanguage;

    public ConfigViewModel(UiStrings strings, ToolConfig config, IReadOnlyList<string> languages, Action<string> applyLanguage)
    {
        Strings = strings;
        Config = config;
        Languages = languages;
        _selectedLanguage = languages.Count > 0 ? languages[0] : "en";
        _applyLanguage = applyLanguage;
    }

    private readonly Action<string> _applyLanguage;

    public UiStrings Strings { get; }

    public ToolConfig Config { get; }

    public IReadOnlyList<string> Languages { get; }

    public string SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (Set(ref _selectedLanguage, value))
                _applyLanguage(value);
        }
    }

    internal void SyncLanguage(string language) => Set(ref _selectedLanguage, language);
}
