// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>A smart card currently present in a PC/SC reader, or a software PKCS#11 token.</summary>
/// <remarks>Software tokens (SoftHSM and similar) have no reader or ATR; <see cref="Atr"/> is then a
/// stable synthetic identifier and <see cref="ModulePath"/> points at the PKCS#11 module to load.</remarks>
public sealed record DetectedSmartCard(
    string ReaderName,
    string Atr,
    bool IsSoftwareToken = false,
    string? ModulePath = null);

/// <summary>Outcome of a PC/SC availability check. <see cref="Ready"/> means the library and service work.</summary>
public enum SmartCardSupportState
{
    Ready,
    LibraryMissing,
    ServiceUnavailable,
    Unsupported,
    Failed
}

/// <summary>Cards found by a scan plus the PC/SC environment state that produced them.</summary>
/// <remarks><see cref="ReaderCount"/> distinguishes "service ready but no reader attached" from
/// "readers attached but no card inserted".</remarks>
public sealed record SmartCardScanResult(
    SmartCardSupportState State,
    IReadOnlyList<DetectedSmartCard> Cards,
    int ReaderCount,
    string? Error = null)
{
    public static SmartCardScanResult Ready(IReadOnlyList<DetectedSmartCard> cards, int readerCount) =>
        new(SmartCardSupportState.Ready, cards, readerCount);

    public static SmartCardScanResult LibraryMissing() =>
        new(SmartCardSupportState.LibraryMissing, [], 0);

    public static SmartCardScanResult ServiceUnavailable(string? error = null) =>
        new(SmartCardSupportState.ServiceUnavailable, [], 0, error);

    public static SmartCardScanResult Unsupported() =>
        new(SmartCardSupportState.Unsupported, [], 0);

    public static SmartCardScanResult Failed(string error) =>
        new(SmartCardSupportState.Failed, [], 0, error);
}

/// <summary>Detects smart cards through the system PC/SC resource manager.</summary>
/// <remarks>PKCS#11 exposes slots and tokens but not the ATR, so recognition uses PC/SC
/// (winscard.dll on Windows, libpcsclite on Linux). Tests provide a fake implementation.</remarks>
public interface ISmartCardReaderService
{
    Task<SmartCardScanResult> GetCardsAsync(CancellationToken cancellationToken = default);
}
