// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>High-level XAdES operations exposed by the toolbox.</summary>
public interface IXadesOperations
{
    /// <summary>Creates an Enveloped, Enveloping, or Detached XAdES signature.</summary>
    ValueTask<XadesSignResult> SignAsync(XadesSignOptions options, CancellationToken cancellationToken = default);

    /// <summary>Validates XAdES signatures (including countersignatures when present).</summary>
    ValueTask<ValidationReport> VerifyAsync(XadesVerifyOptions options, CancellationToken cancellationToken = default);

    /// <summary>Removes enveloped XAdES signatures, returning the unsigned XML document.</summary>
    ValueTask<byte[]> StripSignaturesAsync(byte[] signedXml, CancellationToken cancellationToken = default);

    /// <summary>Adds a XAdES countersignature to an existing signature.</summary>
    ValueTask<byte[]> CounterSignAsync(XadesCounterSignOptions options, CancellationToken cancellationToken = default);
}
