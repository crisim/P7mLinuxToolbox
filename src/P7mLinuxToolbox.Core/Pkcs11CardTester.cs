// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core.Abstractions;
using SimpleSign.Signers.Pkcs11;

namespace P7mLinuxToolbox.Core;

/// <summary>Logs in with a PIN and collects the certificates whose private key can sign.</summary>
public sealed class Pkcs11CardTester : IPkcs11CardTester
{
    public ValueTask<IReadOnlyList<SigningCertificateInfo>> TestAsync(
        string libraryPath,
        string pin,
        ulong? slotId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(libraryPath))
            throw new ArgumentException("The PKCS#11 library path is required.", nameof(libraryPath));
        if (string.IsNullOrEmpty(pin))
            throw new ArgumentException("The token PIN is required.", nameof(pin));

        var tokens = Pkcs11Signer.ListTokens(libraryPath);
        var selected = slotId is { } id
            ? tokens.Where(token => token.SlotId == id).ToArray()
            : tokens.ToArray();

        if (selected.Length == 0)
            throw new Pkcs11CardTestException("No PKCS#11 token matches the selected card.", isPinError: false);

        var found = new List<SigningCertificateInfo>();
        var errors = new List<string>();

        foreach (var token in selected)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var candidates = token.Certificates
                    .Where(certificate => SigningCertificateRules.IsSigningCertificate(certificate.Certificate))
                    .ToArray();

                if (candidates.Length == 0)
                {
                    // Some drivers hide certificates until login; let the signer pick the only key.
                    TryOpen(libraryPath, pin, token.SlotId, certificateThumbprint: null, label: null, found, errors);
                    continue;
                }

                foreach (var candidate in candidates)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var thumbprint = candidate.Certificate.Thumbprint;
                    if (found.Any(item => string.Equals(item.Thumbprint, thumbprint, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    TryOpen(libraryPath, pin, token.SlotId, thumbprint, candidate.Label, found, errors);
                }
            }
            finally
            {
                // ListTokens hands the certificates to the caller.
                foreach (var certificate in token.Certificates)
                    certificate.Certificate.Dispose();
            }
        }

        if (found.Count == 0)
        {
            throw new Pkcs11CardTestException(
                errors.FirstOrDefault() ?? "No signing certificate was found on the token.",
                isPinError: false);
        }

        return ValueTask.FromResult<IReadOnlyList<SigningCertificateInfo>>(found);
    }

    private static void TryOpen(
        string libraryPath,
        string pin,
        ulong slotId,
        string? certificateThumbprint,
        string? label,
        List<SigningCertificateInfo> found,
        List<string> errors)
    {
        try
        {
            using var signer = Pkcs11Signer.Open(new Pkcs11SignerOptions
            {
                LibraryPath = libraryPath,
                Pin = pin,
                SlotId = slotId,
                CertificateThumbprint = certificateThumbprint
            });

            var certificate = signer.Certificate;
            found.Add(new SigningCertificateInfo(
                certificate.Subject,
                certificate.Issuer,
                label ?? string.Empty,
                certificate.Thumbprint,
                new DateTimeOffset(certificate.NotBefore.ToUniversalTime()),
                new DateTimeOffset(certificate.NotAfter.ToUniversalTime()),
                signer.TokenLabel ?? string.Empty,
                signer.TokenSerialNumber ?? string.Empty));
        }
        catch (Pkcs11Exception ex) when (ex.IsPinIncorrect || ex.IsPinLocked)
        {
            // Stop immediately: retrying certificates would consume further PIN attempts.
            throw new Pkcs11CardTestException(ex.Message, isPinError: true, ex);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            errors.Add(ex.Message);
        }
    }
}
