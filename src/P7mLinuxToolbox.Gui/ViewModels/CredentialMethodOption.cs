// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using CommunityToolkit.Mvvm.ComponentModel;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>A credential source shown in the Sign page method selector: stable identity, updatable display name.</summary>
public sealed partial class CredentialMethodOption : ViewModelBase
{
    public const string Pkcs11Id = "pkcs11";
    public const string CertificateFileId = "pfx";

    [ObservableProperty]
    private string _displayName;

    public CredentialMethodOption(string id, string displayName, bool isPlugin = false)
    {
        Id = id;
        _displayName = displayName;
        IsPlugin = isPlugin;
    }

    public string Id { get; }

    public bool IsPlugin { get; }

    /// <summary>Re-reads the localized display name without changing identity.</summary>
    public void UpdateName(string displayName) => DisplayName = displayName;

    public override string ToString() => DisplayName;
}
