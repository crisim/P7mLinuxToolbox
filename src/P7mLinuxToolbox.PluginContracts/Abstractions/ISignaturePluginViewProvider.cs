// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Optional GUI supplied by an external signature plugin (login screen, OTP dialog, account settings).</summary>
/// <remarks>Core stays UI-framework free: the returned object is created by the plugin and cast by the GUI host
/// (e.g., to an Avalonia <c>Control</c>). CLI hosts ignore this interface and use <see cref="PluginPromptHandler"/> instead.</remarks>
public interface ISignaturePluginViewProvider
{
    /// <summary>Matches <see cref="ISignaturePlugin.Id"/> of the plugin supplying the view.</summary>
    string PluginId { get; }

    /// <summary>Creates a fresh configuration/login view instance for the plugin. Called on the UI thread by GUI hosts.</summary>
    object CreateConfigurationView();
}
