// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using P7mLinuxToolbox.Cli;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

public sealed class CadesCliTests
{
    [Fact]
    public async Task Sign_verify_extract_countersign_end_to_end()
    {
        var dir = Path.Combine(Path.GetTempPath(), "p7m-cli-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var pfx1 = Path.Combine(dir, "signer1.pfx");
            var pfx2 = Path.Combine(dir, "signer2.pfx");
            var input = Path.Combine(dir, "input.bin");
            var p7m = Path.Combine(dir, "input.bin.p7m");
            var extracted = Path.Combine(dir, "out.bin");
            var p7m2 = Path.Combine(dir, "input.bin.cs.p7m");
            var content = Encoding.UTF8.GetBytes("contenuto cli");

            await File.WriteAllBytesAsync(input, content);
            WritePfx(pfx1, "CN=CLI Signer 1");
            WritePfx(pfx2, "CN=CLI Signer 2");

            var out1 = new StringWriter(); var err1 = new StringWriter();
            var rc1 = await Program.RunAsync(["sign", "--input", input, "--output", p7m, "--pfx", pfx1], out1, err1);
            Assert.Equal(0, rc1);
            Assert.True(File.Exists(p7m));

            var trust = Path.Combine(dir, "trust.cer");
            using (var c1 = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx1), null, X509KeyStorageFlags.EphemeralKeySet))
                await File.WriteAllBytesAsync(trust, c1.Export(X509ContentType.Cert));
            var out2 = new StringWriter(); var err2 = new StringWriter();
            var rc2 = await Program.RunAsync(["verify", "--input", p7m, "--trust", trust, "--json"], out2, err2);
            Assert.Equal(0, rc2);
            Assert.Contains("TotalPassed", out2.ToString());

            var out3 = new StringWriter(); var err3 = new StringWriter();
            var rc3 = await Program.RunAsync(["extract", "--input", p7m, "--output", extracted], out3, err3);
            Assert.Equal(0, rc3);
            Assert.Equal(content, await File.ReadAllBytesAsync(extracted));

            var out4 = new StringWriter(); var err4 = new StringWriter();
            var rc4 = await Program.RunAsync(["countersign", "--input", p7m, "--output", p7m2, "--pfx", pfx2], out4, err4);
            Assert.Equal(0, rc4);

            var out5 = new StringWriter(); var err5 = new StringWriter();
            var rc5 = await Program.RunAsync(["verify", "--input", p7m2, "--json"], out5, err5);
            Assert.Equal(0, rc5);
            var json = out5.ToString();
            Assert.Contains("counterSignatures", json);
            Assert.Contains("CLI Signer 2", json);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public async Task Unknown_command_returns_2()
    {
        var rc = await Program.RunAsync(["nope"], new StringWriter(), new StringWriter());
        Assert.Equal(2, rc);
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
}
