// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

// Plugin-owned login view: a copy of the host standard username/password/OTP form,
// restyle freely (add your logo, help links, extra fields). Values use the same
// "username"/"password"/"otp" keys so CLI --plugin-opt stays compatible.

using CommunityToolkit.Mvvm.ComponentModel;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Plugin.Template;

public sealed class TemplateLoginViewModel : ObservableObject, IPluginOptionsSource
{
    private string _username = string.Empty;
    private string _password = string.Empty;
    private string _otp = string.Empty;

    public string Username { get => _username; set => SetProperty(ref _username, value); }

    public string Password { get => _password; set => SetProperty(ref _password, value); }

    public string Otp { get => _otp; set => SetProperty(ref _otp, value); }

    public IReadOnlyDictionary<string, string?> GetOptions() => new Dictionary<string, string?>
    {
        ["username"] = Username,
        ["password"] = Password,
        ["otp"] = Otp
    };
}
