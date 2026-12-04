// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Host standard auth control for plugins: username/password with optional OTP.</summary>
public sealed class PluginStandardAuthViewModel : ViewModelBase, IPluginOptionsSource
{
    private string _username = string.Empty;
    private string _password = string.Empty;
    private string _otp = string.Empty;

    public PluginStandardAuthViewModel(UiStrings strings, bool showOtp)
    {
        Strings = strings;
        ShowOtp = showOtp;
    }

    public UiStrings Strings { get; }

    /// <summary>Whether the OTP field is shown (remote-signing second factor).</summary>
    public bool ShowOtp { get; }

    public string Username { get => _username; set => Set(ref _username, value); }

    public string Password { get => _password; set => Set(ref _password, value); }

    public string Otp { get => _otp; set => Set(ref _otp, value); }

    public IReadOnlyDictionary<string, string?> GetOptions() => new Dictionary<string, string?>
    {
        ["username"] = Username,
        ["password"] = Password,
        ["otp"] = Otp
    };
}
