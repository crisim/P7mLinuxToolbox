// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Docnet.Core;
using Docnet.Core.Models;

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>PDFium-backed preview renderer (Docnet.Core). Kept behind <see cref="IPdfPreviewService"/> so tests use a fake.</summary>
public sealed class DocnetPdfPreviewService : IPdfPreviewService
{
    public int GetPageCount(byte[] pdfDocument)
    {
        ArgumentNullException.ThrowIfNull(pdfDocument);
        using var reader = DocLib.Instance.GetDocReader(pdfDocument, new PageDimensions(1.0));
        return reader.GetPageCount();
    }

    public ValueTask<PdfBitmap> RenderPageAsync(byte[] pdfDocument, int pageIndex, double scaleFactor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pdfDocument);
        if (pageIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        if (scaleFactor <= 0)
            throw new ArgumentOutOfRangeException(nameof(scaleFactor));

        return ValueTask.FromResult(RenderCore(pdfDocument, pageIndex, scaleFactor));
    }

    private static PdfBitmap RenderCore(byte[] pdfDocument, int pageIndex, double scaleFactor)
    {
        using var reader = DocLib.Instance.GetDocReader(pdfDocument, new PageDimensions(scaleFactor));
        if (pageIndex >= reader.GetPageCount())
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        using var page = reader.GetPageReader(pageIndex);
        var width = page.GetPageWidth();
        var height = page.GetPageHeight();
        // RenderAnnotations is required: PAdES visible signatures are widget annotations.
        var bytes = page.GetImage(RenderFlags.RenderAnnotations);
        if (bytes.Length != width * height * 4)
            throw new InvalidOperationException($"Unexpected PDFium image size {bytes.Length} for {width}x{height}.");
        return new PdfBitmap(width, height, bytes, scaleFactor);
    }
}
