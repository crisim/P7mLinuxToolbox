// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Options for countersigning an existing XAdES signature.</summary>
public sealed record XadesCounterSignOptions(
    byte[] SignedXml,
    Pkcs11SignerSpec? Signer = null,
    string? SignatureId = null,
    int SignerIndex = 0,
    X509Certificate2? Certificate = null)
{
    public byte[] SignedXml { get; } = SignedXml is { Length: > 0 }
        ? SignedXml
        : throw new ArgumentException("The signed XML cannot be empty.", nameof(SignedXml));

    public Pkcs11SignerSpec? Signer { get; } = Signer is null && Certificate is null
        ? throw new ArgumentException("A PKCS#11 signer or an in-memory certificate is required.")
        : Signer;
}
