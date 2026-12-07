// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using P7mLinuxToolbox.Core.Localization;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

/// <summary>External <c>locale/*.json</c> files override the compiled strings; anything missing
/// or malformed falls back to the compiled .resx values.</summary>
public sealed class LocaleOverrideTests
{
    [Fact]
    public void Override_file_wins_over_compiled_strings()
    {
        using var _ = new UiCultureScope("it");
        var dir = TempDir();
        try
        {
            File.WriteAllText(
                Path.Combine(dir, "it.json"),
                """{"Gui_StatusReady": "OVERRIDDEN"}""");
            LocalizationStore.OverrideDirectory(dir);

            Assert.Equal("OVERRIDDEN", Strings.Get("Gui_StatusReady"));
            // Keys absent from the JSON keep the compiled Italian value.
            Assert.Equal("Annulla", Strings.Get("Gui_Cancel"));
        }
        finally
        {
            LocalizationStore.OverrideDirectory(null);
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Missing_locale_dir_keeps_compiled_strings()
    {
        using var _ = new UiCultureScope("it");
        var dir = Path.Combine(Path.GetTempPath(), $"p7m-locale-{Guid.NewGuid():N}");
        try
        {
            LocalizationStore.OverrideDirectory(dir);

            Assert.Equal("Pronto", Strings.Get("Gui_StatusReady"));
            Assert.Equal("Annulla", Strings.Get("Gui_Cancel"));
        }
        finally
        {
            LocalizationStore.OverrideDirectory(null);
        }
    }

    [Fact]
    public void Malformed_json_is_ignored()
    {
        using var _ = new UiCultureScope("en");
        var dir = TempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "en.json"), "{ not json");
            LocalizationStore.OverrideDirectory(dir);

            Assert.Equal("Ready", Strings.Get("Gui_StatusReady"));
        }
        finally
        {
            LocalizationStore.OverrideDirectory(null);
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Language_without_json_or_satellite_falls_back_to_english()
    {
        using var _ = new UiCultureScope("fr");
        try
        {
            LocalizationStore.OverrideDirectory(TempDir(out var dir));
            try
            {
                Assert.Equal("Ready", Strings.Get("Gui_StatusReady"));
            }
            finally
            {
                Directory.Delete(dir, recursive: true);
            }
        }
        finally
        {
            LocalizationStore.OverrideDirectory(null);
        }
    }

    [Fact]
    public void Unknown_key_returns_the_key_name()
    {
        using var _ = new UiCultureScope("en");
        Assert.Equal("Gui_NoSuchKey", Strings.Get("Gui_NoSuchKey"));
    }

    [Fact]
    public void Discovered_json_language_appears_in_the_language_list()
    {
        using var _ = new UiCultureScope("en");
        var dir = TempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "fr.json"), """{"Gui_Cancel": "Annuler"}""");
            LocalizationStore.OverrideDirectory(dir);

            var shell = new MainWindowViewModel(new FakePreviewService());
            Assert.Contains("fr", shell.Languages);

            shell.ConfigView.SelectedLanguage = "fr";
            Assert.Equal("Annuler", shell.Strings.Cancel);
        }
        finally
        {
            LocalizationStore.OverrideDirectory(null);
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Parse_accepts_flat_json_and_rejects_garbage()
    {
        var parsed = LocalizationStore.Parse("""{"A": "x", "B": "{0} items"}""");
        Assert.Equal("x", parsed["A"]);
        Assert.Equal("{0} items", parsed["B"]);

        Assert.Empty(LocalizationStore.Parse("{ nope"));
        Assert.Empty(LocalizationStore.Parse("[]"));
    }

    [Fact]
    public void Deployed_english_reference_matches_compiled_strings()
    {
        using var _ = new UiCultureScope("en");
        var path = Path.Combine(AppContext.BaseDirectory, "locale", "en.json");
        Assert.True(File.Exists(path), $"Missing deployed reference file: {path}");

        var reference = LocalizationStore.Parse(File.ReadAllText(path));
        Assert.NotEmpty(reference);
        Assert.All(reference, kvp => Assert.False(string.IsNullOrWhiteSpace(kvp.Value)));

        // Spot-check: the reference ships the same values the app uses.
        Assert.Equal(Strings.Get("Gui_StatusReady"), reference["Gui_StatusReady"]);
        Assert.Equal(Strings.Get("Gui_Cancel"), reference["Gui_Cancel"]);
        Assert.Equal(Strings.Get("Cli_Help_Header"), reference["Cli_Help_Header"]);
    }

    private static string TempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"p7m-locale-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string TempDir(out string dir)
    {
        dir = TempDir();
        return dir;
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
