// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Interactive input requested by a signature plugin (username, password, OTP for Aruba-style remote signing).</summary>
/// <remarks>Hosts implement the prompt: CLI reads from console, GUI shows a dialog or the plugin's own view. Secrets are never logged.</remarks>
public sealed record PluginPromptRequest(
    string Title,
    string Message,
    bool IsSecret = false,
    string? Placeholder = null);

/// <summary>Host-provided callback that collects one interactive input from the user. Returns null when cancelled.</summary>
public delegate ValueTask<string?> PluginPromptHandler(PluginPromptRequest request, CancellationToken cancellationToken);
