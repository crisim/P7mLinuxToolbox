// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core;

/// <summary>Documents the offline validation policy applied by all verify operations.</summary>
/// <remarks>No revocation checking (OCSP/CRL) is performed; only basic signatures are validated.</remarks>
public static class ValidationPolicy
{
    public const string Name = "basic-signatures; revocation=off";
}
