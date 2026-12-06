// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Core;

/// <summary>Decrypts a PKCS#12 file with a password and collects the certificates whose key can sign.</summary>
public sealed class PfxCertificateTester : IPfxCertificateTester
{
    public ValueTask<IReadOnlyList<SigningCertificateInfo>> TestAsync(
        string pfxPath,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pfxPath))
            throw new ArgumentException("The PFX file path is required.", nameof(pfxPath));
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("The PFX password is required.", nameof(password));
        if (!File.Exists(pfxPath))
            throw new PfxCertificateTestException("The PFX file was not found.", isPasswordError: false);

        cancellationToken.ThrowIfCancellationRequested();

        X509Certificate2Collection collection;
        try
        {
            collection = X509CertificateLoader.LoadPkcs12CollectionFromFile(
                pfxPath, password, X509KeyStorageFlags.EphemeralKeySet);
        }
        catch (CryptographicException ex)
        {
            throw new PfxCertificateTestException(ex.Message, isPasswordError: true, ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new PfxCertificateTestException(ex.Message, isPasswordError: false, ex);
        }

        try
        {
            var found = new List<SigningCertificateInfo>();
            foreach (var certificate in collection)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!certificate.HasPrivateKey || !SigningCertificateRules.IsSigningCertificate(certificate))
                    continue;

                found.Add(new SigningCertificateInfo(
                    certificate.Subject,
                    certificate.Issuer,
                    certificate.FriendlyName ?? string.Empty,
                    certificate.Thumbprint,
                    new DateTimeOffset(certificate.NotBefore.ToUniversalTime()),
                    new DateTimeOffset(certificate.NotAfter.ToUniversalTime())));
            }

            if (found.Count == 0)
            {
                throw new PfxCertificateTestException(
                    "No signing certificate was found in the PFX file.",
                    isPasswordError: false);
            }

            return ValueTask.FromResult<IReadOnlyList<SigningCertificateInfo>>(found);
        }
        finally
        {
            foreach (var certificate in collection)
                certificate.Dispose();
        }
    }
}
