// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Verifies a token PIN and lists the certificates that can be used for signing.</summary>
public interface IPkcs11CardTester
{
    /// <summary>
    /// Logs in to the selected token (or to every token in the module when <paramref name="slotId"/>
    /// is null) and returns the certificates that have a usable private key.
    /// </summary>
    ValueTask<IReadOnlyList<SigningCertificateInfo>> TestAsync(
        string libraryPath,
        string pin,
        ulong? slotId = null,
        CancellationToken cancellationToken = default);
}

/// <summary>A PKCS#11 card test failure, distinguishing a rejected PIN from other driver errors.</summary>
public sealed class Pkcs11CardTestException : Exception
{
    public Pkcs11CardTestException(string message, bool isPinError, Exception? innerException = null)
        : base(message, innerException)
    {
        IsPinError = isPinError;
    }

    /// <summary>True when the token rejected or locked the PIN.</summary>
    public bool IsPinError { get; }
}
