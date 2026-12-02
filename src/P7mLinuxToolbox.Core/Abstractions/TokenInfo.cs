// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

public sealed record CertificateInfo(
    string Subject,
    string Label,
    DateTimeOffset NotBefore,
    DateTimeOffset NotAfter,
    string Thumbprint);

public sealed record TokenInfo(
    ulong SlotId,
    string Label,
    string Manufacturer,
    string Model,
    string SerialNumber,
    IReadOnlyList<CertificateInfo> Certificates);
