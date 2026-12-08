// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text;
using System.Text.RegularExpressions;

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>Best-effort PDF/A identification from PDF header/XMP markers. Never throws; returns "not detected" on unreadable input.</summary>
public static class PdfAComplianceDetector
{
    public sealed record PdfAComplianceInfo(string? PdfVersion, string? PdfAPart, string? PdfAConformance)
    {
        public bool IsPdfA => !string.IsNullOrEmpty(PdfAPart);

        public string? PdfALabel => IsPdfA
            ? $"PDF/A-{PdfAPart}{(string.IsNullOrEmpty(PdfAConformance) ? string.Empty : PdfAConformance.ToUpperInvariant())}"
            : null;
    }

    public static PdfAComplianceInfo Detect(byte[]? pdfBytes)
    {
        if (pdfBytes is null || pdfBytes.Length < 5)
            return new PdfAComplianceInfo(null, null, null);

        // Latin-1 preserves bytes 1:1 so we can regex over the raw content without decoding errors.
        var text = Encoding.Latin1.GetString(pdfBytes);
        var version = DetectPdfVersion(text);
        var (part, conformance) = DetectPdfA(text);
        return new PdfAComplianceInfo(version, part, conformance);
    }

    private static string? DetectPdfVersion(string text)
    {
        // %PDF-1.7
        var match = Regex.Match(text, @"%PDF-(\d\.\d)", RegexOptions.CultureInvariant);
        return match.Success ? match.Groups[1].Value : null;
    }

    private static (string? Part, string? Conformance) DetectPdfA(string text)
    {
        // XMP markers appear as e.g. <pdfaid:part>2</pdfaid:part> <pdfaid:conformance>B</pdfaid:conformance>
        // or as attributes pdfaid:part="2" pdfaid:conformance="B".
        var part = MatchFirst(text,
            @"pdfaid:part\s*>\s*([0-9]+)\s*<",
            @"pdfaid:part\s*=\s*[""']([0-9]+)[""']");
        var conformance = MatchFirst(text,
            @"pdfaid:conformance\s*>\s*([A-Za-z]+)\s*<",
            @"pdfaid:conformance\s*=\s*[""']([A-Za-z]+)[""']");

        // Some producers expose only part.
        if (string.IsNullOrEmpty(part))
            return (null, null);

        return (part, string.IsNullOrEmpty(conformance) ? null : conformance.ToUpperInvariant());
    }

    private static string? MatchFirst(string text, params string[] patterns)
    {
        foreach (var pattern in patterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
                return match.Groups[1].Value.Trim();
        }
        return null;
    }
}
