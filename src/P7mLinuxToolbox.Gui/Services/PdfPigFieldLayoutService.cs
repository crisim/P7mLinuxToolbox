// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using UglyToad.PdfPig;
using UglyToad.PdfPig.AcroForms;
using UglyToad.PdfPig.AcroForms.Fields;

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>PdfPig-backed field layout reader (Apache-2.0). Best effort: unreadable documents yield no layouts.</summary>
public sealed class PdfPigFieldLayoutService : IPdfFieldLayoutService
{
    public IReadOnlyList<SignatureFieldLayout> GetLayouts(byte[] pdfDocument, IReadOnlyList<string> emptyFieldNames)
    {
        ArgumentNullException.ThrowIfNull(pdfDocument);
        ArgumentNullException.ThrowIfNull(emptyFieldNames);
        if (pdfDocument.Length == 0 || emptyFieldNames.Count == 0)
            return [];

        var wanted = new HashSet<string>(emptyFieldNames, StringComparer.Ordinal);
        var layouts = new List<SignatureFieldLayout>();
        try
        {
            using var document = PdfDocument.Open(pdfDocument);
            if (!document.TryGetForm(out var form) || form?.Fields is null)
                return [];
            foreach (var field in AcroFormExtensions.GetFields(form))
            {
                if (field is not AcroSignatureField signature)
                    continue;
                var name = signature.Information?.PartialName;
                if (string.IsNullOrEmpty(name) || !wanted.Contains(name))
                    continue;
                if (signature.PageNumber is not int page || signature.Bounds is not { } bounds)
                    continue;
                if (bounds.Width <= 0 || bounds.Height <= 0)
                    continue;
                layouts.Add(new SignatureFieldLayout(
                    name, page, bounds.BottomLeft.X, bounds.BottomLeft.Y, bounds.Width, bounds.Height));
            }
        }
        catch
        {
            // Unreadable PDFs simply show no field overlay; signing by name still works.
            return [];
        }

        return emptyFieldNames
            .Where(name => layouts.Any(l => l.Name == name))
            .Select(name => layouts.First(l => l.Name == name))
            .ToArray();
    }
}
