// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

// Template for an external signature plugin (e.g., ArubaSign via HTTPS).
// Copy this folder to a NEW repository, rename the classes/ids, and implement
// the HTTPS calls to your provider. Nothing provider-specific lives in the host.

using System.Security.Cryptography.X509Certificates;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Plugin.Template;

/// <summary>Template plugin entry point. Discovered by <c>PluginLoader</c> via the parameterless constructor.</summary>
/// <remarks>
/// Declares <see cref="PluginAuthKind.Custom"/> and ships its own sign-time login view (see
/// <c>TemplateLoginView*</c>, a copy of the host standard auth form you can restyle freely).
/// If you delete the custom view, declare
/// <see cref="PluginAuthKind.UsernamePasswordOtp"/> (or <see cref="PluginAuthKind.UsernamePassword"/>)
/// instead and the host shows its own standard control. Non-secret connection settings
/// (endpoint, tenant/domain, certificate id) live on the host Config page via
/// <see cref="IPluginSettingsViewProvider"/>; <c>TemplateSettingsView*</c> is a one-field sample.
/// </remarks>
public sealed class TemplateSignaturePlugin : ISignaturePlugin, IPluginAuthRequirements, ISignaturePluginViewProvider, IPluginSettingsViewProvider
{
    public string Id => "template-remote";

    public string DisplayName => "Template Remote Plugin";

    public string Description => "Template HTTPS remote signer (replace with your provider, e.g., ArubaSign).";

    public PluginAuthKind AuthKind => PluginAuthKind.Custom;

    public string PluginId => Id;

    public object CreateConfigurationView() => new TemplateLoginView
    {
        DataContext = new TemplateLoginViewModel()
    };

    /// <summary>Non-secret settings shown on the host Config page (one-field sample).</summary>
    public object CreateSettingsView() => new TemplateSettingsView
    {
        DataContext = new TemplateSettingsViewModel()
    };

    public async ValueTask<IRemoteSigner> ConnectAsync(
        IReadOnlyDictionary<string, string?> options,
        PluginPromptHandler? prompt = null,
        CancellationToken cancellationToken = default)
    {
        // 1. Read static options (endpoint, credential id) plus the standard auth values
        //    collected by the host GUI (or passed via CLI --plugin-opt username=... password=... otp=...).
        //    Never log secrets.
        options.TryGetValue("base-url", out var baseUrl);
        options.TryGetValue("credential-id", out var credentialId);
        options.TryGetValue("username", out var username);
        options.TryGetValue("password", out var password);
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new ArgumentException("Missing required plugin option 'base-url'.", nameof(options));

        // 2. Interactive login/OTP (Aruba-style): prefer the collected OTP, fall back to asking
        //    the host, which prompts via CLI/GUI. Keep the SAD/session token inside the signer.
        string? otp = null;
        options.TryGetValue("otp", out otp);
        if (string.IsNullOrWhiteSpace(otp) && prompt is not null)
        {
            otp = await prompt(
                new PluginPromptRequest(
                    "One-time code",
                    "Enter the OTP sent to your device",
                    IsSecret: false,
                    Placeholder: "123456"),
                cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(otp))
            throw new InvalidOperationException("OTP is required to complete remote login.");
        _ = username;
        _ = password;

        // 3. TODO: call your provider here (e.g., Aruba CSC: credentials/authorize),
        //    fetch the signing certificate + chain, and keep the session for SignAsync.
        //    The stub below generates a throwaway local key so the template compiles
        //    and the host tests pass. Replace it with the downloaded certificate.
        var certificate = DownloadCertificateStub(baseUrl, credentialId);
        return new TemplateRemoteSigner(certificate, baseUrl, credentialId);
    }

    private static X509Certificate2 DownloadCertificateStub(string? baseUrl, string? credentialId)
    {
        _ = baseUrl;
        _ = credentialId;
        using var rsa = System.Security.Cryptography.RSA.Create(2048);
        var req = new CertificateRequest(
            "CN=Template Remote (replace me)",
            rsa,
            System.Security.Cryptography.HashAlgorithmName.SHA256,
            System.Security.Cryptography.RSASignaturePadding.Pkcs1);
        return req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }
}
