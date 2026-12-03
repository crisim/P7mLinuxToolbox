// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>A signature level shown in the Sign page combo: stable identity, updatable localized description.</summary>
public sealed class SignLevelOption : ViewModelBase
{
    private readonly UiStrings _strings;
    private readonly string _descriptionKey;
    private string _description;

    public SignLevelOption(AdesLevel level, string code, string descriptionKey, UiStrings strings)
    {
        Level = level;
        Code = code;
        _descriptionKey = descriptionKey;
        _strings = strings;
        _description = strings[_descriptionKey];
    }

    public AdesLevel Level { get; }

    public string Code { get; }

    public string Description { get => _description; private set => Set(ref _description, value); }

    /// <summary>Re-reads the localized description (e.g., after a language change) without changing identity.</summary>
    public void Update() => Description = _strings[_descriptionKey];
}
