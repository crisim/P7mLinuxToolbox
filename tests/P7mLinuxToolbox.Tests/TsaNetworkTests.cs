// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

/// <summary>Opt-in real-TSA smoke tests. Set P7M_TSA_URL and run with Category=Tsa.</summary>
[Trait("Category", "Tsa")]
public sealed class TsaNetworkTests
{
    [Fact]
    public async Task B_t_signing_with_configured_tsa_produces_timestamp()
    {
        var url = Environment.GetEnvironmentVariable("P7M_TSA_URL");
        if (string.IsNullOrWhiteSpace(url))
            return;

        using var cert = TestCertificates.CreateSelfSigned();
        var result = await new Core.CadesOperations().SignAsync(new CadesSignOptions(
            Content: "timestamp smoke test"u8.ToArray(),
            Certificate: cert,
            Level: AdesLevel.TimestampedT,
            TsaUrl: url));

        Assert.True(result.HasSignatureTimestamp);
    }
}
