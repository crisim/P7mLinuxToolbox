// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text;

namespace P7mLinuxToolbox.Cli;

/// <summary>Minimal in-memory PDF builders for the test-files command (manual GUI testing).</summary>
internal static class TestPdfBuilder
{
    public static byte[] Minimal()
    {
        var sb = new StringBuilder();
        var offsets = new List<int>();
        sb.Append("%PDF-1.4\n");
        Obj(sb, offsets, 1, "<< /Type /Catalog /Pages 2 0 R >>");
        Obj(sb, offsets, 2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(sb, offsets, 3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] >>");
        return Finish(sb, offsets);
    }

    public static byte[] WithEmptySignatureFields(params string[] fieldNames)
    {
        if (fieldNames.Length == 0)
            throw new ArgumentException("At least one field name is required.", nameof(fieldNames));

        var sb = new StringBuilder();
        var offsets = new List<int>();
        sb.Append("%PDF-1.4\n");
        var refs = string.Join(" ", fieldNames.Select((_, i) => $"{4 + i} 0 R"));
        Obj(sb, offsets, 1, $"<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [{refs}] /SigFlags 3 >> >>");
        Obj(sb, offsets, 2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(sb, offsets, 3, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Annots [{refs}] >>");
        for (var i = 0; i < fieldNames.Length; i++)
            Obj(sb, offsets, 4 + i, $"<< /Type /Annot /Subtype /Widget /FT /Sig /T ({fieldNames[i]}) /Rect [50 {50 + i * 100} 250 {120 + i * 100}] /P 3 0 R >>");
        return Finish(sb, offsets);
    }

    private static void Obj(StringBuilder sb, List<int> offsets, int id, string body)
    {
        offsets.Add(sb.Length);
        sb.Append($"{id} 0 obj\n{body}\nendobj\n");
    }

    private static byte[] Finish(StringBuilder sb, List<int> offsets)
    {
        var xref = sb.Length;
        sb.Append($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }
}
