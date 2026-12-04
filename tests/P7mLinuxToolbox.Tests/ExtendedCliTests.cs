// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using P7mLinuxToolbox.Cli;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

public sealed class ExtendedCliTests
{
    [Fact]
    public async Task Pades_sign_verify_fields_and_sequential_sign_passes()
    {
        var dir = Path.Combine(Path.GetTempPath(), "p7m-padescli-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            var trust = Path.Combine(dir, "trust.cer");
            var input = Path.Combine(dir, "doc.pdf");
            var signed1 = Path.Combine(dir, "doc.sig1.pdf");
            var signed2 = Path.Combine(dir, "doc.sig2.pdf");
            await File.WriteAllBytesAsync(input, MakeMinimalPdf());
            WritePfx(pfx, "CN=PAdES CLI Signer");
            using (var c = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), null, X509KeyStorageFlags.EphemeralKeySet))
                await File.WriteAllBytesAsync(trust, c.Export(X509ContentType.Cert));

            var rc1 = await Program.RunAsync(["pades", "sign", "--input", input, "--output", signed1, "--pfx", pfx,
                "--page", "1", "--x", "40", "--y", "40", "--width", "180", "--height", "60",
                "--reason", "Approval", "--location", "Milan"], new StringWriter(), new StringWriter());
            Assert.Equal(0, rc1);

            var out2 = new StringWriter();
            var rc2 = await Program.RunAsync(["pades", "verify", "--input", signed1, "--trust", trust, "--json"], out2, new StringWriter());
            Assert.Equal(0, rc2);
            Assert.Contains("TotalPassed", out2.ToString());

            var out3 = new StringWriter();
            var rc3 = await Program.RunAsync(["pades", "fields", "--input", signed1], out3, new StringWriter());
            Assert.Equal(0, rc3);
            Assert.Equal("[]", out3.ToString().Trim());

            var formPdf = Path.Combine(dir, "form.pdf");
            var formSigned = Path.Combine(dir, "form.sig.pdf");
            await File.WriteAllBytesAsync(formPdf, MakePdfWithEmptySigField("FormField1"));

            var out3b = new StringWriter();
            var rc3b = await Program.RunAsync(["pades", "fields", "--input", formPdf], out3b, new StringWriter());
            Assert.Equal(0, rc3b);
            Assert.Contains("FormField1", out3b.ToString());

            var rc3c = await Program.RunAsync(["pades", "sign", "--input", formPdf, "--output", formSigned, "--pfx", pfx,
                "--existing-field", "FormField1"], new StringWriter(), new StringWriter());
            Assert.Equal(0, rc3c);

            var rc4 = await Program.RunAsync(["pades", "sign", "--input", signed1, "--output", signed2, "--pfx", pfx], new StringWriter(), new StringWriter());
            Assert.Equal(0, rc4);

            var out5 = new StringWriter();
            var rc5 = await Program.RunAsync(["pades", "verify", "--input", signed2, "--trust", trust, "--json"], out5, new StringWriter());
            Assert.Equal(0, rc5);
            Assert.Contains("\"Index\": 1", out5.ToString());
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public async Task Xades_sign_verify_and_countersign_passes()
    {
        var dir = Path.Combine(Path.GetTempPath(), "p7m-xadescli-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            var trust = Path.Combine(dir, "trust.cer");
            var input = Path.Combine(dir, "doc.xml");
            var signed = Path.Combine(dir, "doc.signed.xml");
            var detached = Path.Combine(dir, "doc.detached.xml");
            var counter = Path.Combine(dir, "doc.counter.xml");
            var xml = "<order><id>7</id></order>"u8.ToArray();
            await File.WriteAllBytesAsync(input, xml);
            WritePfx(pfx, "CN=XAdES CLI Signer");
            using (var c = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), null, X509KeyStorageFlags.EphemeralKeySet))
                await File.WriteAllBytesAsync(trust, c.Export(X509ContentType.Cert));

            var rc1 = await Program.RunAsync(["xades", "sign", "--input", input, "--output", signed, "--pfx", pfx], new StringWriter(), new StringWriter());
            Assert.Equal(0, rc1);

            var out2 = new StringWriter();
            var rc2 = await Program.RunAsync(["xades", "verify", "--input", signed, "--trust", trust, "--json"], out2, new StringWriter());
            Assert.Equal(0, rc2);
            Assert.Contains("TotalPassed", out2.ToString());

            var rc3 = await Program.RunAsync(["xades", "sign", "--input", input, "--output", detached, "--pfx", pfx,
                "--packaging", "detached", "--data-uri", "order.xml"], new StringWriter(), new StringWriter());
            Assert.Equal(0, rc3);

            var out4 = new StringWriter();
            var rc4 = await Program.RunAsync(["xades", "verify", "--input", detached, "--original", input, "--trust", trust, "--json"], out4, new StringWriter());
            Assert.Equal(0, rc4);
            Assert.Contains("TotalPassed", out4.ToString());

            var rc5 = await Program.RunAsync(["xades", "countersign", "--input", signed, "--output", counter, "--pfx", pfx, "--signer-index", "0"], new StringWriter(), new StringWriter());
            Assert.Equal(0, rc5);

            var out6 = new StringWriter();
            var rc6 = await Program.RunAsync(["xades", "verify", "--input", counter, "--trust", trust, "--json"], out6, new StringWriter());
            Assert.Equal(0, rc6);
            Assert.Contains("counterSignatures", out6.ToString());
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public async Task Plugins_lists_fake_plugin_and_signs_via_plugin()
    {
        var previous = Program.PluginResolver;
        Program.PluginResolver = (_, _) => [new FakeSignaturePlugin()];
        var dir = Path.Combine(Path.GetTempPath(), "p7m-plugincli-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var out1 = new StringWriter();
            var rc1 = await Program.RunAsync(["plugins"], out1, new StringWriter());
            Assert.Equal(0, rc1);
            Assert.Contains("fake-test", out1.ToString());

            var input = Path.Combine(dir, "doc.pdf");
            var signed = Path.Combine(dir, "doc.sig.pdf");
            await File.WriteAllBytesAsync(input, MakeMinimalPdf());

            var rc2 = await Program.RunAsync(["pades", "sign", "--input", input, "--output", signed, "--plugin", "fake-test"], new StringWriter(), new StringWriter());
            Assert.Equal(0, rc2);
            Assert.True(File.Exists(signed));

            var out3 = new StringWriter();
            var rc3 = await Program.RunAsync(["pades", "verify", "--input", signed, "--json"], out3, new StringWriter());
            Assert.Equal(0, rc3);
            Assert.Contains("Fake Plugin", out3.ToString());

            var err = new StringWriter();
            var rc4 = await Program.RunAsync(["pades", "sign", "--input", input, "--output", signed, "--plugin", "no-such-plugin"], new StringWriter(), err);
            Assert.NotEqual(0, rc4);
        }
        finally
        {
            Program.PluginResolver = previous;
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public async Task Xades_invalid_packaging_fails()
    {
        var dir = Path.Combine(Path.GetTempPath(), "p7m-xadespkg-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var input = Path.Combine(dir, "in.xml");
            await File.WriteAllBytesAsync(input, "<doc/> "u8.ToArray());
            var err = new StringWriter();
            var rc = await Program.RunAsync(["xades", "sign", "--input", input, "--output", Path.Combine(dir, "out.xml"), "--packaging", "bogus", "--pfx", Path.Combine(dir, "missing.pfx")], new StringWriter(), err);
            Assert.NotEqual(0, rc);
            Assert.Contains("packaging", err.ToString(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    static void WritePfx(string path, string subject)
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest(subject, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, false));
        using var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        File.WriteAllBytes(path, cert.Export(X509ContentType.Pfx));
    }

    static byte[] MakePdfWithEmptySigField(string fieldName)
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

    static byte[] MakeMinimalPdf()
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
}
