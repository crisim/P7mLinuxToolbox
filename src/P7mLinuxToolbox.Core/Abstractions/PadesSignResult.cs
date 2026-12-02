// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

public sealed record PadesSignResult(
    byte[] SignedPdf,
    string AchievedLevel = "",
    bool HasSignatureTimestamp = false);
