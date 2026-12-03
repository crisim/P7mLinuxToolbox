// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Shared session configuration (token library, PIN, signature level, selected TSA). Owned by the shell, used by the action views.</summary>
public sealed class ToolConfig : ViewModelBase
{
    private string _libraryPath = string.Empty;
    private string _pin = string.Empty;
    private AdesLevel _signLevel = AdesLevel.BasicB;
    private string? _tsaUrl;
    private bool _showManualBoxControls;

    public string LibraryPath { get => _libraryPath; set => Set(ref _libraryPath, value); }
    public string Pin { get => _pin; set => Set(ref _pin, value); }
    public AdesLevel SignLevel { get => _signLevel; set => Set(ref _signLevel, value); }
    public string? TsaUrl { get => _tsaUrl; set => Set(ref _tsaUrl, value); }
    public bool ShowManualBoxControls { get => _showManualBoxControls; set => Set(ref _showManualBoxControls, value); }
}
