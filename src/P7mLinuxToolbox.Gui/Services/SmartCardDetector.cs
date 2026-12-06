// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>Raw outcome of one PC/SC and software-token scan.</summary>
/// <remarks><see cref="Pcsc"/> is null when no PC/SC reader service is available. <see cref="Tokens"/>
/// is empty when no PKCS#11 scanner is available; <see cref="TokenError"/> is set when the scanner
/// failed for the configured module.</remarks>
public sealed record SmartCardDetection(
    SmartCardScanResult? Pcsc,
    IReadOnlyList<DetectedSoftwareToken> Tokens,
    string? TokenError);

/// <summary>Runs PC/SC and software-token discovery while keeping failures in the result instead of throwing.</summary>
public static class SmartCardDetector
{
    public static async Task<SmartCardDetection> DetectAsync(
        ISmartCardReaderService? reader,
        IPkcs11TokenScanner? scanner,
        string? preferredModule,
        CancellationToken cancellationToken = default)
    {
        SmartCardScanResult? pcsc = null;
        if (reader is not null)
        {
            try
            {
                pcsc = await reader.GetCardsAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                pcsc = SmartCardScanResult.Failed(ex.Message);
            }
        }

        IReadOnlyList<DetectedSoftwareToken> tokens = [];
        string? tokenError = null;
        if (scanner is not null)
        {
            try
            {
                var scanned = await scanner.ScanAsync(preferredModule, cancellationToken).ConfigureAwait(false);
                tokens = scanned.Tokens;
                tokenError = scanned.Error;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                tokenError = ex.Message;
            }
        }

        return new SmartCardDetection(pcsc, tokens, tokenError);
    }

    /// <summary>Flattens PC/SC cards and software tokens into the common card shape used for ATR matching.</summary>
    public static IReadOnlyList<DetectedSmartCard> ToCards(SmartCardDetection detection)
    {
        ArgumentNullException.ThrowIfNull(detection);
        var cards = new List<DetectedSmartCard>();
        if (detection.Pcsc is not null)
            cards.AddRange(detection.Pcsc.Cards);
        foreach (var token in detection.Tokens)
        {
            cards.Add(new DetectedSmartCard(
                SoftwareTokenIdentity.DisplayName(token),
                SoftwareTokenIdentity.SyntheticAtr(token),
                IsSoftwareToken: true,
                ModulePath: token.ModulePath));
        }
        return cards;
    }
}
