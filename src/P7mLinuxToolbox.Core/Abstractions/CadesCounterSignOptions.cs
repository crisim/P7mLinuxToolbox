// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Options for countersigning an existing CAdES signature.</summary>
public sealed record CadesCounterSignOptions(
    byte[] Signature,
    Pkcs11SignerSpec? Signer = null,
    int SignerIndex = 0,
    X509Certificate2? Certificate = null,
    IRemoteSigner? RemoteSigner = null,
    AdesLevel Level = AdesLevel.BasicB,
    string? TsaUrl = null,
    ITimestamper? Timestamper = null)
{
    public byte[] Signature { get; } = Signature is { Length: > 0 }
        ? Signature
        : throw new ArgumentException("The signature content cannot be empty.", nameof(Signature));

    public Pkcs11SignerSpec? Signer { get; } = RequireSingleCredential(Signer, Certificate, RemoteSigner);

    private static Pkcs11SignerSpec? RequireSingleCredential(Pkcs11SignerSpec? signer, X509Certificate2? certificate, IRemoteSigner? remote)
    {
        var count = (signer is not null ? 1 : 0) + (certificate is not null ? 1 : 0) + (remote is not null ? 1 : 0);
        if (count != 1)
            throw new ArgumentException("A PKCS#11 signer, an in-memory certificate, or a remote signer is required.");
        return signer;
    }
}
