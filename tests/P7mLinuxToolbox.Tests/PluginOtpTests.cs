// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

/// <summary>Simulates a remote-signing OTP step at connect time: the plugin prompts for a one-time code via the host callback.</summary>
internal sealed class FakeOtpPlugin : ISignaturePlugin
{
    public string Id => "fake-otp";

    public string DisplayName => "Fake OTP Plugin";

    public string Description => "Requires an OTP via host prompt (remote-signing flow simulation).";

    public async ValueTask<IRemoteSigner> ConnectAsync(
        IReadOnlyDictionary<string, string?> options,
        PluginPromptHandler? prompt = null,
        CancellationToken cancellationToken = default)
    {
        if (prompt is null)
            throw new InvalidOperationException("OTP required but no host prompt was provided.");

        var otp = await prompt(
            new PluginPromptRequest("One-time code", "Enter the OTP sent to your device", IsSecret: false, Placeholder: "123456"),
            cancellationToken);

        if (string.IsNullOrWhiteSpace(otp))
            throw new InvalidOperationException("OTP required to complete remote login.");

        var key = RSA.Create(2048);
        var req = new CertificateRequest("CN=Fake OTP", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, false));
        var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        return new FakeRemoteSigner(cert, key);
    }
}

public sealed class PluginOtpTests
{
    [Fact]
    public async Task Connect_with_otp_prompt_succeeds()
    {
        var plugin = new FakeOtpPlugin();
        var seen = new List<string>();
        PluginPromptHandler prompt = (request, ct) =>
        {
            seen.Add(request.Title);
            return ValueTask.FromResult<string?>("123456");
        };

        var signer = await plugin.ConnectAsync(new Dictionary<string, string?>(), prompt);
        Assert.NotNull(signer.Certificate);
        Assert.Equal(["One-time code"], seen);
    }

    [Fact]
    public async Task Connect_without_prompt_throws()
    {
        var plugin = new FakeOtpPlugin();
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            plugin.ConnectAsync(new Dictionary<string, string?>()).AsTask());
    }
}
