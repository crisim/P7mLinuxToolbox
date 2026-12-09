// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace P7mLinuxToolbox.Core.Localization;

/// <summary>Per-plugin runtime localization: flat JSON dictionaries from the plugin's own
/// <c>locale/</c> subfolder, following the same strategy as the host strings.</summary>
/// <remarks>
/// The plugin creator chooses the supported set — one language or more, but at least one
/// (the constructor throws otherwise); the first entry is the default fallback. Lookup order
/// for a key: active-language file, default-language file, then the key name itself.
/// Instances refresh themselves when a GUI host broadcasts <see cref="BroadcastLanguage"/>,
/// so views bound to the indexer update on language switch without restart. The initial
/// language comes from the current UI culture, so plugins also work in hosts that never
/// broadcast (and in the CLI, where the language never changes).
/// </remarks>
public sealed class PluginLocalizer : INotifyPropertyChanged
{
    private static readonly object BroadcastSync = new();
    private static readonly List<WeakReference<PluginLocalizer>> Live = [];

    private readonly object _sync = new();
    private readonly string _directory;
    private readonly List<string> _supported;
    private readonly Dictionary<string, IReadOnlyDictionary<string, string>> _cache = new(StringComparer.OrdinalIgnoreCase);
    private string _active;

    /// <param name="pluginDirectory">Folder holding the plugin's <c>locale/</c> subfolder
    /// (usually the folder containing the plugin DLL).</param>
    /// <param name="supportedLanguages">Two-letter codes the plugin ships (e.g. <c>["en", "it"]</c>).
    /// At least one; the first entry is the default fallback.</param>
    public PluginLocalizer(string pluginDirectory, IReadOnlyList<string> supportedLanguages)
    {
        if (string.IsNullOrWhiteSpace(pluginDirectory))
            throw new ArgumentException("A plugin directory is required.", nameof(pluginDirectory));
        if (supportedLanguages is null || supportedLanguages.Count == 0)
            throw new ArgumentException("A plugin must support at least one language.", nameof(supportedLanguages));

        _directory = pluginDirectory;
        _supported = supportedLanguages
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => l.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();
        if (_supported.Count == 0)
            throw new ArgumentException("A plugin must support at least one language.", nameof(supportedLanguages));

        _active = Resolve(ActiveHostLanguage());
        lock (BroadcastSync)
        {
            Prune();
            Live.Add(new WeakReference<PluginLocalizer>(this));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Languages this localizer can serve; the first entry is the default fallback.</summary>
    public IReadOnlyList<string> SupportedLanguages => _supported;

    /// <summary>Currently resolved two-letter language code.</summary>
    public string ActiveLanguage
    {
        get
        {
            lock (_sync)
                return _active;
        }
    }

    /// <summary>Localized template for <paramref name="key"/>.</summary>
    public string this[string key]
    {
        get
        {
            if (string.IsNullOrEmpty(key))
                return string.Empty;
            lock (_sync)
            {
                if (ForLanguage(_active).TryGetValue(key, out var value))
                    return value;
                if (!_supported[0].Equals(_active, StringComparison.OrdinalIgnoreCase)
                    && ForLanguage(_supported[0]).TryGetValue(key, out var fallback))
                    return fallback;
                return key;
            }
        }
    }

    /// <summary>Formats <paramref name="key"/> with <paramref name="args"/> in the current UI culture.</summary>
    public string Format(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentUICulture, this[key], args);

    /// <summary>Switches to <paramref name="language"/> (resolved against the supported set) and
    /// notifies bound views. Called automatically on <see cref="BroadcastLanguage"/>.</summary>
    public void SetLanguage(string? language)
    {
        var resolved = Resolve(language);
        lock (_sync)
        {
            if (string.Equals(_active, resolved, StringComparison.OrdinalIgnoreCase))
                return;
            _active = resolved;
        }
        // "Item[]" refreshes indexer bindings; empty name is a fallback for bindings that
        // don't subscribe to the indexer name specifically.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActiveLanguage)));
    }

    /// <summary>Notifies every live localizer that the host UI language changed to
    /// <paramref name="language"/>. GUI hosts call this on language switch.</summary>
    public static void BroadcastLanguage(string? language)
    {
        List<PluginLocalizer> targets;
        lock (BroadcastSync)
        {
            Prune();
            targets = Live.Select(r => r.TryGetTarget(out var t) ? t : null)
                .Where(t => t is not null)
                .ToList()!;
        }
        foreach (var target in targets)
            target.SetLanguage(language);
    }

    /// <summary>Folder holding <c>locale/</c> for the plugin defined in <paramref name="assembly"/>
    /// (normally the folder containing the plugin DLL).</summary>
    public static string PluginDirectory(Assembly assembly)
    {
        var location = assembly?.Location;
        if (!string.IsNullOrEmpty(location))
        {
            var dir = Path.GetDirectoryName(location);
            if (!string.IsNullOrEmpty(dir))
                return dir;
        }
        return AppContext.BaseDirectory;
    }

    private static void Prune()
    {
        for (var i = Live.Count - 1; i >= 0; i--)
        {
            if (!Live[i].TryGetTarget(out _))
                Live.RemoveAt(i);
        }
    }

    private string Resolve(string? language)
    {
        var code = (language ?? string.Empty).Trim().ToLowerInvariant();
        if (_supported.Contains(code))
            return code;
        if (code.Length > 2 && _supported.Contains(code[..2]))
            return code[..2];
        return _supported[0];
    }

    private static string ActiveHostLanguage()
    {
        try
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        }
        catch (CultureNotFoundException)
        {
            return "en";
        }
    }

    private IReadOnlyDictionary<string, string> ForLanguage(string language)
    {
        if (_cache.TryGetValue(language, out var cached))
            return cached;
        var loaded = LoadFromDisk(language);
        _cache[language] = loaded;
        return loaded;
    }

    private IReadOnlyDictionary<string, string> LoadFromDisk(string language)
    {
        try
        {
            var path = Path.Combine(_directory, "locale", $"{language}.json");
            if (!File.Exists(path))
                return new Dictionary<string, string>(StringComparer.Ordinal);
            using var stream = File.OpenRead(path);
            var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
            return new Dictionary<string, string>(parsed ?? [], StringComparer.Ordinal);
        }
        catch
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }
}
