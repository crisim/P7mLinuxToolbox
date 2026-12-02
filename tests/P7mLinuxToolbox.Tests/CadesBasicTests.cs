// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

public sealed class CadesBasicTests
{
    private static readonly byte[] Document = "documento di prova"u8.ToArray();

    [Fact]
    public async Task Enveloped_signature_is_valid_and_keeps_content_unchanged()
    {
        using var certificate = TestCertificates.CreateSelfSigned();
        using var trustAnchor = TestCertificates.PublicCopy(certificate);
        ICadesOperations operations = new CadesOperations();

        var signed = await operations.SignAsync(new CadesSignOptions(
            Content: Document,
            Certificate: certificate,
            ContentType: CadesContentType.Enveloped));

        Assert.NotEmpty(signed.Signature);
        Assert.Equal("application/pkcs7-mime", signed.ContentType);

        var report = await operations.VerifyAsync(new CadesVerifyOptions(
            Signature: signed.Signature,
            TrustAnchors: [trustAnchor]));

        var signer = Assert.Single(report.Signers);
        Assert.Equal(ValidationIndication.TotalPassed, signer.Indication);
        Assert.True(signer.IsSignatureValid);
        Assert.True(signer.IsChainTrusted);
        Assert.Empty(signer.Errors);
    }

    [Fact]
    public async Task Detached_signature_verifies_only_with_original_content()
    {
        using var certificate = TestCertificates.CreateSelfSigned();
        using var trustAnchor = TestCertificates.PublicCopy(certificate);
        ICadesOperations operations = new CadesOperations();

        var signed = await operations.SignAsync(new CadesSignOptions(
            Content: Document,
            Certificate: certificate,
            ContentType: CadesContentType.Detached));

        Assert.NotEmpty(signed.Signature);
        Assert.Equal("application/pkcs7-signature", signed.ContentType);

        var valid = await operations.VerifyAsync(new CadesVerifyOptions(
            Signature: signed.Signature,
            OriginalContent: Document,
            TrustAnchors: [trustAnchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(valid.Signers).Indication);

        var tampered = Document.ToArray();
        tampered[0] ^= 0x01;
        var invalid = await operations.VerifyAsync(new CadesVerifyOptions(
            Signature: signed.Signature,
            OriginalContent: tampered,
            TrustAnchors: [trustAnchor]));
        Assert.Equal(ValidationIndication.TotalFailed, Assert.Single(invalid.Signers).Indication);
    }

    [Fact]
    public async Task Basic_level_signature_has_no_timestamp()
    {
        using var certificate = TestCertificates.CreateSelfSigned();
        using var trustAnchor = TestCertificates.PublicCopy(certificate);
        ICadesOperations operations = new CadesOperations();

        var signed = await operations.SignAsync(new CadesSignOptions(
            Content: Document,
            Certificate: certificate,
            Level: AdesLevel.BasicB));

        var report = await operations.VerifyAsync(new CadesVerifyOptions(
            Signature: signed.Signature,
            TrustAnchors: [trustAnchor]));

        var signer = Assert.Single(report.Signers);
        Assert.False(signed.HasSignatureTimestamp);
        Assert.Equal(ValidationIndication.TotalPassed, signer.Indication);
    }
}

internal static class TestCertificates
{
    public static X509Certificate2 CreateSelfSigned(string? commonName = null)
    {
        var key = RSA.Create(2048);
        var request = new CertificateRequest(
            $"CN={commonName ?? "P7mLinuxToolbox Test Signer"}",
            key,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, false));
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }

    public static X509Certificate2 PublicCopy(X509Certificate2 certificate) =>
        X509CertificateLoader.LoadCertificate(certificate.Export(X509ContentType.Cert));
}
