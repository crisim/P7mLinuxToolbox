// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using PCSC;
using PCSC.Exceptions;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>Reads smart-card ATRs from connected PC/SC readers.</summary>
public sealed class PcscSmartCardReaderService : ISmartCardReaderService
{
    public Task<IReadOnlyList<DetectedSmartCard>> GetCardsAsync(CancellationToken cancellationToken = default)
        => Task.Run<IReadOnlyList<DetectedSmartCard>>(() =>
        {
            var cards = new List<DetectedSmartCard>();
            using var context = ContextFactory.Instance.Establish(SCardScope.System);

            foreach (var readerName in context.GetReaders())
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

            return cards;
        }, cancellationToken);
}
