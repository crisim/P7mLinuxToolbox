// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>CMS content packaging for a CAdES signature.</summary>
public enum CadesContentType
{
    /// <summary>Detached signature (.p7s): content is stored outside the CMS.</summary>
    Detached,

    /// <summary>Enveloped signature (.p7m): content is embedded in the CMS.</summary>
    Enveloped
}
