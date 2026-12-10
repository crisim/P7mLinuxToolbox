// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>External RFC 3161 timestamp transport implemented outside this repository (plugin/service).</summary>
public interface ITimestamper
{
    /// <summary>Submits an RFC 3161 TimeStampReq (DER) and returns the raw TimeStampResp (DER) bytes.</summary>
    ValueTask<byte[]> TimestampAsync(byte[] timestampQuery, CancellationToken cancellationToken = default);
}
