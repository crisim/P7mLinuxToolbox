// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Platform;
using Avalonia.Styling;
using P7mLinuxToolbox.Gui;
using P7mLinuxToolbox.Gui.ViewModels;
using P7mLinuxToolbox.Gui.Views;

namespace P7mLinuxToolbox.Tests;

/// <summary>Task 24: branding assets are embedded and the Light/Dark variants follow the active theme.</summary>
public sealed class BrandingTests
{
    [Theory]
    [InlineData("avares://P7mLinuxToolbox.Gui/Assets/app-icon.ico")]
    [InlineData("avares://P7mLinuxToolbox.Gui/Assets/app-icon.png")]
    [InlineData("avares://P7mLinuxToolbox.Gui/Assets/app-icon.svg")]
    [InlineData("avares://P7mLinuxToolbox.Gui/Assets/logo-light.png")]
    [InlineData("avares://P7mLinuxToolbox.Gui/Assets/logo-light.svg")]
    [InlineData("avares://P7mLinuxToolbox.Gui/Assets/logo-dark.png")]
    [InlineData("avares://P7mLinuxToolbox.Gui/Assets/logo-dark.svg")]
    [InlineData("avares://P7mLinuxToolbox.Gui/Assets/banner-light.png")]
    [InlineData("avares://P7mLinuxToolbox.Gui/Assets/banner-dark.png")]
    public async Task Branding_assets_are_embedded(string uri)
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(BrandingTests).Assembly);
        await session.Dispatch(
            () => Assert.True(AssetLoader.Exists(new Uri(uri)), $"Missing embedded asset: {uri}"),
            CancellationToken.None);
    }

    [Fact]
    public async Task Main_window_switches_logo_with_theme()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(BrandingTests).Assembly);
        await session.Dispatch(() =>
        {
            var window = new MainWindow();
            window.Show();
            try
            {
                Assert.NotNull(window.Icon);

                window.RequestedThemeVariant = ThemeVariant.Light;
                window.UpdateLayout();
                var light = window.FindControl<Image>("LightBrandLogo");
                var dark = window.FindControl<Image>("DarkBrandLogo");
                Assert.NotNull(light);
                Assert.NotNull(dark);
                Assert.True(light.IsVisible);
                Assert.False(dark.IsVisible);

                window.RequestedThemeVariant = ThemeVariant.Dark;
                window.UpdateLayout();
                Assert.False(light.IsVisible);
                Assert.True(dark.IsVisible);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Home_banner_switches_with_theme()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(BrandingTests).Assembly);
        await session.Dispatch(() =>
        {
            var shell = new MainWindowViewModel(new FakePreviewService());
            var view = new HomeView { DataContext = shell.Home };
            var window = new Window { Content = view, Width = 1100, Height = 700 };
            window.Show();
            try
            {
                window.RequestedThemeVariant = ThemeVariant.Light;
                window.UpdateLayout();
                var light = view.FindControl<Image>("LightBanner");
                var dark = view.FindControl<Image>("DarkBanner");
                Assert.NotNull(light);
                Assert.NotNull(dark);
                Assert.True(light.IsVisible);
                Assert.False(dark.IsVisible);

                window.RequestedThemeVariant = ThemeVariant.Dark;
                window.UpdateLayout();
                Assert.False(light.IsVisible);
                Assert.True(dark.IsVisible);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }
}
