// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Which credentials the host should collect for a plugin before connecting.</summary>
public enum PluginAuthKind
{
    /// <summary>The plugin brings its own UI via <see cref="ISignaturePluginViewProvider"/> (or needs no input).</summary>
    Custom,
    /// <summary>Host shows the standard username/password control.</summary>
    UsernamePassword,
    /// <summary>Host shows the standard username/password/OTP control (remote-signing style).</summary>
    UsernamePasswordOtp
}

/// <summary>Optional plugin declaration of the standard auth control the host should show.</summary>
/// <remarks>When a plugin implements neither this interface nor <see cref="ISignaturePluginViewProvider"/>,
/// hosts fall back to the standard username/password control. Collected values are passed to
/// <see cref="ISignaturePlugin.ConnectAsync"/> as the "username", "password", and "otp" options.</remarks>
public interface IPluginAuthRequirements
{
    /// <summary>The standard auth control the host should show for this plugin.</summary>
    PluginAuthKind AuthKind { get; }
}
