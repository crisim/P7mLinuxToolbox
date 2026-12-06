// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Core;

/// <summary>Shared filters for certificates that the app is willing to use for signing.</summary>
internal static class SigningCertificateRules
{
    /// <summary>Leaf certificates with a signing key usage or no key-usage restriction at all.</summary>
    public static bool IsSigningCertificate(X509Certificate2 certificate)
    {
        var basicConstraints = certificate.Extensions.OfType<X509BasicConstraintsExtension>().FirstOrDefault();
        if (basicConstraints?.CertificateAuthority == true)
            return false;

        var keyUsage = certificate.Extensions.OfType<X509KeyUsageExtension>().FirstOrDefault();
        if (keyUsage is not null
            && !keyUsage.KeyUsages.HasFlag(X509KeyUsageFlags.DigitalSignature)
            && !keyUsage.KeyUsages.HasFlag(X509KeyUsageFlags.NonRepudiation))
        {
            return false;
        }

        return true;
    }
}
