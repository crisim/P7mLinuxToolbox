// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

// Plugin-owned login view: a copy of the host standard username/password/OTP form,
// restyle freely (add your logo, help links, extra fields). Values use the same
// "username"/"password"/"otp" keys so CLI --plugin-opt stays compatible.

using System.ComponentModel;
using System.Runtime.CompilerServices;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Plugin.Template;

public sealed class TemplateLoginViewModel : INotifyPropertyChanged, IPluginOptionsSource
{
    private string _username = string.Empty;
    private string _password = string.Empty;
    private string _otp = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Username { get => _username; set => Set(ref _username, value); }

    public string Password { get => _password; set => Set(ref _password, value); }

    public string Otp { get => _otp; set => Set(ref _otp, value); }

    public IReadOnlyDictionary<string, string?> GetOptions() => new Dictionary<string, string?>
    {
        ["username"] = Username,
        ["password"] = Password,
        ["otp"] = Otp
    };

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }
}
