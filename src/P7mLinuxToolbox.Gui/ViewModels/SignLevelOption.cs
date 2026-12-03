// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>A signature level shown in the Sign page combo: short code plus a localized meaning.</summary>
public sealed class SignLevelOption
{
    private readonly UiStrings _strings;
    private readonly string _descriptionKey;

    public SignLevelOption(AdesLevel level, string code, string descriptionKey, UiStrings strings)
    {
        Level = level;
        Code = code;
        _descriptionKey = descriptionKey;
        _strings = strings;
    }

    public AdesLevel Level { get; }

    public string Code { get; }

    public string Description => _strings[_descriptionKey];

    public string Display => $"{Code} — {Description}";
}
