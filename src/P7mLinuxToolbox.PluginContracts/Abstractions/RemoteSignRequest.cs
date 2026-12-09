// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Hash-sign request forwarded to an external (remote/plugin) signer.</summary>
/// <remarks>Format-agnostic: CAdES, PAdES, and XAdES all funnel through this shape via an internal adapter.</remarks>
public sealed record RemoteSignRequest(
    byte[] DataToSign,
    HashAlgorithmName HashAlgorithm,
    string SignatureAlgorithmOid,
    string? OperationId = null)
{
    public byte[] DataToSign { get; } = DataToSign is { Length: > 0 }
        ? DataToSign
        : throw new ArgumentException("The data to sign cannot be empty.", nameof(DataToSign));
}
