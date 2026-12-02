// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Target rectangle on a PDF page (1-based page number, coordinates and dimensions in PDF points).</summary>
public sealed record PadesSignatureRect(
    int Page,
    float X,
    float Y,
    float Width,
    float Height)
{
    public int Page { get; } = Page >= 1
        ? Page
        : throw new ArgumentOutOfRangeException(nameof(Page), "Page number must be 1 or greater.");

    public float Width { get; } = Width > 0
        ? Width
        : throw new ArgumentOutOfRangeException(nameof(Width), "Width must be greater than zero.");

    public float Height { get; } = Height > 0
        ? Height
        : throw new ArgumentOutOfRangeException(nameof(Height), "Height must be greater than zero.");
}
