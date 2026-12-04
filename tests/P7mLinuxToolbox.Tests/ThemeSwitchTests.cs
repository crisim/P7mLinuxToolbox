// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using P7mLinuxToolbox.Gui;

namespace P7mLinuxToolbox.Tests;

/// <summary>Theme switching is persisted in the GUI config and restored when the window starts.</summary>
public sealed class ThemeSwitchTests
{
    [Fact]
    public void Settings_round_trip_theme()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"p7m-theme-settings-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "gui-settings.json");
            GuiSettingsStore.Save(new GuiSettings { Theme = GuiSettingsStore.DarkTheme }, path);

            Assert.Equal(GuiSettingsStore.DarkTheme, GuiSettingsStore.Load(path).Theme);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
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
}
