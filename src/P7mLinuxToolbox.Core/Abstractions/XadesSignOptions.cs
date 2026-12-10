// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Options for signing an XML or binary payload as XAdES.</summary>
/// <remarks>Exactly one credential is required: a PKCS#11 token, an in-memory certificate for offline signing, or a plugin-supplied remote signer.</remarks>
public sealed record XadesSignOptions(
    byte[] Content,
    Pkcs11SignerSpec? Signer = null,
    XadesPackaging Packaging = XadesPackaging.Enveloped,
    AdesLevel Level = AdesLevel.BasicB,
    X509Certificate2? Certificate = null,
    string? DataUri = null,
    IRemoteSigner? RemoteSigner = null,
    string? TsaUrl = null,
    ITimestamper? Timestamper = null)
{
    public byte[] Content { get; } = Content is { Length: > 0 }
        ? Content
        : throw new ArgumentException("The signed content cannot be empty.", nameof(Content));

    public Pkcs11SignerSpec? Signer { get; } = RequireSingleCredential(Signer, Certificate, RemoteSigner);

    public X509Certificate2? Certificate { get; } = CountCredentials(Signer, Certificate, RemoteSigner) > 1
        ? throw new ArgumentException("Use only one credential: PKCS#11 signer, in-memory certificate, or remote signer.", nameof(Certificate))
        : Certificate;

    public IRemoteSigner? RemoteSigner { get; } = CountCredentials(Signer, Certificate, RemoteSigner) > 1
        ? throw new ArgumentException("Use only one credential: PKCS#11 signer, in-memory certificate, or remote signer.", nameof(RemoteSigner))
        : RemoteSigner;

    private static Pkcs11SignerSpec? RequireSingleCredential(Pkcs11SignerSpec? signer, X509Certificate2? certificate, IRemoteSigner? remote)
    {
        if (CountCredentials(signer, certificate, remote) != 1)
            throw new ArgumentException("A PKCS#11 signer, an in-memory certificate, or a remote signer is required.", nameof(signer));
        return signer;
    }

    private static int CountCredentials(Pkcs11SignerSpec? signer, X509Certificate2? certificate, IRemoteSigner? remote) =>
        (signer is not null ? 1 : 0) + (certificate is not null ? 1 : 0) + (remote is not null ? 1 : 0);
}
