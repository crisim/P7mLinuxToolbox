// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

public sealed class CadesCounterSignTests
{
    [Fact]
    public async Task CounterSign_adds_signature_to_report()
    {
        using var cert1 = TestCertificates.CreateSelfSigned("P7mLinuxToolbox Test Signer 1");
        using var cert2 = TestCertificates.CreateSelfSigned("P7mLinuxToolbox Test Signer 2");
        var operations = new CadesOperations();
        var content = "documento da controfirmare"u8.ToArray();

        var signed = await operations.SignAsync(new CadesSignOptions(
            Content: content,
            Certificate: cert1,
            ContentType: CadesContentType.Enveloped));

        var counterSigned = await operations.CounterSignAsync(new CadesCounterSignOptions(
            Signature: signed.Signature,
            Certificate: cert2,
            SignerIndex: 0));

        var report = await operations.VerifyAsync(new CadesVerifyOptions(
            Signature: counterSigned,
            TrustAnchors: [TestCertificates.PublicCopy(cert1), TestCertificates.PublicCopy(cert2)]));

        var signer = Assert.Single(report.Signers);
        Assert.Equal(ValidationIndication.TotalPassed, signer.Indication);
        var counter = Assert.Single(signer.CounterSignatures);
        Assert.Equal(ValidationIndication.TotalPassed, counter.Indication);
    }
}
