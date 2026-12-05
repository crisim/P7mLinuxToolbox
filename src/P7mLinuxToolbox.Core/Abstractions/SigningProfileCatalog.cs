// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text.Json;
using System.Text.Json.Serialization;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>A smart card remembered by its answer-to-reset (ATR) and the PKCS#11 driver that can use it.</summary>
/// <remarks>The ATR is normalized to uppercase hexadecimal without separators, so
/// <c>3B:8D:80:01</c> and <c>3b8d8001</c> identify the same card.</remarks>
public sealed record SmartCardProfile(string Atr, string Name, string DriverPath)
{
    public string Atr { get; } = NormalizeAtr(Atr);

    public string Name { get; } = !string.IsNullOrWhiteSpace(Name)
        ? Name.Trim()
        : throw new ArgumentException("The card name cannot be empty.", nameof(Name));

    /// <summary>Path of the PKCS#11 driver used to sign with this card.</summary>
    public string DriverPath { get; } = !string.IsNullOrWhiteSpace(DriverPath)
        ? DriverPath.Trim()
        : throw new ArgumentException("The card driver path cannot be empty.", nameof(DriverPath));

    /// <summary>Removes separators and validates an ATR hexadecimal string.</summary>
    public static string NormalizeAtr(string atr)
    {
        if (string.IsNullOrWhiteSpace(atr))
            throw new ArgumentException("The ATR cannot be empty.", nameof(atr));

        var cleaned = new string(atr
            .Where(c => !char.IsWhiteSpace(c) && c != ':' && c != '-')
            .ToArray())
            .ToUpperInvariant();

        if (cleaned.Length == 0 || cleaned.Length % 2 != 0 || !cleaned.All(Uri.IsHexDigit))
            throw new ArgumentException("The ATR must be an even-length hexadecimal string.", nameof(atr));

        return cleaned;
    }
}

/// <summary>A PFX/PKCS#12 file remembered by display name and path.</summary>
/// <remarks>Passwords are deliberately not part of the profile: the signing page prompts for
/// them per session and the app never persists them.</remarks>
public sealed record PfxProfile(string Id, string Name, string Path)
{
    public string Id { get; } = !string.IsNullOrWhiteSpace(Id)
        ? Id.Trim()
        : throw new ArgumentException("The PFX profile id cannot be empty.", nameof(Id));

    public string Name { get; } = !string.IsNullOrWhiteSpace(Name)
        ? Name.Trim()
        : throw new ArgumentException("The PFX profile name cannot be empty.", nameof(Name));

    public string Path { get; } = !string.IsNullOrWhiteSpace(Path)
        ? Path.Trim()
        : throw new ArgumentException("The PFX path cannot be empty.", nameof(Path));
}

/// <summary>Persisted signing profiles: recognized smart cards and PFX files.</summary>
public sealed class SigningProfileCatalog
{
    public int Version { get; set; } = 1;
    public List<SmartCardProfile> Cards { get; set; } = [];
    public List<PfxProfile> PfxFiles { get; set; } = [];

    public SmartCardProfile? FindCard(string? atr)
    {
        if (string.IsNullOrWhiteSpace(atr))
            return null;
        string normalized;
        try
        {
            normalized = SmartCardProfile.NormalizeAtr(atr);
        }
        catch (ArgumentException)
        {
            return null;
        }

        return Cards.FirstOrDefault(c => string.Equals(c.Atr, normalized, StringComparison.OrdinalIgnoreCase));
    }

    public static SigningProfileCatalog CreateDefault() => new();
}

/// <summary>Loads and saves signing profiles next to the TSA catalog in the application data directory.</summary>
public static class SigningProfileStore
{
    private const string DirectoryName = "P7mLinuxToolbox";
    private const string FileName = "signing-profiles.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static string DefaultPath() => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        DirectoryName,
        FileName);

    public static SigningProfileCatalog LoadOrCreate(string? path = null)
    {
        path ??= DefaultPath();
        if (!File.Exists(path))
        {
            var created = SigningProfileCatalog.CreateDefault();
            Save(created, path);
            return created;
        }

        try
        {
            var json = File.ReadAllText(path);
            var catalog = JsonSerializer.Deserialize<SigningProfileCatalog>(json, JsonOptions);
            if (catalog is null)
                return Repair(path);
            catalog.Version = catalog.Version <= 0 ? 1 : catalog.Version;
            catalog.Cards = (catalog.Cards ?? [])
                .Where(c => c is not null && !string.IsNullOrWhiteSpace(c.Atr))
                .GroupBy(c => c!.Atr, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First()!)
                .ToList();
            catalog.PfxFiles = (catalog.PfxFiles ?? [])
                .Where(p => p is not null && !string.IsNullOrWhiteSpace(p.Id))
                .GroupBy(p => p!.Id, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First()!)
                .ToList();
            return catalog;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException)
        {
            return Repair(path);
        }
    }

    public static void Save(SigningProfileCatalog catalog, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        path ??= DefaultPath();
        var dir = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(catalog, JsonOptions);
        var tmp = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(tmp, json);
            MoveWithRetry(tmp, path);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }

    private static void MoveWithRetry(string tmp, string path)
    {
        const int maxAttempts = 10;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(tmp, path, overwrite: true);
                return;
            }
            catch (Exception ex) when ((ex is IOException or UnauthorizedAccessException) && attempt < maxAttempts)
            {
                Thread.Sleep(10 * attempt);
            }
        }
    }

    private static SigningProfileCatalog Repair(string path)
    {
        var created = SigningProfileCatalog.CreateDefault();
        try { Save(created, path); } catch { /* best effort: keep a usable default in memory */ }
        return created;
    }
}
