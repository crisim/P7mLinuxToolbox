// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

public enum ValidationIndication
{
    TotalPassed,
    TotalFailed,
    Indeterminate
}

public sealed record SignerValidationResult(
    int Index,
    string SignerSubject,
    bool IsSignatureValid,
    bool IsChainTrusted,
    ValidationIndication Indication,
    string? SubIndication,
    DateTimeOffset? SigningTime,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<SignerValidationResult> CounterSignatures);

public sealed record ValidationReport(
    IReadOnlyList<SignerValidationResult> Signers,
    string? PolicyName = null);
