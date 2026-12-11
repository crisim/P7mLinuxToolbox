// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Cli;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

public sealed class TsaCatalogTests
{
    [Fact]
    public void Default_catalog_seeds_freetsa_with_non_qualified_warning()
    {
        var catalog = TsaCatalog.CreateDefault();

        Assert.Equal(1, catalog.Version);
        Assert.Equal("freetsa", catalog.SelectedId);
        var provider = Assert.Single(catalog.Providers);
        Assert.Equal("https://freetsa.org/tsr", provider.Url);
        Assert.False(provider.QualifiedClaim);
        Assert.Contains("not an eIDAS-qualified", provider.Description, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LoadOrCreate_persists_default_and_roundtrips_custom_provider()
    {
        var path = TempPath();
        try
        {
            var created = TsaCatalogStore.LoadOrCreate(path);
            Assert.True(File.Exists(path));
            Assert.Equal("freetsa", created.SelectedId);

            created.Providers.Add(new TsaProvider("corp", "Corporate TSA", "https://tsa.example.test/tsr", "internal"));
            created.SelectedId = "corp";
            TsaCatalogStore.Save(created, path);

            var reloaded = TsaCatalogStore.LoadOrCreate(path);
            Assert.Equal("corp", reloaded.SelectedId);
            Assert.Equal(2, reloaded.Providers.Count);
            Assert.Equal("https://tsa.example.test/tsr", reloaded.SelectedProvider!.Url);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public void LoadOrCreate_repairs_invalid_json_and_duplicate_ids()
    {
        var path = TempPath();
        try
        {
            File.WriteAllText(path, "{ this is not json ");
            var repaired = TsaCatalogStore.LoadOrCreate(path);
            Assert.Equal("freetsa", repaired.SelectedId);
            Assert.Single(repaired.Providers);

            File.WriteAllText(path, """
                {
                  "version": 1,
                  "selectedId": "missing",
                  "providers": [
                    { "id": "dup", "name": "First", "url": "https://one.test" },
                    { "id": "DUP", "name": "Second", "url": "https://two.test" }
                  ]
                }
                """);
            var cleaned = TsaCatalogStore.LoadOrCreate(path);
            Assert.Single(cleaned.Providers);
            Assert.Equal("dup", cleaned.SelectedId);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public void Resolve_accepts_id_url_and_ad_hoc_url()
    {
        var catalog = TsaCatalog.CreateDefault();
        Assert.Equal("freetsa", TsaCatalogStore.Resolve("FREETSA", catalog).Id);
        Assert.Equal("freetsa", TsaCatalogStore.Resolve("https://freetsa.org/tsr", catalog).Id);

        var adHoc = TsaCatalogStore.Resolve("https://timestamp.example.test/tsr", catalog);
        Assert.Equal("adhoc", adHoc.Id);
        Assert.False(adHoc.QualifiedClaim);
    }

    [Fact]
    public void TsaProvider_rejects_non_http_url()
    {
        Assert.Throws<ArgumentException>(() => new TsaProvider("bad", "Bad", "ftp://example.test"));
    }

    [Fact]
    public async Task Cli_tsa_list_uses_saved_catalog()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var catalog = TsaCatalog.CreateDefault();
            catalog.Providers.Add(new TsaProvider("corp", "Corporate", "https://tsa.example.test/tsr"));
            catalog.SelectedId = "corp";
            TsaCatalogStore.Save(catalog, path);

            var stdout = new StringWriter();
            var stderr = new StringWriter();
            var code = await Program.RunAsync(["tsa", "list", "--config", path], stdout, stderr);

            Assert.Equal(0, code);
            Assert.Contains("https://freetsa.org/tsr", stdout.ToString(), StringComparison.OrdinalIgnoreCase);
            Assert.Contains("(selected)", stdout.ToString(), StringComparison.OrdinalIgnoreCase);
            Assert.Contains("not eIDAS-qualified", stdout.ToString(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public async Task Cli_invalid_level_reports_error_without_network()
    {
        using var culture = new UiCultureScope("en");
        var path = Path.Combine(Path.GetTempPath(), $"p7m-level-{Guid.NewGuid():N}.bin");
        try
        {
            await File.WriteAllTextAsync(path, "content");
            var stdout = new StringWriter();
            var stderr = new StringWriter();

            var code = await Program.RunAsync(["sign", "--input", path, "--output", path + ".out", "--level", "B-X"], stdout, stderr);

            Assert.Equal(1, code);
            Assert.Contains("Invalid level", stderr.ToString(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            DeleteTempFile(path);
        }
    }

    [Fact]
    public void Gui_config_adds_selects_and_removes_tsa()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var strings = new UiStrings();
            var config = new ToolConfig();
            var vm = new ConfigViewModel(strings, config, ["en", "it"], _ => { }, path);

            Assert.Single(vm.Tsas);
            Assert.Equal("https://freetsa.org/tsr", config.TsaUrl);
            Assert.Contains("not eIDAS-qualified", strings.TsaWarning, StringComparison.OrdinalIgnoreCase);

            vm.TsaName = "Corporate TSA";
            vm.TsaUrl = "https://tsa.example.test/tsr";
            vm.TsaDescription = "internal";
            vm.AddTsaCommand.Execute(null);

            Assert.Equal(2, vm.Tsas.Count);
            Assert.Equal("corporate-tsa", vm.SelectedTsa!.Id);
            Assert.Equal("https://tsa.example.test/tsr", config.TsaUrl);

            var persisted = TsaCatalogStore.LoadOrCreate(path);
            Assert.Equal(2, persisted.Providers.Count);
            Assert.Equal("corporate-tsa", persisted.SelectedId);

            vm.SelectedTsa = vm.Tsas.First(p => p.Id == "freetsa");
            Assert.Equal("https://freetsa.org/tsr", config.TsaUrl);

            vm.RemoveTsaCommand.Execute(null);
            Assert.Single(vm.Tsas);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public void Sign_view_model_exposes_selected_level_and_tsa()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var config = new ToolConfig();
            var vm = new SignViewModel(new UiStrings(), config, new FakePreviewService(), path);

            Assert.Equal(AdesLevel.BasicB, vm.SelectedLevel?.Level);
            Assert.Equal("B-B", Assert.Single(vm.AvailableLevels, l => l.Level == vm.SelectedLevel!.Level).Code);
            Assert.Contains("Basic", vm.AvailableLevels[0].Description, StringComparison.OrdinalIgnoreCase);
            Assert.False(vm.IsTsaSelectionEnabled);
            Assert.False(vm.IsTsaMissing);

            vm.SelectedLevel = vm.AvailableLevels.First(l => l.Level == AdesLevel.LongTermLt);
            Assert.Equal(AdesLevel.LongTermLt, config.SignLevel);
            Assert.True(vm.IsTsaSelectionEnabled);

            Assert.NotNull(vm.SelectedTsa);
            Assert.Equal("https://freetsa.org/tsr", vm.SelectedTsa.Provider?.Url);
            Assert.Equal("https://freetsa.org/tsr", config.TsaUrl);
            Assert.Equal("https://freetsa.org/tsr", vm.ConfiguredTsa);

            vm.SelectedTsa = null;
            Assert.True(vm.IsTsaMissing);
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    [Fact]
    public void Concurrent_saves_to_same_path_do_not_collide()
    {
        var path = TempPath();
        try
        {
            Parallel.For(0, 16, _ =>
            {
                var catalog = TsaCatalog.CreateDefault();
                TsaCatalogStore.Save(catalog, path);
            });

            var loaded = TsaCatalogStore.LoadOrCreate(path);
            Assert.Equal("freetsa", loaded.SelectedId);
            Assert.Single(loaded.Providers);
            Assert.Empty(Directory.EnumerateFiles(Path.GetDirectoryName(path)!, "*.tmp"));
        }
        finally
        {
            DeleteTemp(path);
        }
    }

    private static string TempPath()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"p7m-tsa-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "tsa-providers.json");
    }

    private static void DeleteTemp(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            Directory.Delete(dir, recursive: true);
    }

    private static void DeleteTempFile(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }

    private sealed class UiCultureScope : IDisposable
    {
        private readonly System.Globalization.CultureInfo _previous;

        public UiCultureScope(string culture)
        {
            _previous = System.Globalization.CultureInfo.CurrentUICulture;
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
        }

        public void Dispose() => System.Globalization.CultureInfo.CurrentUICulture = _previous;
    }
}
