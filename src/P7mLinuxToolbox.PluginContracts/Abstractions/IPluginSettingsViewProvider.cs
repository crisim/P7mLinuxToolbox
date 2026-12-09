// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Optional settings view an external plugin contributes to the host configuration page.</summary>
/// <remarks>Unlike <see cref="ISignaturePluginViewProvider"/>, whose view is shown at sign time for
/// credentials and OTP, this view is shown on the host Config page and should contain only
/// non-secret connection settings (endpoint, tenant/domain, certificate id, HSM type).
/// The plugin owns persistence: the host only hosts the object and never reads or stores its values.
/// CLI hosts ignore this interface and keep passing the same settings as <c>--plugin-opt</c>.</remarks>
public interface IPluginSettingsViewProvider
{
    /// <summary>Matches <see cref="ISignaturePlugin.Id"/> of the plugin supplying the view.</summary>
    string PluginId { get; }

    /// <summary>Creates a fresh settings view instance for the plugin. Called on the UI thread by GUI hosts.</summary>
    object CreateSettingsView();
}
