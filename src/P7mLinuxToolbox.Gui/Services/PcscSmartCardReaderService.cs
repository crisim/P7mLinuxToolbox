// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using PCSC;
using PCSC.Exceptions;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>Reads smart-card ATRs from connected PC/SC readers.</summary>
public sealed class PcscSmartCardReaderService : ISmartCardReaderService
{
    public Task<SmartCardScanResult> GetCardsAsync(CancellationToken cancellationToken = default)
        => Task.Run(() => Scan(cancellationToken), cancellationToken);

    private static SmartCardScanResult Scan(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsWindows())
            return SmartCardScanResult.Unsupported();

        try
        {
            using var context = ContextFactory.Instance.Establish(SCardScope.System);
            var readers = context.GetReaders();
            var cards = new List<DetectedSmartCard>(readers.Length);

            foreach (var readerName in readers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    using var reader = context.ConnectReader(
                        readerName,
                        SCardShareMode.Shared,
                        SCardProtocol.Any);
                    var atr = reader.GetAttrib(SCardAttribute.AtrString);
                    if (atr.Length == 0)
                        continue;

                    cards.Add(new DetectedSmartCard(
                        readerName,
                        SmartCardProfile.NormalizeAtr(Convert.ToHexString(atr))));
                }
                catch (PCSCException)
                {
                    // Reader without a card, card held exclusively, or a removed card:
                    // skip it and keep scanning the remaining readers.
                }
            }

            return SmartCardScanResult.Ready(cards, readers.Length);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (PCSCException ex) when (ex.SCardError is SCardError.NoService or SCardError.ServiceStopped)
        {
            // Installed but not running: pcscd on Linux, the Smart Card service on Windows.
            return SmartCardScanResult.ServiceUnavailable(ex.Message);
        }
        catch (PCSCException ex) when (ex.SCardError == SCardError.NoReadersAvailable)
        {
            return SmartCardScanResult.Ready([], 0);
        }
        catch (TypeInitializationException ex) when (ex.InnerException is DllNotFoundException)
        {
            return SmartCardScanResult.LibraryMissing();
        }
        catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            return SmartCardScanResult.LibraryMissing();
        }
        catch (PCSCException ex)
        {
            return SmartCardScanResult.Failed(ex.Message);
        }
    }
}
