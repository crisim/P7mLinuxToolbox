// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>High-level PAdES operations exposed by the toolbox.</summary>
public interface IPadesOperations
{
    /// <summary>Signs a PDF document (invisible or visible signature, or appending a sequential signature).</summary>
    ValueTask<PadesSignResult> SignAsync(PadesSignOptions options, CancellationToken cancellationToken = default);

    /// <summary>Validates all PAdES signatures present in the PDF document.</summary>
    ValueTask<ValidationReport> VerifyAsync(PadesVerifyOptions options, CancellationToken cancellationToken = default);

    /// <summary>Lists empty (unsigned) AcroForm signature field names in the PDF document.</summary>
    ValueTask<IReadOnlyList<string>> ListEmptySignatureFieldsAsync(byte[] pdfDocument, CancellationToken cancellationToken = default);

    /// <summary>Counts embedded (signed) PAdES signatures in the PDF document.</summary>
    ValueTask<int> CountSignaturesAsync(byte[] pdfDocument, CancellationToken cancellationToken = default);
}
