// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Optional plugin localization: the plugin declares which UI languages it ships strings for.</summary>
/// <remarks>Implement this on the plugin class and ship one flat JSON dictionary per language in
/// <c>locale/&lt;code&gt;.json</c> next to the plugin DLL (see <see cref="P7mLinuxToolbox.Core.Localization.PluginLocalizer"/>).
/// The plugin creator chooses the set — one language or more, but at least one; the first entry is
/// the default fallback. GUI hosts broadcast language changes, so views bound through
/// <see cref="P7mLinuxToolbox.Core.Localization.PluginLocalizer"/> refresh without restart. CLI hosts ignore this.
/// Plugins that predate this interface keep working unlocalized.</remarks>
public interface IPluginLocalization
{
    /// <summary>Two-letter language codes the plugin ships strings for (e.g. <c>["en"]</c> or
    /// <c>["en", "it"]</c>). Must contain at least one entry.</summary>
    IReadOnlyList<string> SupportedLanguages { get; }
}
