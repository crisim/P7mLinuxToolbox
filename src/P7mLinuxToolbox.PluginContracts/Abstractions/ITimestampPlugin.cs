// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Entry point implemented by external timestamp (RFC 3161) plugins.</summary>
/// <remarks>Plugins may wrap remote TSA services that require credentials or custom transport.
/// Use <paramref name="prompt"/> for interactive secrets/OTP when the host supports it.</remarks>
public interface ITimestampPlugin
{
    /// <summary>Stable plugin identifier, e.g. "aruba-tsa".</summary>
    string Id { get; }

    /// <summary>Human-readable plugin name shown in CLI/GUI.</summary>
    string DisplayName { get; }

    /// <summary>Short description of the plugin (provider, protocol).</summary>
    string Description { get; }

    /// <summary>Creates a connected timestamper from string options. Secrets stay in options and are never logged.</summary>
    ValueTask<ITimestamper> ConnectAsync(
        IReadOnlyDictionary<string, string?> options,
        PluginPromptHandler? prompt = null,
        CancellationToken cancellationToken = default);
}
