// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using P7mLinuxToolbox.Gui;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

/// <summary>Theme and language preferences are persisted in the GUI config and restored when the window starts.</summary>
public sealed class ThemeSwitchTests
{
    [Fact]
    public void Settings_round_trip_theme_and_language()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"p7m-theme-settings-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "gui-settings.json");
            GuiSettingsStore.Save(
                new GuiSettings { Theme = GuiSettingsStore.DarkTheme, Language = "it" },
                path);

            var loaded = GuiSettingsStore.Load(path);
            Assert.Equal(GuiSettingsStore.DarkTheme, loaded.Theme);
            Assert.Equal("it", loaded.Language);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Language_change_is_saved_through_the_shell()
    {
        using var culture = new UiCultureScope("en");
        string? saved = null;
        var shell = new MainWindowViewModel(persistLanguage: language => saved = language);

        shell.SelectedLanguage = "it";

        Assert.Equal("it", saved);
        Assert.Equal("Lingua", shell.Strings.LanguageLabel);
    }

    [Fact]
    public void Initial_language_is_applied_to_the_shell()
    {
        using var culture = new UiCultureScope("en");
        var shell = new MainWindowViewModel(initialLanguage: "it");

        Assert.Equal("it", shell.SelectedLanguage);
        Assert.Equal("it", shell.ConfigView.SelectedLanguage);
        Assert.Equal("Lingua", shell.Strings.LanguageLabel);
    }

    [Fact]
    public async Task Switch_changes_theme_and_saves_preference()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(ThemeSwitchTests).Assembly);
        await session.Dispatch(() =>
        {
            var dir = Path.Combine(Path.GetTempPath(), $"p7m-theme-switch-{Guid.NewGuid():N}");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "gui-settings.json");
            var app = Application.Current ?? throw new InvalidOperationException("Avalonia application is not initialized.");
            var previous = app.RequestedThemeVariant;
            try
            {
                app.RequestedThemeVariant = ThemeVariant.Light;
                var window = new MainWindow(path);
                window.Show();
                try
                {
                    window.UpdateLayout();
                    var toggle = window.FindControl<CheckBox>("ThemeSwitch");
                    Assert.NotNull(toggle);
                    Assert.False(toggle.IsChecked);

                    toggle.IsChecked = true;
                    window.UpdateLayout();
                    Assert.Equal(ThemeVariant.Dark, app.RequestedThemeVariant);
                    Assert.Equal(GuiSettingsStore.DarkTheme, GuiSettingsStore.Load(path).Theme);

                    toggle.IsChecked = false;
                    window.UpdateLayout();
                    Assert.Equal(ThemeVariant.Light, app.RequestedThemeVariant);
                    Assert.Equal(GuiSettingsStore.LightTheme, GuiSettingsStore.Load(path).Theme);
                }
                finally
                {
                    window.Close();
                }
            }
            finally
            {
                app.RequestedThemeVariant = previous;
                Directory.Delete(dir, recursive: true);
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Saved_theme_is_applied_at_launch()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(ThemeSwitchTests).Assembly);
        await session.Dispatch(() =>
        {
            var dir = Path.Combine(Path.GetTempPath(), $"p7m-theme-launch-{Guid.NewGuid():N}");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "gui-settings.json");
            var app = Application.Current ?? throw new InvalidOperationException("Avalonia application is not initialized.");
            var previous = app.RequestedThemeVariant;
            try
            {
                GuiSettingsStore.Save(new GuiSettings { Theme = GuiSettingsStore.DarkTheme }, path);
                app.RequestedThemeVariant = ThemeVariant.Light;

                var window = new MainWindow(path);
                window.Show();
                try
                {
                    window.UpdateLayout();
                    Assert.Equal(ThemeVariant.Dark, app.RequestedThemeVariant);
                    var toggle = window.FindControl<CheckBox>("ThemeSwitch");
                    Assert.NotNull(toggle);
                    Assert.True(toggle.IsChecked);
                }
                finally
                {
                    window.Close();
                }
            }
            finally
            {
                app.RequestedThemeVariant = previous;
                Directory.Delete(dir, recursive: true);
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Saved_language_is_applied_at_launch()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(ThemeSwitchTests).Assembly);
        await session.Dispatch(() =>
        {
            var dir = Path.Combine(Path.GetTempPath(), $"p7m-language-launch-{Guid.NewGuid():N}");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "gui-settings.json");
            using var culture = new UiCultureScope("en");
            try
            {
                GuiSettingsStore.Save(new GuiSettings { Language = "it" }, path);

                var window = new MainWindow(path);
                window.Show();
                try
                {
                    window.UpdateLayout();
                    var shell = Assert.IsType<MainWindowViewModel>(window.DataContext);
                    Assert.Equal("it", shell.SelectedLanguage);
                    Assert.Equal("it", shell.ConfigView.SelectedLanguage);
                    Assert.Equal("Lingua", shell.Strings.LanguageLabel);
                }
                finally
                {
                    window.Close();
                }
            }
            finally
            {
                Directory.Delete(dir, recursive: true);
            }
        }, CancellationToken.None);
    }

    private sealed class UiCultureScope : IDisposable
    {
        private readonly CultureInfo _uiCulture = CultureInfo.CurrentUICulture;
        private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
        private readonly CultureInfo? _defaultUiCulture = CultureInfo.DefaultThreadCurrentUICulture;
        private readonly CultureInfo? _defaultCulture = CultureInfo.DefaultThreadCurrentCulture;

        public UiCultureScope(string culture)
        {
            var info = CultureInfo.GetCultureInfo(culture);
            CultureInfo.CurrentUICulture = info;
            CultureInfo.CurrentCulture = info;
            CultureInfo.DefaultThreadCurrentUICulture = info;
            CultureInfo.DefaultThreadCurrentCulture = info;
        }

        public void Dispose()
        {
            CultureInfo.CurrentUICulture = _uiCulture;
            CultureInfo.CurrentCulture = _culture;
            CultureInfo.DefaultThreadCurrentUICulture = _defaultUiCulture;
            CultureInfo.DefaultThreadCurrentCulture = _defaultCulture;
        }
    }
}
