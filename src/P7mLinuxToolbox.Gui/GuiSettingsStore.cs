// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text.Json;
using System.Text.Json.Serialization;

namespace P7mLinuxToolbox.Gui;

/// <summary>User preferences that survive application restarts.</summary>
public sealed class GuiSettings
{
    /// <summary>Saved theme: <see cref="GuiSettingsStore.LightTheme"/> or <see cref="GuiSettingsStore.DarkTheme"/>; null follows the system.</summary>
    public string? Theme { get; set; }

    /// <summary>Selected UI language code, for example <c>en</c> or <c>it</c>.</summary>
    public string? Language { get; set; }
}

/// <summary>Loads and saves GUI preferences under the application data/config directory.</summary>
public static class GuiSettingsStore
{
    public const string LightTheme = "Light";
    public const string DarkTheme = "Dark";

    private const string DirectoryName = "P7mLinuxToolbox";
    private const string FileName = "gui-settings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        DirectoryName,
        FileName);

    public static GuiSettings Load(string? path = null)
    {
        path ??= DefaultPath();
        if (!File.Exists(path))
            return new GuiSettings();

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<GuiSettings>(json, JsonOptions) ?? new GuiSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException)
        {
            return new GuiSettings();
        }
    }

    public static void Save(GuiSettings settings, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        path ??= DefaultPath();
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(settings, JsonOptions);
        var tmp = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(tmp, json);
            File.Move(tmp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }
}
