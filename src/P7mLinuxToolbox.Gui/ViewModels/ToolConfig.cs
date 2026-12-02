// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Shared session configuration (token library, PIN). Owned by the shell, used by the action views.</summary>
public sealed class ToolConfig : ViewModelBase
{
    private string _libraryPath = string.Empty;
    private string _pin = string.Empty;

    public string LibraryPath { get => _libraryPath; set => Set(ref _libraryPath, value); }
    public string Pin { get => _pin; set => Set(ref _pin, value); }
}
