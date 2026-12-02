// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

/// <summary>Nested envelopes: a visibly PAdES-signed PDF wrapped in an outer CAdES envelope.</summary>
public sealed class NestedEnvelopeTests
{
    [Fact]
    public async Task Pades_signed_pdf_wrapped_in_cades_verifies_both_layers()
    {
        using var cert = TestCertificates.CreateSelfSigned("Nested Envelope");
        using var anchor = TestCertificates.PublicCopy(cert);
        var pades = new PadesOperations();
        var cades = new CadesOperations();

        var pdf = MakePdfWithContent();
        var visiblySigned = await pades.SignAsync(new PadesSignOptions(
            PdfDocument: pdf,
            Certificate: cert,
            VisibleSignature: new PadesVisibleSignatureOptions(
                Placement: new PadesSignatureRect(1, 40, 40, 180, 60),
                Reason: "Approval")));

        var enveloped = await cades.SignAsync(new CadesSignOptions(
            Content: visiblySigned.SignedPdf,
            ContentType: CadesContentType.Enveloped,
            Certificate: cert));

        // Outer layer: the .p7m envelope validates as CAdES.
        var outer = await cades.VerifyAsync(new CadesVerifyOptions(
            Signature: enveloped.Signature,
            TrustAnchors: [anchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(outer.Signers).Indication);

        // Inner layer: extraction is byte-identical and still validates as PAdES.
        var extracted = await cades.ExtractAsync(enveloped.Signature);
        Assert.Equal(visiblySigned.SignedPdf, extracted.Content);
        var inner = await pades.VerifyAsync(new PadesVerifyOptions(
            PdfDocument: extracted.Content,
            TrustAnchors: [anchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(inner.Signers).Indication);
    }

    private static byte[] MakePdfWithContent()
    {
        var sb = new StringBuilder();
        var offsets = new List<int>();
        void Obj(int id, string body) { offsets.Add(sb.Length); sb.Append($"{id} 0 obj\n{body}\nendobj\n"); }
        var content = "0.9 0.9 0.9 rg 0 0 595 842 re f\nBT /F1 24 Tf 50 700 Td 15 TL (Hello PDF) Tj ET";
        sb.Append("%PDF-1.4\n");
        Obj(1, "<< /Type /Catalog /Pages 2 0 R >>");
        Obj(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R >>");
        Obj(4, $"<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}\nendstream");
        Obj(5, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
        var xref = sb.Length;
        sb.Append($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }
}
