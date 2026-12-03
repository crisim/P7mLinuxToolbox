// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>A credential source shown in the Sign page method selector: built-in or plugin-supplied.</summary>
public sealed class CredentialMethodOption
{
    public const string Pkcs11Id = "pkcs11";
    public const string CertificateFileId = "pfx";

    public CredentialMethodOption(string id, string displayName, bool isPlugin = false)
    {
        Id = id;
        DisplayName = displayName;
        IsPlugin = isPlugin;
    }

    public string Id { get; }

    public string DisplayName { get; }

    public bool IsPlugin { get; }

    public override string ToString() => DisplayName;
}
