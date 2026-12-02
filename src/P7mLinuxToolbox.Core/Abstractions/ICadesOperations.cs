// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>High-level CAdES/P7M operations exposed by the toolbox.</summary>
public interface ICadesOperations
{
    /// <summary>Creates a detached (.p7s) or enveloped (.p7m) CAdES signature.</summary>
    ValueTask<CadesSignResult> SignAsync(CadesSignOptions options, CancellationToken cancellationToken = default);

    /// <summary>Validates a CAdES signature, including countersignatures when present.</summary>
    ValueTask<ValidationReport> VerifyAsync(CadesVerifyOptions options, CancellationToken cancellationToken = default);

    /// <summary>Extracts the encapsulated document from an enveloped .p7m signature.</summary>
    ValueTask<ExtractionResult> ExtractAsync(byte[] signature, CancellationToken cancellationToken = default);

    /// <summary>Adds a countersignature to an existing signature at the given signer index.</summary>
    ValueTask<byte[]> CounterSignAsync(CadesCounterSignOptions options, CancellationToken cancellationToken = default);
}

/// <summary>Lists slots, tokens and certificates available through a PKCS#11 driver.</summary>
public interface IPkcs11TokenProvider
{
    ValueTask<IReadOnlyList<TokenInfo>> ListAsync(string libraryPath, CancellationToken cancellationToken = default);
}
