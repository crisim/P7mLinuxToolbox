// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>
/// Identifies a private key hosted in a PKCS#11 device. The PIN is held only for the lifetime of
/// an operation and must never be written to logs or diagnostics.
/// </summary>
/// <param name="LibraryPath">Path of the vendor PKCS#11 driver (e.g. /usr/lib/opensc-pkcs11.so).</param>
/// <param name="Pin">User PIN for the token.</param>
/// <param name="CertificateLabel">Optional label used to select the certificate on the token.</param>
/// <param name="SlotId">Optional slot id; when null the first available token is used.</param>
/// <param name="KeyId">Optional private key CKA_ID bytes as hex; useful when multiple keys share a label.</param>
public sealed record Pkcs11SignerSpec(
    string LibraryPath,
    string Pin,
    string? CertificateLabel = null,
    ulong? SlotId = null,
    string? KeyId = null)
{
    public string LibraryPath { get; } = !string.IsNullOrWhiteSpace(LibraryPath)
        ? LibraryPath
        : throw new ArgumentException("The PKCS#11 library path is required.", nameof(LibraryPath));

    public string Pin { get; } = !string.IsNullOrWhiteSpace(Pin)
        ? Pin
        : throw new ArgumentException("The token PIN is required.", nameof(Pin));
}
