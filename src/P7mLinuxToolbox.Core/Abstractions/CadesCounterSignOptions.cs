// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Options for countersigning an existing CAdES signature.</summary>
public sealed record CadesCounterSignOptions(
    byte[] Signature,
    Pkcs11SignerSpec? Signer = null,
    int SignerIndex = 0,
    X509Certificate2? Certificate = null)
{
    public byte[] Signature { get; } = Signature is { Length: > 0 }
        ? Signature
        : throw new ArgumentException("The signature content cannot be empty.", nameof(Signature));

    public Pkcs11SignerSpec? Signer { get; } = Signer is null && Certificate is null
        ? throw new ArgumentException("A PKCS#11 signer or an in-memory certificate is required.")
        : Signer;
}
