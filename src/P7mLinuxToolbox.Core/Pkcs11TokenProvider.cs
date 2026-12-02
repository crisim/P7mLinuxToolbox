// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;
using P7mLinuxToolbox.Core.Abstractions;
using SimpleSign.Signers.Pkcs11;

namespace P7mLinuxToolbox.Core;

/// <summary>Enumerates certificates available on PKCS#11 slots/tokens through the SimpleSign provider.</summary>
public sealed class Pkcs11TokenProvider : IPkcs11TokenProvider
{
    public ValueTask<IReadOnlyList<TokenInfo>> ListAsync(string libraryPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(libraryPath))
            throw new ArgumentException("The PKCS#11 library path is required.", nameof(libraryPath));

        var tokens = Pkcs11Signer.ListTokens(libraryPath);
        var result = new List<TokenInfo>(tokens.Count);

        foreach (var token in tokens)
        {
            cancellationToken.ThrowIfCancellationRequested();
            result.Add(new TokenInfo(
                token.SlotId,
                token.Label ?? string.Empty,
                token.Manufacturer ?? string.Empty,
                token.Model ?? string.Empty,
                token.SerialNumber ?? string.Empty,
                token.Certificates.Select(Describe).ToArray()));
        }

        return ValueTask.FromResult<IReadOnlyList<TokenInfo>>(result);
    }

    private static CertificateInfo Describe(Pkcs11CertificateInfo certificate) =>
        new(
            certificate.Certificate.Subject,
            certificate.Label ?? string.Empty,
            new DateTimeOffset(certificate.Certificate.NotBefore.ToUniversalTime()),
            new DateTimeOffset(certificate.Certificate.NotAfter.ToUniversalTime()),
            certificate.Certificate.Thumbprint);
}
