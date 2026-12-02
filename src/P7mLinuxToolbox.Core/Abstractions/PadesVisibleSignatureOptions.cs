// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Visible appearance and field placement options for PAdES signatures.</summary>
/// <remarks>Supports coordinate-based boxes, existing empty AcroForm fields, text metadata, and PNG/JPEG images (e.g., handwritten mouse/touchscreen strokes).</remarks>
public sealed record PadesVisibleSignatureOptions(
    PadesSignatureRect? Placement = null,
    string? ExistingFieldName = null,
    string? FieldName = null,
    string? Reason = null,
    string? Location = null,
    byte[]? ImagePng = null,
    byte[]? ImageJpeg = null,
    bool ShowDate = true)
{
    public byte[]? ImagePng { get; } = ImagePng is not null && ImageJpeg is not null
        ? throw new ArgumentException("Provide either ImagePng or ImageJpeg, not both.", nameof(ImagePng))
        : ImagePng;
}
