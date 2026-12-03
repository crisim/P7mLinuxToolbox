// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>Locates empty signature-field widgets for the preview overlay. Rectangles come from the form definition, emptiness from SimpleSign.</summary>
public interface IPdfFieldLayoutService
{
    /// <summary>Returns layouts for the given empty field names (order preserved); fields without a known rectangle are skipped.</summary>
    IReadOnlyList<SignatureFieldLayout> GetLayouts(byte[] pdfDocument, IReadOnlyList<string> emptyFieldNames);
}
