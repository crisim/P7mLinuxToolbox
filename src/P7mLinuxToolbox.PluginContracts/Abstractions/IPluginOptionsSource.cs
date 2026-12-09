// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Optional options source exposed by a plugin's configuration view.</summary>
/// <remarks>When the view created by <see cref="ISignaturePluginViewProvider.CreateConfigurationView"/>
/// implements this interface, GUI hosts read the connection options from it at sign time.
/// Secrets stay in the returned dictionary and are never logged.</remarks>
public interface IPluginOptionsSource
{
    /// <summary>Collects the current plugin connection options (endpoint, credential id, tokens).</summary>
    IReadOnlyDictionary<string, string?> GetOptions();
}
