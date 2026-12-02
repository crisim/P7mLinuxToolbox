// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

// Template remote signer. Replace the stub with HTTPS signHash calls to your provider.

using System.Security.Cryptography.X509Certificates;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Plugin.Template;

/// <summary>Template <see cref="IRemoteSigner"/>: receives hashes from the host, returns raw signatures.</summary>
public sealed class TemplateRemoteSigner : IRemoteSigner
{
    private readonly string? _baseUrl;
    private readonly string? _credentialId;

    public TemplateRemoteSigner(X509Certificate2 certificate, string? baseUrl, string? credentialId)
    {
        Certificate = certificate;
        Chain = [certificate];
        _baseUrl = baseUrl;
        _credentialId = credentialId;
    }

    public X509Certificate2 Certificate { get; }

    public IReadOnlyList<X509Certificate2> Chain { get; }

    public ValueTask<byte[]> SignAsync(RemoteSignRequest request, CancellationToken cancellationToken = default)
    {
        // TODO: POST the hash to your provider (e.g., Aruba CSC signatures/signHash with the SAD),
        // e.g. POST {baseUrl}/csc/v1/signatures/signHash { credentialId, hash, hashAlgo, signAlgo }.
        // Return the raw signature bytes from the response.
        _ = _baseUrl;
        _ = _credentialId;
        _ = request;
        _ = cancellationToken;
        throw new NotImplementedException("Implement the provider HTTPS signHash call here.");
    }
}
