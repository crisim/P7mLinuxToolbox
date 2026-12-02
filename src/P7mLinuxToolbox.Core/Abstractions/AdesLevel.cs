// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Baseline profile requested for a signature.</summary>
public enum AdesLevel
{
    /// <summary>Basic signature, no timestamp (ETSI EN 319 102-1 B-B).</summary>
    BasicB,

    /// <summary>Signature with a timestamp (B-T).</summary>
    TimestampedT,

    /// <summary>Long-term signature with validation data (B-LT).</summary>
    LongTermLt,

    /// <summary>Archive signature with document time-stamp (B-LTA).</summary>
    ArchiveLta
}
