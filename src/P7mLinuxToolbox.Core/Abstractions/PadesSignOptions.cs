// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Options for signing a PDF document with PAdES.</summary>
/// <remarks>Exactly one credential is required: a PKCS#11 token or an in-memory certificate for offline signing.</remarks>
public sealed record PadesSignOptions(
    byte[] PdfDocument,
    Pkcs11SignerSpec? Signer = null,
    AdesLevel Level = AdesLevel.BasicB,
    X509Certificate2? Certificate = null,
    PadesVisibleSignatureOptions? VisibleSignature = null)
{
    public byte[] PdfDocument { get; } = PdfDocument is { Length: > 0 }
        ? PdfDocument
        : throw new ArgumentException("The PDF document cannot be empty.", nameof(PdfDocument));

    public Pkcs11SignerSpec? Signer { get; } = RequireSingleCredential(Signer, Certificate);

    public X509Certificate2? Certificate { get; } = Certificate is not null && Signer is not null
        ? throw new ArgumentException("Use either a PKCS#11 signer or an in-memory certificate, not both.", nameof(Certificate))
        : Certificate;

    private static Pkcs11SignerSpec? RequireSingleCredential(Pkcs11SignerSpec? signer, X509Certificate2? certificate) =>
        signer is null && certificate is null
            ? throw new ArgumentException("A PKCS#11 signer or an in-memory certificate is required.", nameof(signer))
            : signer;
}
