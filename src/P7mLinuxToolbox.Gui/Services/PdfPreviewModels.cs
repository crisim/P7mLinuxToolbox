// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>Raw page bitmap: BGRA32 pixels plus the scale factor (pixels per PDF point) used for rendering.</summary>
public sealed record PdfBitmap(int WidthPixels, int HeightPixels, byte[] BgraBytes, double ScaleFactor)
{
    public double WidthPoints => WidthPixels / ScaleFactor;

    public double HeightPoints => HeightPixels / ScaleFactor;
}

/// <summary>Renders PDF pages to bitmaps for the native Avalonia preview.</summary>
public interface IPdfPreviewService
{
    int GetPageCount(byte[] pdfDocument);

    ValueTask<PdfBitmap> RenderPageAsync(byte[] pdfDocument, int pageIndex, double scaleFactor, CancellationToken cancellationToken = default);
}
