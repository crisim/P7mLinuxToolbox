// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>A smart card currently present in a PC/SC reader.</summary>
public sealed record DetectedSmartCard(string ReaderName, string Atr);

/// <summary>Detects smart cards through the system PC/SC resource manager.</summary>
/// <remarks>PKCS#11 exposes slots and tokens but not the ATR, so recognition uses PC/SC
/// (winscard.dll on Windows, libpcsclite on Linux). Tests provide a fake implementation.</remarks>
public interface ISmartCardReaderService
{
    Task<IReadOnlyList<DetectedSmartCard>> GetCardsAsync(CancellationToken cancellationToken = default);
}
