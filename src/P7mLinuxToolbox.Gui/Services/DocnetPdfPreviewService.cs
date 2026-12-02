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
        FlattenOnWhite(bytes);
        return new PdfBitmap(width, height, bytes, scaleFactor);
    }

    /// <summary>Composites PDFium's straight-alpha BGRA output onto white, so pages without a painted background look like paper.</summary>
    private static void FlattenOnWhite(byte[] bgra)
    {
        for (var i = 0; i < bgra.Length; i += 4)
        {
            var alpha = bgra[i + 3];
            if (alpha == 255)
                continue;
            var inverse = 255 - alpha;
            bgra[i] = (byte)((bgra[i] * alpha + 255 * inverse + 127) / 255);
            bgra[i + 1] = (byte)((bgra[i + 1] * alpha + 255 * inverse + 127) / 255);
            bgra[i + 2] = (byte)((bgra[i + 2] * alpha + 255 * inverse + 127) / 255);
            bgra[i + 3] = 255;
        }
    }
}
