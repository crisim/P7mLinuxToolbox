// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Options for validating signatures embedded in a PDF document.</summary>
public sealed record PadesVerifyOptions(
    byte[] PdfDocument,
    bool TrustSystemRoots = false,
    IReadOnlyList<X509Certificate2>? TrustAnchors = null)
{
    public byte[] PdfDocument { get; } = PdfDocument is { Length: > 0 }
        ? PdfDocument
        : throw new ArgumentException("The PDF document cannot be empty.", nameof(PdfDocument));
}
