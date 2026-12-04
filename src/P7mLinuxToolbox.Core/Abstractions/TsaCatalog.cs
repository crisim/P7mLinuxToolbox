// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text.Json;
using System.Text.Json.Serialization;

namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>A user-configurable RFC 3161 timestamp authority endpoint.</summary>
/// <remarks>
/// <paramref name="QualifiedClaim"/> is informational only: the app does not verify EU Trusted List status.
/// A qualified claim does not make a timestamp legally qualified unless the provider is a QTSP on the EUTL.
/// </remarks>
public sealed record TsaProvider(
    string Id,
    string Name,
    string Url,
    string? Description = null,
    bool QualifiedClaim = false)
{
    public string Id { get; } = !string.IsNullOrWhiteSpace(Id)
        ? Id.Trim()
        : throw new ArgumentException("The TSA provider id cannot be empty.", nameof(Id));

    public string Name { get; } = !string.IsNullOrWhiteSpace(Name)
        ? Name.Trim()
        : throw new ArgumentException("The TSA provider name cannot be empty.", nameof(Name));

    public string Url { get; } = ValidateUrl(Url);

    public static string ValidateUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("The TSA URL cannot be empty.", nameof(url));
        var trimmed = url.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("The TSA URL must be an absolute http or https URL.", nameof(url));
        return trimmed;
    }
}

/// <summary>Persisted TSA catalog. Selected provider is used when a timestamp level is requested.</summary>
public sealed class TsaCatalog
{
    public int Version { get; set; } = 1;
    public string? SelectedId { get; set; }
    public List<TsaProvider> Providers { get; set; } = [];

    [JsonIgnore]
    public TsaProvider? SelectedProvider =>
        Providers.FirstOrDefault(p => string.Equals(p.Id, SelectedId, StringComparison.OrdinalIgnoreCase))
        ?? Providers.FirstOrDefault();

    public static TsaCatalog CreateDefault() => new()
    {
        Version = 1,
        SelectedId = "freetsa",
        Providers =
        [
            new TsaProvider(
                Id: "freetsa",
                Name: "FreeTSA",
                Url: "https://freetsa.org/tsr",
                Description: "Free community TSA. NOT an eIDAS-qualified trust service and provides no legal presumption of accuracy. Use for testing/development only.",
                QualifiedClaim: false)
        ]
    };
}

/// <summary>Loads and saves the user TSA catalog under the application data/config directory.</summary>
public static class TsaCatalogStore
{
    private const string DirectoryName = "P7mLinuxToolbox";
    private const string FileName = "tsa-providers.json";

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

    public static TsaCatalog LoadOrCreate(string? path = null)
    {
        path ??= DefaultPath();
        if (!File.Exists(path))
        {
            var created = TsaCatalog.CreateDefault();
            Save(created, path);
            return created;
        }

        try
        {
            var json = File.ReadAllText(path);
            var catalog = JsonSerializer.Deserialize<TsaCatalog>(json, JsonOptions);
            if (catalog is null || catalog.Providers.Count == 0)
                return Repair(path);
            catalog.Version = catalog.Version <= 0 ? 1 : catalog.Version;
            catalog.Providers = catalog.Providers
                .Where(p => p is not null && !string.IsNullOrWhiteSpace(p.Id) && !string.IsNullOrWhiteSpace(p.Url))
                .Select(p => p!)
                .GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();
            if (catalog.Providers.Count == 0)
                return Repair(path);
            if (string.IsNullOrWhiteSpace(catalog.SelectedId) ||
                !catalog.Providers.Any(p => string.Equals(p.Id, catalog.SelectedId, StringComparison.OrdinalIgnoreCase)))
                catalog.SelectedId = catalog.Providers[0].Id;
            return catalog;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException)
        {
            return Repair(path);
        }
    }

    public static void Save(TsaCatalog catalog, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        path ??= DefaultPath();
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(catalog, JsonOptions);
        // Unique temp name: parallel callers (GUI startup, CLI, tests) must not move the same file.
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

    /// <summary>Moves the temp file over the catalog, retrying transient collisions from
    /// parallel savers (same or other processes): Windows rejects concurrent replaces.</summary>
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

    public static TsaProvider Resolve(string? idOrUrl, TsaCatalog? catalog = null, string? path = null)
    {
        catalog ??= LoadOrCreate(path);
        if (string.IsNullOrWhiteSpace(idOrUrl))
            return catalog.SelectedProvider ?? throw new InvalidOperationException("No TSA provider is configured.");

        var value = idOrUrl.Trim();
        var byId = catalog.Providers.FirstOrDefault(p => string.Equals(p.Id, value, StringComparison.OrdinalIgnoreCase));
        if (byId is not null)
            return byId;

        var normalizedUrl = TsaProvider.ValidateUrl(value);
        var byUrl = catalog.Providers.FirstOrDefault(p => string.Equals(p.Url, normalizedUrl, StringComparison.OrdinalIgnoreCase));
        return byUrl ?? new TsaProvider(
            Id: "adhoc",
            Name: "Custom TSA",
            Url: normalizedUrl,
            Description: "Custom TSA URL supplied at runtime. Qualified status is not verified.",
            QualifiedClaim: false);
    }

    private static TsaCatalog Repair(string path)
    {
        var created = TsaCatalog.CreateDefault();
        try { Save(created, path); } catch { /* best effort: keep a usable default in memory */ }
        return created;
    }
}
