// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>An initialized PKCS#11 token found in a software module (for example SoftHSM).</summary>
/// <remarks>Unlike a smart card, a software token has no PC/SC reader or ATR. The scanner derives
/// a stable synthetic identifier so the existing ATR-to-driver catalog can remember it.</remarks>
public sealed record DetectedSoftwareToken(
    string ModulePath,
    ulong SlotId,
    string Label,
    string Manufacturer,
    string Model,
    string SerialNumber);

/// <summary>Tokens found by probing PKCS#11 modules, plus an optional error for an explicitly configured module.</summary>
public sealed record SoftwareTokenScanResult(
    IReadOnlyList<DetectedSoftwareToken> Tokens,
    string? Error = null);

/// <summary>Finds initialized PKCS#11 tokens in software modules such as SoftHSM.</summary>
/// <remarks>Scanning never logs in, so it works without a token PIN; only token metadata is read.</remarks>
public interface IPkcs11TokenScanner
{
    Task<SoftwareTokenScanResult> ScanAsync(string? preferredModule, CancellationToken cancellationToken = default);
}
