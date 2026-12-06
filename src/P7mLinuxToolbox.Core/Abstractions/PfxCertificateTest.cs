// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Opens a PKCS#12 file and lists the certificates that can be used for signing.</summary>
public interface IPfxCertificateTester
{
    /// <summary>Decrypts the file with <paramref name="password"/> and returns its signing certificates.</summary>
    ValueTask<IReadOnlyList<SigningCertificateInfo>> TestAsync(
        string pfxPath,
        string password,
        CancellationToken cancellationToken = default);
}

/// <summary>A PFX test failure, distinguishing a wrong password from other file errors.</summary>
public sealed class PfxCertificateTestException : Exception
{
    public PfxCertificateTestException(string message, bool isPasswordError, Exception? innerException = null)
        : base(message, innerException)
    {
        IsPasswordError = isPasswordError;
    }

    /// <summary>True when the file could not be decrypted with the supplied password.</summary>
    public bool IsPasswordError { get; }
}
