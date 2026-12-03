// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

public sealed class PadesBasicTests
{
    private static readonly byte[] OneByOnePng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

    [Fact]
    public async Task Sign_and_verify_invisible_pades_basic_passes()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        using var trustAnchor = TestCertificates.PublicCopy(cert);
        var operations = new PadesOperations();
        var pdf = MakeMinimalPdf();

        var signed = await operations.SignAsync(new PadesSignOptions(
            PdfDocument: pdf,
            Certificate: cert,
            Level: AdesLevel.BasicB));

        Assert.NotEmpty(signed.SignedPdf);
        Assert.False(signed.HasSignatureTimestamp);
        Assert.Equal("Basic", signed.AchievedLevel);

        var report = await operations.VerifyAsync(new PadesVerifyOptions(
            PdfDocument: signed.SignedPdf,
            TrustAnchors: [trustAnchor]));

        var signer = Assert.Single(report.Signers);
        Assert.Equal(ValidationIndication.TotalPassed, signer.Indication);
        Assert.True(signer.IsSignatureValid);
        Assert.True(signer.IsChainTrusted);
    }

    [Fact]
    public async Task Sign_visible_with_coordinates_and_png_image_and_sequential_countersign_passes_both()
    {
        using var cert1 = TestCertificates.CreateSelfSigned("P7mLinuxToolbox Test Signer 1");
        using var cert2 = TestCertificates.CreateSelfSigned("P7mLinuxToolbox Test Signer 2");
        using var anchor1 = TestCertificates.PublicCopy(cert1);
        using var anchor2 = TestCertificates.PublicCopy(cert2);
        var operations = new PadesOperations();
        var pdf = MakeMinimalPdf();

        var first = await operations.SignAsync(new PadesSignOptions(
            PdfDocument: pdf,
            Certificate: cert1,
            VisibleSignature: new PadesVisibleSignatureOptions(
                Placement: new PadesSignatureRect(Page: 1, X: 40, Y: 40, Width: 180, Height: 60),
                Reason: "Initial approval",
                Location: "Milan",
                ImagePng: OneByOnePng)));

        var second = await operations.SignAsync(new PadesSignOptions(
            PdfDocument: first.SignedPdf,
            Certificate: cert2,
            VisibleSignature: new PadesVisibleSignatureOptions(
                Placement: new PadesSignatureRect(Page: 1, X: 250, Y: 40, Width: 180, Height: 60),
                Reason: "Countersignature",
                Location: "Rome")));

        var report = await operations.VerifyAsync(new PadesVerifyOptions(
            PdfDocument: second.SignedPdf,
            TrustAnchors: [anchor1, anchor2]));

        Assert.Equal(2, report.Signers.Count);
        Assert.All(report.Signers, s =>
        {
            Assert.Equal(ValidationIndication.TotalPassed, s.Indication);
            Assert.True(s.IsSignatureValid);
            Assert.True(s.IsChainTrusted);
        });
    }

    [Fact]
    public async Task List_and_sign_existing_empty_signature_field_succeeds()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        using var trustAnchor = TestCertificates.PublicCopy(cert);
        var operations = new PadesOperations();
        var pdf = MakePdfWithEmptySigField("ApproverSig");

        var emptyBefore = await operations.ListEmptySignatureFieldsAsync(pdf);
        Assert.Equal(["ApproverSig"], emptyBefore);

        var signed = await operations.SignAsync(new PadesSignOptions(
            PdfDocument: pdf,
            Certificate: cert,
            VisibleSignature: new PadesVisibleSignatureOptions(
                ExistingFieldName: "ApproverSig",
                Reason: "Signed in pre-existing field")));

        var emptyAfter = await operations.ListEmptySignatureFieldsAsync(signed.SignedPdf);
        Assert.Empty(emptyAfter);

        var report = await operations.VerifyAsync(new PadesVerifyOptions(
            PdfDocument: signed.SignedPdf,
            TrustAnchors: [trustAnchor]));

        var signer = Assert.Single(report.Signers);
        Assert.Equal(ValidationIndication.TotalPassed, signer.Indication);
    }

    [Fact]
    public async Task Verify_tampered_signed_pdf_fails()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        using var trustAnchor = TestCertificates.PublicCopy(cert);
        var operations = new PadesOperations();
        var pdf = MakeMinimalPdf();

        var signed = await operations.SignAsync(new PadesSignOptions(
            PdfDocument: pdf,
            Certificate: cert));

        var tampered = (byte[])signed.SignedPdf.Clone();
        // Corrupt a byte inside the first PDF catalog/page area before ByteRange end
        var idx = Array.IndexOf(tampered, (byte)'M');
        Assert.True(idx >= 0);
        tampered[idx] = (byte)'X';

        var report = await operations.VerifyAsync(new PadesVerifyOptions(
            PdfDocument: tampered,
            TrustAnchors: [trustAnchor]));

        Assert.NotEmpty(report.Signers);
        Assert.Contains(report.Signers, s => s.Indication == ValidationIndication.TotalFailed || !s.IsSignatureValid);
    }

    [Fact]
    public async Task Timestamp_level_without_tsa_throws_clear_error()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        var operations = new PadesOperations();
        var pdf = MakeMinimalPdf();

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            operations.SignAsync(new PadesSignOptions(pdf, Certificate: cert, Level: AdesLevel.TimestampedT)).AsTask());
        Assert.Contains("TSA", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] MakeMinimalPdf()
    {
        var sb = new StringBuilder();
        var offsets = new List<int>();
        sb.Append("%PDF-1.4\n");
        void Obj(int id, string body) { offsets.Add(sb.Length); sb.Append($"{id} 0 obj\n{body}\nendobj\n"); }
        Obj(1, "<< /Type /Catalog /Pages 2 0 R >>");
        Obj(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] >>");
        var xref = sb.Length;
        sb.Append($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private static byte[] MakePdfWithEmptySigField(string fieldName)
    {
        var sb = new StringBuilder();
        var offsets = new List<int>();
        sb.Append("%PDF-1.4\n");
        void Obj(int id, string body) { offsets.Add(sb.Length); sb.Append($"{id} 0 obj\n{body}\nendobj\n"); }
        Obj(1, "<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [4 0 R] /SigFlags 3 >> >>");
        Obj(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Annots [4 0 R] >>");
        Obj(4, $"<< /Type /Annot /Subtype /Widget /FT /Sig /T ({fieldName}) /Rect [50 50 250 120] /P 3 0 R >>");
        var xref = sb.Length;
        sb.Append($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }
}
