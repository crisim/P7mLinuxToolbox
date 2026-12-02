// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Options for validating a CAdES/P7M signature.</summary>
/// <param name="Signature">The DER-encoded CMS SignedData (.p7s/.p7m).</param>
/// <param name="OriginalContent">Original document; required for detached signatures, optional for enveloped.</param>
/// <param name="TrustSystemRoots">When true, the platform/system roots are used to validate the chain.</param>
/// <param name="TrustAnchors">Additional trust anchors, e.g. the test certificate for offline validation.</param>
public sealed record CadesVerifyOptions(
    byte[] Signature,
    byte[]? OriginalContent = null,
    bool TrustSystemRoots = false,
    IReadOnlyList<X509Certificate2>? TrustAnchors = null)
{
    public byte[] Signature { get; } = Signature is { Length: > 0 }
        ? Signature
        : throw new ArgumentException("The signature content cannot be empty.", nameof(Signature));
}
