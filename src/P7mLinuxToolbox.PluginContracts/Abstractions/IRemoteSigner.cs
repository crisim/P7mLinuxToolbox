// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>External signer implemented outside this repository (plugin or remote HTTPS service).</summary>
/// <remarks>Implementations never expose private key material: <see cref="SignAsync"/> receives the hash/data to sign and returns raw signature bytes.</remarks>
public interface IRemoteSigner
{
    /// <summary>Signing certificate (public part) associated with the remote credential.</summary>
    X509Certificate2 Certificate { get; }

    /// <summary>Optional chain offered by the remote credential (may be empty).</summary>
    IReadOnlyList<X509Certificate2> Chain { get; }

    /// <summary>Signs the provided data remotely and returns the raw signature bytes.</summary>
    ValueTask<byte[]> SignAsync(RemoteSignRequest request, CancellationToken cancellationToken = default);
}
