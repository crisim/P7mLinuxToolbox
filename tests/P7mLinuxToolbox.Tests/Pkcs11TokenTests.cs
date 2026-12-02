// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;
using SimpleSign.Signers.Pkcs11;

namespace P7mLinuxToolbox.Tests;

public sealed class Pkcs11TokenTests
{
    [Fact]
    [Trait("Category", "Token")]
    public async Task Lists_tokens_and_signs_when_library_is_configured()
    {
        var libraryPath = Environment.GetEnvironmentVariable("P7M_PKCS11_LIBRARY");
        if (string.IsNullOrWhiteSpace(libraryPath))
        {
            Assert.True(true, "Set P7M_PKCS11_LIBRARY to enable PKCS#11 token tests.");
            return;
        }

        var pin = Environment.GetEnvironmentVariable("P7M_PKCS11_PIN");
        if (string.IsNullOrWhiteSpace(pin))
        {
            Assert.True(true, "Set P7M_PKCS11_PIN to enable PKCS#11 signing test.");
            return;
        }

        var provider = new Pkcs11TokenProvider();
        var tokens = await provider.ListAsync(libraryPath);
        Assert.NotEmpty(tokens);

        var tokenWithCert = tokens.FirstOrDefault(t => t.Certificates.Count > 0);
        Assert.NotNull(tokenWithCert);

        var certificateInfo = tokenWithCert!.Certificates[0];

        using var signer = Pkcs11Signer.Open(new Pkcs11SignerOptions
        {
            LibraryPath = libraryPath,
            Pin = pin,
            TokenLabel = tokenWithCert.Label.Length > 0 ? tokenWithCert.Label : null,
            SlotId = tokenWithCert.SlotId,
            KeyLabel = certificateInfo.Label.Length > 0 ? certificateInfo.Label : null
        });

        var operations = new CadesOperations();
        var content = "signed with pkcs11"u8.ToArray();

        var signed = await operations.SignAsync(new CadesSignOptions(
            Content: content,
            Signer: new Pkcs11SignerSpec(libraryPath, pin,
                CertificateLabel: certificateInfo.Label.Length > 0 ? certificateInfo.Label : null,
                SlotId: tokenWithCert.SlotId)));

        Assert.NotEmpty(signed.Signature);
        Assert.Equal("application/pkcs7-mime", signed.ContentType);

        var verify = await operations.VerifyAsync(new CadesVerifyOptions(
            Signature: signed.Signature,
            TrustAnchors: [signer.Certificate]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(verify.Signers).Indication);
    }
}
