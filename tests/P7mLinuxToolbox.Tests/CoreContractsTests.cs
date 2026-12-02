// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

public sealed class CoreContractsTests
{
    [Fact]
    public void Pkcs11SignerSpec_rejects_empty_library_path()
    {
        Assert.Throws<ArgumentException>(() => new Pkcs11SignerSpec("", "1234"));
    }

    [Fact]
    public void Pkcs11SignerSpec_rejects_empty_pin()
    {
        Assert.Throws<ArgumentException>(() => new Pkcs11SignerSpec("/usr/lib/opensc-pkcs11.so", " "));
    }

    [Fact]
    public void CadesSignOptions_rejects_empty_content()
    {
        var signer = new Pkcs11SignerSpec("/usr/lib/opensc-pkcs11.so", "1234");
        Assert.Throws<ArgumentException>(() => new CadesSignOptions([], signer));
    }

    [Fact]
    public async Task Fake_operations_satisfy_contract()
    {
        ICadesOperations ops = new FakeCadesOperations();
        var signer = new Pkcs11SignerSpec("/usr/lib/opensc-pkcs11.so", "1234");
        var content = "hello"u8.ToArray();

        var sign = await ops.SignAsync(new CadesSignOptions(content, signer));
        Assert.Equal("application/pkcs7-mime", sign.ContentType);
        Assert.NotEmpty(sign.Signature);

        var report = await ops.VerifyAsync(new CadesVerifyOptions(sign.Signature, content));
        Assert.Single(report.Signers);
        Assert.Equal(ValidationIndication.TotalPassed, report.Signers[0].Indication);

        var extracted = await ops.ExtractAsync(sign.Signature);
        Assert.True(extracted.WasEnveloped);
        Assert.Equal(content, extracted.Content);

        var countersigned = await ops.CounterSignAsync(new CadesCounterSignOptions(sign.Signature, signer));
        Assert.NotEmpty(countersigned);
    }

    private sealed class FakeCadesOperations : ICadesOperations
    {
        public ValueTask<CadesSignResult> SignAsync(CadesSignOptions options, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(new CadesSignResult([1, 2, 3], "application/pkcs7-mime"));

        public ValueTask<ValidationReport> VerifyAsync(CadesVerifyOptions options, CancellationToken cancellationToken = default)
        {
            var signer = new SignerValidationResult(
                Index: 0,
                SignerSubject: "CN=Test",
                IsSignatureValid: true,
                IsChainTrusted: true,
                Indication: ValidationIndication.TotalPassed,
                SubIndication: null,
                SigningTime: DateTimeOffset.UtcNow,
                Errors: [],
                Warnings: [],
                CounterSignatures: []);
            return ValueTask.FromResult(new ValidationReport([signer]));
        }

        public ValueTask<ExtractionResult> ExtractAsync(byte[] signature, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(new ExtractionResult("hello"u8.ToArray(), true));

        public ValueTask<byte[]> CounterSignAsync(CadesCounterSignOptions options, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(new byte[] { 1, 2, 3, 4 });
    }
}
