// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using System.Text.Json;

namespace P7mLinuxToolbox.Core.Localization;

/// <summary>Runtime localization overrides: flat JSON dictionaries loaded from a <c>locale/</c>
/// subfolder next to the application binary, layered over the compiled <c>.resx</c> strings.</summary>
/// <remarks>
/// English and Italian stay compiled in <c>.resx</c>. Translators add further languages (or
/// hot-fix a string) by dropping <c>locale/&lt;language&gt;.json</c> (two-letter code, e.g.
/// <c>fr.json</c>) beside the deployed binary and restarting the app — no recompilation.
/// A missing or unreadable file behaves as an empty overlay, so the app always starts.
/// </remarks>
public static class LocalizationStore
{
    public const string DefaultLanguage = "en";

    private static readonly object Sync = new();
    private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static string? _overrideDirectory;

    /// <summary>Directory holding <c>&lt;language&gt;.json</c>. Defaults to <c>locale/</c> next to the binary.</summary>
    public static string Directory
    {
        get
        {
            if (_overrideDirectory is not null)
                return _overrideDirectory;
            try
            {
                return Path.Combine(AppContext.BaseDirectory, "locale");
            }
            catch
            {
                return "locale";
            }
        }
    }

    /// <summary>Pins a custom locale directory. Tests use this to point at fixture files.</summary>
    public static void OverrideDirectory(string? directory)
    {
        lock (Sync)
        {
            _overrideDirectory = directory;
            Cache.Clear();
        }
    }

    /// <summary>Two-letter language code for the current UI culture, e.g. <c>it</c>.</summary>
    public static string ActiveLanguage
    {
        get
        {
            try
            {
                return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            }
            catch (CultureNotFoundException)
            {
                return DefaultLanguage;
            }
        }
    }

    /// <summary>Override value for <paramref name="key"/> in the active language, or null.</summary>
    /// <remarks>Null means "not overridden": the caller falls back to the compiled strings.</remarks>
    public static string? GetOverride(string key)
    {
        if (string.IsNullOrEmpty(key))
            return null;
        return ForLanguage(ActiveLanguage).TryGetValue(key, out var value) ? value : null;
    }

    private static IReadOnlyDictionary<string, string> ForLanguage(string language)
    {
        lock (Sync)
        {
            if (Cache.TryGetValue(language, out var cached))
                return cached;
            var loaded = LoadFromDisk(language);
            Cache[language] = loaded;
            return loaded;
        }
    }

    private static IReadOnlyDictionary<string, string> LoadFromDisk(string language)
    {
        try
        {
            var path = Path.Combine(Directory, $"{language}.json");
            if (!File.Exists(path))
                return new Dictionary<string, string>(StringComparer.Ordinal);
            return Parse(File.ReadAllText(path));
        }
        catch
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }

    internal static IReadOnlyDictionary<string, string> Parse(string json)
    {
        try
        {
            var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            return new Dictionary<string, string>(parsed ?? [], StringComparer.Ordinal);
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }
}
