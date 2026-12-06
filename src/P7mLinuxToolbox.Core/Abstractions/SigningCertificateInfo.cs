// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>A certificate whose private key can sign, discovered on a token or in a PKCS#12 file.</summary>
/// <param name="Subject">Certificate subject distinguished name.</param>
/// <param name="Issuer">Certificate issuer distinguished name.</param>
/// <param name="Label">Driver or file label, when the source provides one.</param>
/// <param name="Thumbprint">SHA-1 thumbprint used to identify the certificate.</param>
/// <param name="NotBefore">Start of the validity period.</param>
/// <param name="NotAfter">End of the validity period.</param>
/// <param name="TokenLabel">PKCS#11 token label; null or empty for file-based certificates.</param>
/// <param name="TokenSerialNumber">PKCS#11 token serial number; null or empty for file-based certificates.</param>
public sealed record SigningCertificateInfo(
    string Subject,
    string Issuer,
    string Label,
    string Thumbprint,
    DateTimeOffset NotBefore,
    DateTimeOffset NotAfter,
    string? TokenLabel = null,
    string? TokenSerialNumber = null);
