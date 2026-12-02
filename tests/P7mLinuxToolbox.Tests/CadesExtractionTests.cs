// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

public sealed class CadesExtractionTests
{
    [Fact]
    public async Task Extract_enveloped_returns_original_bytes()
    {
        using var certificate = TestCertificates.CreateSelfSigned();
        var operations = new CadesOperations();
        var content = "estrai questo contenuto"u8.ToArray();

        var signed = await operations.SignAsync(new CadesSignOptions(
            Content: content,
            Certificate: certificate,
            ContentType: CadesContentType.Enveloped));

        var extracted = await operations.ExtractAsync(signed.Signature);

        Assert.True(extracted.WasEnveloped);
        Assert.Equal(content, extracted.Content);
    }

    [Fact]
    public async Task Extract_detached_throws_clear_error()
    {
        using var certificate = TestCertificates.CreateSelfSigned();
        var operations = new CadesOperations();
        var content = "contenuto detached"u8.ToArray();

        var signed = await operations.SignAsync(new CadesSignOptions(
            Content: content,
            Certificate: certificate,
            ContentType: CadesContentType.Detached));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => operations.ExtractAsync(signed.Signature).AsTask());
        Assert.Contains("detached", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
