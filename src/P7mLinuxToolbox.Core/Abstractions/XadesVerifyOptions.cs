// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Options for validating a XAdES signature.</summary>
public sealed record XadesVerifyOptions(
    byte[] SignedXml,
    byte[]? OriginalContent = null,
    bool TrustSystemRoots = false,
    IReadOnlyList<X509Certificate2>? TrustAnchors = null)
{
    public byte[] SignedXml { get; } = SignedXml is { Length: > 0 }
        ? SignedXml
        : throw new ArgumentException("The signed XML cannot be empty.", nameof(SignedXml));
}
