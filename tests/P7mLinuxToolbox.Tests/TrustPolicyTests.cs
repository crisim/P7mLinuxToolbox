// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using P7mLinuxToolbox.Cli;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

/// <summary>Task 15: custom trust anchors, opt-in system roots, policy name, and JSON report export. Fully offline.</summary>
public sealed class TrustPolicyTests
{
    [Fact]
    public async Task Cades_verify_with_anchor_passes_and_reports_policy()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        using var anchor = TestCertificates.PublicCopy(cert);
        var operations = new CadesOperations();
        var content = "trust policy check"u8.ToArray();

        var signed = await operations.SignAsync(new CadesSignOptions(Content: content, Certificate: cert));
        var report = await operations.VerifyAsync(new CadesVerifyOptions(
            Signature: signed.Signature,
            TrustAnchors: [anchor]));

        var signer = Assert.Single(report.Signers);
        Assert.Equal(ValidationIndication.TotalPassed, signer.Indication);
        Assert.True(signer.IsChainTrusted);
        Assert.Equal(ValidationPolicy.Name, report.PolicyName);
    }

    [Fact]
    public async Task Cades_verify_without_anchor_is_not_trusted()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        var operations = new CadesOperations();
        var content = "untrusted check"u8.ToArray();

        var signed = await operations.SignAsync(new CadesSignOptions(Content: content, Certificate: cert));
        var report = await operations.VerifyAsync(new CadesVerifyOptions(Signature: signed.Signature));

        var signer = Assert.Single(report.Signers);
        Assert.False(signer.IsChainTrusted);
        Assert.NotEqual(ValidationIndication.TotalPassed, signer.Indication);
        Assert.Equal(ValidationPolicy.Name, report.PolicyName);
    }

    [Fact]
    public async Task Pades_verify_with_anchor_reports_policy()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        using var anchor = TestCertificates.PublicCopy(cert);
        var operations = new PadesOperations();

        var signed = await operations.SignAsync(new PadesSignOptions(
            PdfDocument: MakeMinimalPdf(),
            Certificate: cert));
        var report = await operations.VerifyAsync(new PadesVerifyOptions(
            PdfDocument: signed.SignedPdf,
            TrustAnchors: [anchor]));

        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(report.Signers).Indication);
        Assert.Equal(ValidationPolicy.Name, report.PolicyName);
    }

    [Fact]
    public async Task Xades_verify_with_anchor_reports_policy()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        using var anchor = TestCertificates.PublicCopy(cert);
        var operations = new XadesOperations();
        var xml = "<doc><value>trust</value></doc>"u8.ToArray();

        var signed = await operations.SignAsync(new XadesSignOptions(
            Content: xml,
            Certificate: cert,
            Packaging: XadesPackaging.Enveloped));
        var report = await operations.VerifyAsync(new XadesVerifyOptions(
            SignedXml: signed.SignedXml,
            TrustAnchors: [anchor]));

        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(report.Signers).Indication);
        Assert.Equal(ValidationPolicy.Name, report.PolicyName);
    }

    [Fact]
    public async Task Cli_verify_report_file_contains_policy_and_indication()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        var dir = Path.Combine(Path.GetTempPath(), $"p7m-trust-{Guid.NewGuid():N}");
        var previousUiCulture = CultureInfo.CurrentUICulture;
        // The CLI prints localized text; pin English so this assertion does not depend on
        // the host locale or on which test initialized the GUI culture first.
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        Directory.CreateDirectory(dir);
        try
        {
            var pfxPath = Path.Combine(dir, "signer.pfx");
            await File.WriteAllBytesAsync(pfxPath, cert.Export(X509ContentType.Pfx));
            var trustPath = Path.Combine(dir, "trust.cer");
            await File.WriteAllBytesAsync(trustPath, TestCertificates.PublicCopy(cert).Export(X509ContentType.Cert));
            var input = Path.Combine(dir, "doc.bin");
            await File.WriteAllBytesAsync(input, "report me"u8.ToArray());
            var signedPath = Path.Combine(dir, "doc.bin.p7m");
            var reportPath = Path.Combine(dir, "report.json");

            var signOut = new StringWriter();
            var signCode = await Program.RunAsync(
                ["sign", "--input", input, "--output", signedPath, "--pfx", pfxPath],
                signOut, new StringWriter());
            Assert.Equal(0, signCode);

            var verifyOut = new StringWriter();
            var verifyCode = await Program.RunAsync(
                ["verify", "--input", signedPath, "--trust", trustPath, "--report", reportPath],
                verifyOut, new StringWriter());
            Assert.Equal(0, verifyCode);

            var json = await File.ReadAllTextAsync(reportPath);
            Assert.Contains("TotalPassed", json, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(ValidationPolicy.Name, json, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("trustAnchorCount", json, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Report saved", verifyOut.ToString(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUiCulture;
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task Cli_verify_trust_system_flag_is_accepted_offline()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        var dir = Path.Combine(Path.GetTempPath(), $"p7m-trustsys-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            var pfxPath = Path.Combine(dir, "signer.pfx");
            await File.WriteAllBytesAsync(pfxPath, cert.Export(X509ContentType.Pfx));
            var input = Path.Combine(dir, "doc.bin");
            await File.WriteAllBytesAsync(input, "system roots flag"u8.ToArray());
            var signedPath = Path.Combine(dir, "doc.bin.p7m");

            var signCode = await Program.RunAsync(
                ["sign", "--input", input, "--output", signedPath, "--pfx", pfxPath],
                new StringWriter(), new StringWriter());
            Assert.Equal(0, signCode);

            var verifyOut = new StringWriter();
            var verifyCode = await Program.RunAsync(
                ["verify", "--input", signedPath, "--trust-system", "--json"],
                verifyOut, new StringWriter());

            // Self-signed cert does not chain to system roots; the flag must still be accepted
            // and reflected in the JSON report without requiring network access.
            Assert.Contains("trustSystemRoots", verifyOut.ToString(), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("TotalPassed", verifyOut.ToString(), StringComparison.Ordinal);
            _ = verifyCode;
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static byte[] MakeMinimalPdf()
    {
        var sb = new System.Text.StringBuilder();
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
        return System.Text.Encoding.ASCII.GetBytes(sb.ToString());
    }
}
