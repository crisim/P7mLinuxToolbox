// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

/// <summary>Fake remote signer that signs locally: proves the plugin host contract without any HTTPS service.</summary>
internal sealed class FakeRemoteSigner : IRemoteSigner
{
    private readonly RSA _key;

    public FakeRemoteSigner(X509Certificate2 certificate, RSA key)
    {
        Certificate = certificate;
        Chain = [];
        _key = key;
    }

    public X509Certificate2 Certificate { get; }

    public IReadOnlyList<X509Certificate2> Chain { get; }

    public ValueTask<byte[]> SignAsync(RemoteSignRequest request, CancellationToken cancellationToken = default)
    {
        var signature = _key.SignHash(
            SHA256.HashData(request.DataToSign),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        return ValueTask.FromResult(signature);
    }
}

internal sealed class FakeSignaturePlugin : ISignaturePlugin
{
    public string Id => "fake-test";

    public string DisplayName => "Fake Test Plugin";

    public string Description => "In-memory test plugin (no network).";

    public ValueTask<IRemoteSigner> ConnectAsync(IReadOnlyDictionary<string, string?> options, PluginPromptHandler? prompt = null, CancellationToken cancellationToken = default)
    {
        var key = RSA.Create(2048);
        var req = new CertificateRequest("CN=Fake Plugin", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, false));
        var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        IRemoteSigner signer = new FakeRemoteSigner(cert, key);
        return ValueTask.FromResult(signer);
    }
}

public sealed class PluginSystemTests
{
    [Fact]
    public async Task Plugin_loader_discovers_fake_plugin()
    {
        var plugins = PluginLoader.LoadFromAssembly(typeof(FakeSignaturePlugin).Assembly);
        Assert.Contains(plugins, p => p.Id == "fake-test");
    }

    [Fact]
    public async Task Remote_signer_signs_cades_pades_xades_and_verifies()
    {
        var plugin = new FakeSignaturePlugin();
        var remote = await plugin.ConnectAsync(new Dictionary<string, string?>());
        using var anchor = TestCertificates.PublicCopy(remote.Certificate);

        // CAdES
        var cades = new CadesOperations();
        var cadesSigned = await cades.SignAsync(new CadesSignOptions(
            Content: "via plugin"u8.ToArray(),
            RemoteSigner: remote));
        var cadesReport = await cades.VerifyAsync(new CadesVerifyOptions(
            Signature: cadesSigned.Signature,
            TrustAnchors: [anchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(cadesReport.Signers).Indication);

        // PAdES
        var pades = new PadesOperations();
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj\n<< >>\nendobj\ntrailer\n<< /Root 1 0 R >>\n");
        var padesSigned = await pades.SignAsync(new PadesSignOptions(
            PdfDocument: MakeMinimalPdf(),
            RemoteSigner: remote));
        var padesReport = await pades.VerifyAsync(new PadesVerifyOptions(
            PdfDocument: padesSigned.SignedPdf,
            TrustAnchors: [anchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(padesReport.Signers).Indication);

        // XAdES
        var xades = new XadesOperations();
        var xadesSigned = await xades.SignAsync(new XadesSignOptions(
            Content: "<doc>plugin</doc>"u8.ToArray(),
            RemoteSigner: remote));
        var xadesReport = await xades.VerifyAsync(new XadesVerifyOptions(
            SignedXml: xadesSigned.SignedXml,
            TrustAnchors: [anchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(xadesReport.Signers).Indication);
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
}
