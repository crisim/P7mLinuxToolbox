// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Entry point implemented by external signature plugins (for example, an HTTPS remote signer).</summary>
/// <remarks>Plugins live in separate repositories/packages. This assembly only defines the host contract and discovery.
/// Use <paramref name="prompt"/> for interactive login/OTP (remote-signing style): CLI reads from console, GUI shows a dialog or the plugin's own view.</remarks>
public interface ISignaturePlugin
{
    /// <summary>Stable plugin identifier, e.g., "remote-sign". Used by CLI/GUI to select the plugin.</summary>
    string Id { get; }

    /// <summary>Human-readable plugin name shown in CLI/GUI.</summary>
    string DisplayName { get; }

    /// <summary>Short description of the plugin (provider, protocol).</summary>
    string Description { get; }

    /// <summary>Creates a connected remote signer from string options (endpoint, credential id, tokens). Secrets stay in options and are never logged.</summary>
    ValueTask<IRemoteSigner> ConnectAsync(
        IReadOnlyDictionary<string, string?> options,
        PluginPromptHandler? prompt = null,
        CancellationToken cancellationToken = default);
}
