// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography;
using P7mLinuxToolbox.Core.Abstractions;
using SimpleSign.Core.Signing;

namespace P7mLinuxToolbox.Core;

/// <summary>Adapts a host <see cref="IRemoteSigner"/> (plugin/HTTPS) to SimpleSign's <see cref="IExternalSigner"/>.</summary>
internal sealed class RemoteSignerAdapter(IRemoteSigner remote) : IExternalSigner
{
    private readonly IRemoteSigner _remote = remote ?? throw new ArgumentNullException(nameof(remote));

    public async ValueTask<ReadOnlyMemory<byte>> SignAsync(ExternalSigningRequest request, CancellationToken cancellationToken)
    {
        var mapped = new RemoteSignRequest(
            request.DataToSign.ToArray(),
            request.HashAlgorithm,
            request.SignatureAlgorithmOid,
            request.OperationId);
        var signature = await _remote.SignAsync(mapped, cancellationToken).ConfigureAwait(false);
        return new ReadOnlyMemory<byte>(signature);
    }
}
