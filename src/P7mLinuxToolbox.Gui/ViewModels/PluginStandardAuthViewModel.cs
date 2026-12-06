// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using CommunityToolkit.Mvvm.ComponentModel;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Host standard auth control for plugins: username/password with optional OTP.</summary>
public sealed partial class PluginStandardAuthViewModel : ViewModelBase, IPluginOptionsSource
{
    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _otp = string.Empty;

    public PluginStandardAuthViewModel(UiStrings strings, bool showOtp)
    {
        Strings = strings;
        ShowOtp = showOtp;
    }

    public UiStrings Strings { get; }

    /// <summary>Whether the OTP field is shown (remote-signing second factor).</summary>
    public bool ShowOtp { get; }

    public IReadOnlyDictionary<string, string?> GetOptions() => new Dictionary<string, string?>
    {
        ["username"] = Username,
        ["password"] = Password,
        ["otp"] = Otp
    };
}
