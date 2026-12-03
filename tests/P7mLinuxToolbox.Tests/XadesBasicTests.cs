// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

public sealed class XadesBasicTests
{
    [Fact]
    public async Task Sign_and_verify_enveloped_xades_basic_passes()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        using var trustAnchor = TestCertificates.PublicCopy(cert);
        var operations = new XadesOperations();
        var xml = "<invoice><id>INV-42</id><amount>100.00</amount></invoice>"u8.ToArray();

        var signed = await operations.SignAsync(new XadesSignOptions(
            Content: xml,
            Certificate: cert,
            Packaging: XadesPackaging.Enveloped));

        Assert.NotEmpty(signed.SignedXml);
        Assert.False(signed.HasSignatureTimestamp);
        Assert.Equal("Basic", signed.AchievedLevel);

        var report = await operations.VerifyAsync(new XadesVerifyOptions(
            SignedXml: signed.SignedXml,
            TrustAnchors: [trustAnchor]));

        var signer = Assert.Single(report.Signers);
        Assert.Equal(ValidationIndication.TotalPassed, signer.Indication);
        Assert.True(signer.IsSignatureValid);
        Assert.True(signer.IsChainTrusted);
    }

    [Fact]
    public async Task Sign_and_verify_enveloping_and_detached_xades_passes()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        using var trustAnchor = TestCertificates.PublicCopy(cert);
        var operations = new XadesOperations();
        var xml = "<doc><item>payload</item></doc>"u8.ToArray();

        var enveloping = await operations.SignAsync(new XadesSignOptions(
            Content: xml,
            Certificate: cert,
            Packaging: XadesPackaging.Enveloping));

        var envelopingReport = await operations.VerifyAsync(new XadesVerifyOptions(
            SignedXml: enveloping.SignedXml,
            TrustAnchors: [trustAnchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(envelopingReport.Signers).Indication);

        var detached = await operations.SignAsync(new XadesSignOptions(
            Content: xml,
            Certificate: cert,
            Packaging: XadesPackaging.Detached));

        var detachedReport = await operations.VerifyAsync(new XadesVerifyOptions(
            SignedXml: detached.SignedXml,
            OriginalContent: xml,
            TrustAnchors: [trustAnchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(detachedReport.Signers).Indication);
    }

    [Fact]
    public async Task CounterSign_xades_adds_countersignature_to_report()
    {
        using var cert1 = TestCertificates.CreateSelfSigned("P7mLinuxToolbox Test Signer 1");
        using var cert2 = TestCertificates.CreateSelfSigned("P7mLinuxToolbox Test Signer 2");
        using var anchor1 = TestCertificates.PublicCopy(cert1);
        using var anchor2 = TestCertificates.PublicCopy(cert2);
        var operations = new XadesOperations();
        var xml = "<contract><clause>1</clause></contract>"u8.ToArray();

        var signed = await operations.SignAsync(new XadesSignOptions(
            Content: xml,
            Certificate: cert1,
            Packaging: XadesPackaging.Enveloped));

        var counterSigned = await operations.CounterSignAsync(new XadesCounterSignOptions(
            SignedXml: signed.SignedXml,
            Certificate: cert2,
            SignerIndex: 0));

        var report = await operations.VerifyAsync(new XadesVerifyOptions(
            SignedXml: counterSigned,
            TrustAnchors: [anchor1, anchor2]));

        var signer = Assert.Single(report.Signers);
        Assert.Equal(ValidationIndication.TotalPassed, signer.Indication);
        var counter = Assert.Single(signer.CounterSignatures);
        Assert.Equal(ValidationIndication.TotalPassed, counter.Indication);
        Assert.True(counter.IsSignatureValid);
    }

    [Fact]
    public async Task Verify_tampered_xades_fails()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        using var trustAnchor = TestCertificates.PublicCopy(cert);
        var operations = new XadesOperations();
        var xml = "<doc><value>ORIGINAL</value></doc>"u8.ToArray();

        var signed = await operations.SignAsync(new XadesSignOptions(
            Content: xml,
            Certificate: cert));

        var tamperedXml = Encoding.UTF8.GetString(signed.SignedXml).Replace("ORIGINAL", "TAMPERED");
        var report = await operations.VerifyAsync(new XadesVerifyOptions(
            SignedXml: Encoding.UTF8.GetBytes(tamperedXml),
            TrustAnchors: [trustAnchor]));

        var signer = Assert.Single(report.Signers);
        Assert.Equal(ValidationIndication.TotalFailed, signer.Indication);
        Assert.False(signer.IsSignatureValid);
    }

    [Fact]
    public async Task StripSignatures_removes_enveloped_signatures()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        var operations = new XadesOperations();
        var xml = "<doc><value>ORIGINAL</value></doc>"u8.ToArray();

        var signed = await operations.SignAsync(new XadesSignOptions(
            Content: xml,
            Certificate: cert,
            Packaging: XadesPackaging.Enveloped));

        var stripped = await operations.StripSignaturesAsync(signed.SignedXml);

        using var expectedStream = new MemoryStream(xml);
        using var actualStream = new MemoryStream(stripped);
        var expected = System.Xml.Linq.XDocument.Load(expectedStream);
        var actual = System.Xml.Linq.XDocument.Load(actualStream);
        Assert.True(System.Xml.Linq.XNode.DeepEquals(expected, actual));
    }

    [Fact]
    public async Task StripSignatures_without_signatures_throws_clear_error()
    {
        var operations = new XadesOperations();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            operations.StripSignaturesAsync("<doc><value>plain</value></doc>"u8.ToArray()).AsTask());
        Assert.Contains("no XAdES signatures", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Timestamp_level_without_tsa_throws_clear_error()
    {
        using var cert = TestCertificates.CreateSelfSigned();
        var operations = new XadesOperations();
        var xml = "<doc/>"u8.ToArray();

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            operations.SignAsync(new XadesSignOptions(xml, Certificate: cert, Level: AdesLevel.TimestampedT)).AsTask());
        Assert.Contains("TSA", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
