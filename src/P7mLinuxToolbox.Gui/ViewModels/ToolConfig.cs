// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using CommunityToolkit.Mvvm.ComponentModel;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Shared session configuration (token library, PIN, signature level, selected TSA). Owned by the shell, used by the action views.</summary>
public sealed partial class ToolConfig : ViewModelBase
{
    [ObservableProperty]
    private string _libraryPath = string.Empty;

    [ObservableProperty]
    private string _pin = string.Empty;

    [ObservableProperty]
    private AdesLevel _signLevel = AdesLevel.BasicB;

    [ObservableProperty]
    private string? _tsaUrl;

    [ObservableProperty]
    private bool _showManualBoxControls;
}
