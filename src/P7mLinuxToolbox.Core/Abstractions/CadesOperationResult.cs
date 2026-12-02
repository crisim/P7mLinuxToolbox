// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

public sealed record CadesSignResult(
    byte[] Signature,
    string ContentType,
    string AchievedLevel = "",
    bool HasSignatureTimestamp = false);

public sealed record ExtractionResult(
    byte[] Content,
    bool WasEnveloped);
