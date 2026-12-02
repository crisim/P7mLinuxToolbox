// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Packaging mode for XAdES XML signatures.</summary>
public enum XadesPackaging
{
    /// <summary>Signature is embedded inside the signed XML document.</summary>
    Enveloped,

    /// <summary>Signed XML/data is wrapped inside the ds:Object element of the signature.</summary>
    Enveloping,

    /// <summary>Signature is stored separately from the signed payload.</summary>
    Detached
}
