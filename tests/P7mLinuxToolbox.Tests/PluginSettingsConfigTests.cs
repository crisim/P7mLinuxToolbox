// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.Services;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

internal sealed class FakeSettingsPlugin : ISignaturePlugin, IPluginSettingsViewProvider
{
    public object SettingsView { get; } = new();

    public string Id => "fake-settings";

    public string DisplayName => "Fake Settings Plugin";

    public string Description => "Plugin exposing a settings view.";

    public string PluginId => Id;

    public object CreateSettingsView() => SettingsView;

    public ValueTask<IRemoteSigner> ConnectAsync(
        IReadOnlyDictionary<string, string?> options,
        PluginPromptHandler? prompt = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Settings plugin is view-only in this test.");
}

internal sealed class FakePlainPlugin : ISignaturePlugin
{
    public string Id => "fake-plain";

    public string DisplayName => "Fake Plain Plugin";

    public string Description => "Plugin without a settings view.";

    public ValueTask<IRemoteSigner> ConnectAsync(
        IReadOnlyDictionary<string, string?> options,
        PluginPromptHandler? prompt = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Plain plugin is view-only in this test.");
}

internal sealed class FakeBrokenSettingsPlugin : ISignaturePlugin, IPluginSettingsViewProvider
{
    public string Id => "fake-broken";

    public string DisplayName => "Fake Broken Settings Plugin";

    public string Description => "Plugin whose settings view throws.";

    public string PluginId => Id;

    public object CreateSettingsView() => throw new InvalidOperationException("settings view failed");

    public ValueTask<IRemoteSigner> ConnectAsync(
        IReadOnlyDictionary<string, string?> options,
        PluginPromptHandler? prompt = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Broken plugin is view-only in this test.");
}

public sealed class PluginSettingsConfigTests
{
    [Fact]
    public void Config_page_lists_only_plugins_with_settings_views()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var strings = new UiStrings();
            var plugin = new FakeSettingsPlugin();
            var vm = new ConfigViewModel(
                strings,
                new ToolConfig(),
                ["en"],
                _ => { },
                path,
                pluginSource: () => [plugin, new FakePlainPlugin()]);

            var entry = Assert.Single(vm.PluginSettings);
            Assert.Equal("fake-settings", entry.Id);
            Assert.Equal("Fake Settings Plugin", entry.DisplayName);
            Assert.Same(plugin.SettingsView, entry.View);
            Assert.True(vm.HasPluginSettings);
            Assert.Empty(vm.PluginSettingsStatusMessage);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Config_page_shows_placeholder_when_no_plugin_has_settings()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var strings = new UiStrings();
            var vm = new ConfigViewModel(
                strings,
                new ToolConfig(),
                ["en"],
                _ => { },
                path,
                pluginSource: () => [new FakePlainPlugin()]);

            Assert.Empty(vm.PluginSettings);
            Assert.False(vm.HasPluginSettings);
            Assert.False(string.IsNullOrWhiteSpace(strings.PluginSettingsNone));
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Broken_settings_view_is_skipped_and_reported()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var vm = new ConfigViewModel(
                new UiStrings(),
                new ToolConfig(),
                ["en"],
                _ => { },
                path,
                pluginSource: () => [new FakeBrokenSettingsPlugin()]);

            Assert.Empty(vm.PluginSettings);
            Assert.True(vm.HasPluginSettingsError);
            Assert.Contains("Fake Broken Settings Plugin", vm.PluginSettingsStatusMessage, StringComparison.Ordinal);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Shell_passes_its_plugin_source_to_the_config_page()
    {
        using var culture = new UiCultureScope("en");
        var path = TempPath();
        try
        {
            var plugin = new FakeSettingsPlugin();
            var shell = new MainWindowViewModel(
                new FakePreviewService(),
                pluginSource: () => [plugin],
                catalogPath: path);

            Assert.Equal("fake-settings", Assert.Single(shell.ConfigView.PluginSettings).Id);
        }
        finally
        {
            Delete(path);
        }
    }

    private static string TempPath()
        => Path.Combine(Path.GetTempPath(), "p7m-pluginsettings-" + Guid.NewGuid().ToString("N"), "tsa.json");

    private static void Delete(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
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
