// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.IO;
using System.Globalization;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.Services;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

internal sealed class FakeSmartCardReader : ISmartCardReaderService
{
    public List<DetectedSmartCard> Cards { get; } = [];

    public int ReaderCount { get; set; }

    public SmartCardSupportState State { get; set; } = SmartCardSupportState.Ready;

    public Exception? Failure { get; set; }

    public Task<SmartCardScanResult> GetCardsAsync(CancellationToken cancellationToken = default)
        => Failure is null
            ? Task.FromResult(new SmartCardScanResult(State, Cards, ReaderCount))
            : Task.FromException<SmartCardScanResult>(Failure);
}

internal sealed class FakeTokenScanner : IPkcs11TokenScanner
{
    public List<DetectedSoftwareToken> Tokens { get; } = [];

    public string? Error { get; set; }

    public string? LastPreferredModule { get; private set; }

    public Task<SoftwareTokenScanResult> ScanAsync(string? preferredModule, CancellationToken cancellationToken = default)
    {
        LastPreferredModule = preferredModule;
        return Task.FromResult(new SoftwareTokenScanResult([.. Tokens], Error));
    }
}

internal sealed class FakeTokenProvider : IPkcs11TokenProvider
{
    public List<TokenInfo> Tokens { get; } = [];

    public bool ThrowIfProbed { get; set; }

    public ValueTask<IReadOnlyList<TokenInfo>> ListAsync(string libraryPath, CancellationToken cancellationToken = default)
        => ThrowIfProbed
            ? ValueTask.FromException<IReadOnlyList<TokenInfo>>(new InvalidOperationException($"Probed {libraryPath}"))
            : ValueTask.FromResult<IReadOnlyList<TokenInfo>>([.. Tokens]);
}

public sealed class SigningProfileCatalogTests
{
    [Fact]
    public void SmartCardProfile_normalizes_atr_and_rejects_invalid_values()
    {
        var profile = new SmartCardProfile("3b:8d:80 01", " Carta ", " /usr/lib/opensc-pkcs11.so ");

        Assert.Equal("3B8D8001", profile.Atr);
        Assert.Equal("Carta", profile.Name);
        Assert.Equal("/usr/lib/opensc-pkcs11.so", profile.DriverPath);

        Assert.Equal("3B8D8001", SmartCardProfile.NormalizeAtr("3b-8d-80-01"));
        Assert.Throws<ArgumentException>(() => SmartCardProfile.NormalizeAtr("xyz"));
        Assert.Throws<ArgumentException>(() => SmartCardProfile.NormalizeAtr("3B8"));
        Assert.Throws<ArgumentException>(() => SmartCardProfile.NormalizeAtr(" "));
        Assert.Throws<ArgumentException>(() => new SmartCardProfile("3B8D", " ", "/lib/driver.so"));
        Assert.Throws<ArgumentException>(() => new SmartCardProfile("3B8D", "Card", " "));
    }

    [Fact]
    public void PfxProfile_rejects_empty_fields()
    {
        var profile = new PfxProfile(" corp ", " Corporate ", " /tmp/corp.pfx ");
        Assert.Equal("corp", profile.Id);
        Assert.Equal("Corporate", profile.Name);
        Assert.Equal("/tmp/corp.pfx", profile.Path);

        Assert.Throws<ArgumentException>(() => new PfxProfile(" ", "Name", "/tmp/a.pfx"));
        Assert.Throws<ArgumentException>(() => new PfxProfile("id", " ", "/tmp/a.pfx"));
        Assert.Throws<ArgumentException>(() => new PfxProfile("id", "Name", " "));
    }

    [Fact]
    public void Store_creates_default_and_roundtrips_cards_and_pfx()
    {
        var path = TempPath();
        try
        {
            var created = SigningProfileStore.LoadOrCreate(path);
            Assert.True(File.Exists(path));
            Assert.Empty(created.Cards);
            Assert.Empty(created.PfxFiles);

            created.Cards.Add(new SmartCardProfile("3B8D8001", "Corporate card", "/usr/lib/opensc-pkcs11.so"));
            created.PfxFiles.Add(new PfxProfile("corp", "Corporate PFX", "/tmp/corp.pfx"));
            SigningProfileStore.Save(created, path);

            var reloaded = SigningProfileStore.LoadOrCreate(path);
            Assert.Equal("3B8D8001", Assert.Single(reloaded.Cards).Atr);
            Assert.Equal("Corporate card", reloaded.FindCard("3b8d8001")!.Name);
            Assert.Equal("Corporate PFX", Assert.Single(reloaded.PfxFiles).Name);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public void Store_repairs_invalid_json_and_duplicate_atrs()
    {
        var path = TempPath();
        try
        {
            File.WriteAllText(path, "{ this is not json ");
            var repaired = SigningProfileStore.LoadOrCreate(path);
            Assert.Empty(repaired.Cards);
            Assert.Empty(repaired.PfxFiles);

            File.WriteAllText(path, """
                {
                  "version": 1,
                  "cards": [
                    { "atr": "3B8D8001", "name": "First", "driverPath": "/lib/a.so" },
                    { "atr": "3b8d8001", "name": "Second", "driverPath": "/lib/b.so" }
                  ],
                  "pfxFiles": [
                    { "id": "corp", "name": "Corporate", "path": "/tmp/corp.pfx" },
                    { "id": "CORP", "name": "Duplicate", "path": "/tmp/other.pfx" }
                  ]
                }
                """);
            var cleaned = SigningProfileStore.LoadOrCreate(path);
            Assert.Equal("First", Assert.Single(cleaned.Cards).Name);
            Assert.Equal("Corporate", Assert.Single(cleaned.PfxFiles).Name);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public void Config_page_adds_pkcs11_pfx_and_plugin_signing_tabs()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var plugin = new FakeSettingsPlugin();
            var vm = new ConfigViewModel(
                new UiStrings(),
                new ToolConfig(),
                ["en"],
                _ => { },
                path,
                pluginSource: () => [plugin]);

            Assert.Equal(3, vm.SigningTabs.Count);
            Assert.Equal("PKCS#11", vm.SigningTabs[0].Header);
            Assert.Same(vm.Pkcs11, vm.SigningTabs[0].Content);
            Assert.Equal("PFX", vm.SigningTabs[1].Header);
            Assert.Same(vm.Pfx, vm.SigningTabs[1].Content);
            Assert.Equal(plugin.DisplayName, vm.SigningTabs[2].Header);
            Assert.Same(plugin.SettingsView, vm.SigningTabs[2].Content);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public async Task Smart_card_scan_saves_and_removes_a_card_profile()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var reader = new FakeSmartCardReader();
            reader.Cards.Add(new DetectedSmartCard("Reader A", "3B8D8001"));
            var config = new ToolConfig();
            var vm = new ConfigViewModel(
                new UiStrings(),
                config,
                ["en"],
                _ => { },
                path,
                smartCardReader: reader);

            await vm.Pkcs11.ScanAsync();
            var detected = Assert.Single(vm.Pkcs11.DetectedCards);
            Assert.False(detected.IsKnown);
            Assert.Contains("1", vm.Pkcs11.StatusMessage, StringComparison.Ordinal);

            vm.Pkcs11.SelectedDetectedCard = detected;
            Assert.Equal("3B8D8001", vm.Pkcs11.CardAtr);
            vm.Pkcs11.CardName = "Corporate card";
            vm.Pkcs11.CardDriverPath = "/usr/lib/opensc-pkcs11.so";
            vm.Pkcs11.SaveCardCommand.Execute(null);

            var saved = Assert.Single(vm.Pkcs11.SavedCards);
            Assert.Equal("Corporate card", saved.Name);
            var persisted = SigningProfileStore.LoadOrCreate(Path.Combine(Path.GetDirectoryName(path)!, "signing-profiles.json"));
            Assert.Equal("Corporate card", Assert.Single(persisted.Cards).Name);

            vm.Pkcs11.UseDriverCommand.Execute(null);
            Assert.Equal("/usr/lib/opensc-pkcs11.so", config.LibraryPath);

            vm.Pkcs11.RemoveCardCommand.Execute(null);
            Assert.Empty(vm.Pkcs11.SavedCards);
            persisted = SigningProfileStore.LoadOrCreate(Path.Combine(Path.GetDirectoryName(path)!, "signing-profiles.json"));
            Assert.Empty(persisted.Cards);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public async Task Smart_card_scan_reports_unavailable_and_failures()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var vm = new ConfigViewModel(new UiStrings(), new ToolConfig(), ["en"], _ => { }, path);
            await vm.Pkcs11.ScanAsync();
            Assert.Equal(vm.Strings.SmartCardUnavailable, vm.Pkcs11.StatusMessage);
            Assert.Empty(vm.Pkcs11.DetectedCards);

            var reader = new FakeSmartCardReader { Failure = new InvalidOperationException("pcscd not running") };
            var failing = new ConfigViewModel(
                new UiStrings(),
                new ToolConfig(),
                ["en"],
                _ => { },
                path,
                smartCardReader: reader);
            await failing.Pkcs11.ScanAsync();
            Assert.Contains("pcscd not running", failing.Pkcs11.StatusMessage, StringComparison.Ordinal);
            Assert.Empty(failing.Pkcs11.DetectedCards);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public async Task Smart_card_scan_explains_missing_linux_prerequisites()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var expectations = new (SmartCardSupportState State, string Message)[]
            {
                (SmartCardSupportState.LibraryMissing, new UiStrings().SmartCardLibraryMissing),
                (SmartCardSupportState.ServiceUnavailable, new UiStrings().SmartCardServiceUnavailable),
                (SmartCardSupportState.Unsupported, new UiStrings().SmartCardUnavailable)
            };

            foreach (var (state, message) in expectations)
            {
                var reader = new FakeSmartCardReader { State = state };
                var vm = new ConfigViewModel(
                    new UiStrings(),
                    new ToolConfig(),
                    ["en"],
                    _ => { },
                    path,
                    smartCardReader: reader);

                await vm.Pkcs11.ScanAsync();

                Assert.Equal(state, vm.Pkcs11.SupportState);
                Assert.Equal(message, vm.Pkcs11.StatusMessage);
                Assert.Empty(vm.Pkcs11.DetectedCards);
            }
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public async Task Smart_card_scan_reports_a_ready_service_without_readers()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var reader = new FakeSmartCardReader { ReaderCount = 0 };
            var vm = new ConfigViewModel(
                new UiStrings(),
                new ToolConfig(),
                ["en"],
                _ => { },
                path,
                smartCardReader: reader);

            await vm.Pkcs11.ScanAsync();

            Assert.Equal(SmartCardSupportState.Ready, vm.Pkcs11.SupportState);
            Assert.Equal(vm.Strings.SmartCardNoReaders, vm.Pkcs11.StatusMessage);
            Assert.Empty(vm.Pkcs11.DetectedCards);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public async Task Software_token_scan_lists_softhsm_tokens_and_prefills_the_driver()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var reader = new FakeSmartCardReader();
            var tokens = new FakeTokenScanner();
            tokens.Tokens.Add(new DetectedSoftwareToken(
                "/usr/lib/softhsm/libsofthsm2.so", 741515141ul, "P7mTest",
                "SoftHSM project", "SoftHSM v2", "79b1ce587563ce8f"));
            var config = new ToolConfig { LibraryPath = "/usr/lib/softhsm/libsofthsm2.so" };
            var vm = new ConfigViewModel(
                new UiStrings(),
                config,
                ["en"],
                _ => { },
                path,
                smartCardReader: reader,
                tokenScanner: tokens);

            await vm.Pkcs11.ScanAsync();

            Assert.Equal("/usr/lib/softhsm/libsofthsm2.so", tokens.LastPreferredModule);
            var detected = Assert.Single(vm.Pkcs11.DetectedCards);
            Assert.True(detected.IsSoftwareToken);
            Assert.Equal("SoftHSM · P7mTest", detected.ReaderName);
            Assert.StartsWith("0F", detected.Atr, StringComparison.Ordinal);
            Assert.Contains("Software PKCS#11", vm.Pkcs11.StatusMessage, StringComparison.Ordinal);

            vm.Pkcs11.SelectedDetectedCard = detected;
            Assert.Equal(detected.Atr, vm.Pkcs11.CardAtr);
            Assert.Equal("/usr/lib/softhsm/libsofthsm2.so", vm.Pkcs11.CardDriverPath);

            vm.Pkcs11.CardName = "SoftHSM test token";
            vm.Pkcs11.SaveCardCommand.Execute(null);

            var saved = Assert.Single(vm.Pkcs11.SavedCards);
            Assert.Equal(detected.Atr, saved.Atr);
            Assert.Equal("/usr/lib/softhsm/libsofthsm2.so", saved.DriverPath);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public async Task Software_token_scan_reports_a_missing_configured_module()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var reader = new FakeSmartCardReader();
            var tokens = new FakeTokenScanner
            {
                Error = "PKCS#11 module not found: /missing/libsofthsm2.so"
            };
            var config = new ToolConfig { LibraryPath = "/missing/libsofthsm2.so" };
            var vm = new ConfigViewModel(
                new UiStrings(),
                config,
                ["en"],
                _ => { },
                path,
                smartCardReader: reader,
                tokenScanner: tokens);

            await vm.Pkcs11.ScanAsync();

            Assert.Empty(vm.Pkcs11.DetectedCards);
            Assert.Contains("Could not read the configured PKCS#11 module", vm.Pkcs11.StatusMessage, StringComparison.Ordinal);
            Assert.Contains("/missing/libsofthsm2.so", vm.Pkcs11.StatusMessage, StringComparison.Ordinal);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public async Task Real_scanner_reports_a_missing_explicit_module_without_probing_it()
    {
        var provider = new FakeTokenProvider { ThrowIfProbed = true };
        var scanner = new Pkcs11TokenScanner(provider);

        var result = await scanner.ScanAsync("/definitely/missing/libsofthsm2.so");

        Assert.Empty(result.Tokens);
        Assert.Contains("not found", result.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("libsofthsm2.so", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Real_scanner_maps_provider_tokens_to_stable_synthetic_atrs()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"p7m-scanner-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var module = Path.Combine(directory, "libsofthsm2.so");
            await File.WriteAllTextAsync(module, "fake module");
            var provider = new FakeTokenProvider();
            provider.Tokens.Add(new TokenInfo(
                741515141ul, "P7mTest", "SoftHSM project", "SoftHSM v2", "79b1ce587563ce8f",
                Array.Empty<CertificateInfo>()));
            var scanner = new Pkcs11TokenScanner(provider);

            var result = await scanner.ScanAsync(module);

            Assert.Null(result.Error);
            // Other machines may also discover a real SoftHSM install; the temp
            // module must be listed either way.
            var token = Assert.Single(result.Tokens, t => t.ModulePath == Path.GetFullPath(module));
            Assert.Equal(Path.GetFullPath(module), token.ModulePath);
            Assert.Equal("SoftHSM · P7mTest", SoftwareTokenIdentity.DisplayName(token));
            var atr = SoftwareTokenIdentity.SyntheticAtr(token);
            Assert.StartsWith("0F", atr, StringComparison.Ordinal);
            Assert.Equal(16, atr.Length);
            Assert.Equal(atr, SoftwareTokenIdentity.SyntheticAtr(token));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Pfx_profiles_can_be_added_and_removed()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var pfxPath = Path.Combine(Path.GetDirectoryName(path)!, "corp.pfx");
            File.WriteAllText(pfxPath, "not a real pfx");

            var vm = new ConfigViewModel(new UiStrings(), new ToolConfig(), ["en"], _ => { }, path);
            vm.Pfx.ProfileName = "Corporate PFX";
            vm.Pfx.ProfilePath = pfxPath;
            vm.Pfx.AddCommand.Execute(null);

            var profile = Assert.Single(vm.Pfx.Profiles);
            Assert.Equal("Corporate PFX", profile.Name);
            Assert.Equal(pfxPath, profile.Path);
            Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(path)!, "signing-profiles.json")));

            vm.Pfx.RemoveCommand.Execute(null);
            Assert.Empty(vm.Pfx.Profiles);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public void Pfx_profile_requires_an_existing_file()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var vm = new ConfigViewModel(new UiStrings(), new ToolConfig(), ["en"], _ => { }, path);
            vm.Pfx.ProfileName = "Missing";
            vm.Pfx.ProfilePath = Path.Combine(Path.GetDirectoryName(path)!, "missing.pfx");
            vm.Pfx.AddCommand.Execute(null);

            Assert.Empty(vm.Pfx.Profiles);
            Assert.False(string.IsNullOrWhiteSpace(vm.Pfx.StatusMessage));
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    private static string TempPath()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"p7m-profiles-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "tsa-providers.json");
    }

    private static void DeleteTemp(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            Directory.Delete(dir, recursive: true);
    }

    private sealed class UiCultureScope : IDisposable
    {
        private readonly CultureInfo _previous;

        public UiCultureScope(string culture)
        {
            _previous = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        }

        public void Dispose() => CultureInfo.CurrentUICulture = _previous;
    }
}
