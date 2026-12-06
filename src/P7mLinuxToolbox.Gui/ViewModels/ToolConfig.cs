// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using CommunityToolkit.Mvvm.ComponentModel;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>
/// Shared session configuration (token library, signature level, selected TSA) owned by the shell.
/// Secrets such as token PINs or PFX passwords are deliberately absent: each page keeps them in
/// transient view-model state and never writes them to disk.
/// </summary>
public sealed partial class ToolConfig : ViewModelBase
{
    [ObservableProperty]
    private string _libraryPath = string.Empty;

    [ObservableProperty]
    private AdesLevel _signLevel = AdesLevel.BasicB;

    [ObservableProperty]
    private string? _tsaUrl;

    [ObservableProperty]
    private bool _showManualBoxControls;
}
