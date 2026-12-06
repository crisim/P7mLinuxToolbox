// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
using Ellipse = Avalonia.Controls.Shapes.Ellipse;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.Services;
using P7mLinuxToolbox.Gui.ViewModels;
using P7mLinuxToolbox.Gui.Views;

namespace P7mLinuxToolbox.Tests;

/// <summary>The Sign page lists Config's saved cards and shows whether the selected card is present.</summary>
public sealed class SignCardPresenceTests
{
    [Fact]
    public async Task Present_card_shows_ready_state()
    {
        using var _ = new UiCultureScope("en");
        var reader = new FakeSmartCardReader();
        reader.Cards.Add(new DetectedSmartCard("Reader A", "3B8D8001"));
        var vm = CreateViewModel(
            reader: reader,
            cards: [new SmartCardProfile("3B8D8001", "Corporate card", "/usr/lib/opensc-pkcs11.so")]);

        await vm.RefreshCardPresenceAsync();

        Assert.NotNull(vm.SelectedCard);
        Assert.Equal(CardPresenceState.Present, vm.CardPresence);
        Assert.True(vm.IsCardPresent);
        Assert.False(vm.IsCardAbsent);
        Assert.True(vm.ShowCardPresence);
        Assert.Equal("Ready to sign", vm.CardPresenceMessage);
    }

    [Fact]
    public async Task Missing_card_shows_insert_instruction()
    {
        using var _ = new UiCultureScope("en");
        var reader = new FakeSmartCardReader { ReaderCount = 1 };
        var vm = CreateViewModel(
            reader: reader,
            cards: [new SmartCardProfile("3B8D8001", "Corporate card", "/usr/lib/opensc-pkcs11.so")]);

        await vm.RefreshCardPresenceAsync();

        Assert.Equal(CardPresenceState.Absent, vm.CardPresence);
        Assert.True(vm.IsCardAbsent);
        Assert.False(vm.IsCardPresent);
        var message = vm.CardPresenceMessage;
        Assert.Contains("Corporate card", message, StringComparison.Ordinal);
        Assert.Contains("Insert the card", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Software_token_matches_its_synthetic_atr()
    {
        using var _ = new UiCultureScope("en");
        var token = new DetectedSoftwareToken(
            "/usr/lib/softhsm/libsofthsm2.so", 42, "P7mTest", "SoftHSM", "softHSM", "1234");
        var scanner = new FakeTokenScanner();
        scanner.Tokens.Add(token);
        var vm = CreateViewModel(
            scanner: scanner,
            cards: [new SmartCardProfile(SoftwareTokenIdentity.SyntheticAtr(token), "SoftHSM test", "/usr/lib/softhsm/libsofthsm2.so")]);

        await vm.RefreshCardPresenceAsync();

        Assert.Equal(CardPresenceState.Present, vm.CardPresence);
        Assert.Equal("/usr/lib/softhsm/libsofthsm2.so", Assert.Single(scanner.Tokens).ModulePath);
    }

    [Fact]
    public void Signing_uses_the_selected_card_profile_driver()
    {
        using var _ = new UiCultureScope("en");
        var config = new ToolConfig { LibraryPath = "/stale/driver.so" };
        var catalog = SigningProfileCatalog.CreateDefault();
        catalog.Cards.Add(new SmartCardProfile("3B8D8001", "Corporate card", "/profile/driver.so"));
        var vm = new SignViewModel(new UiStrings(), config, new FakePreviewService(), signingProfiles: catalog);

        // The profile driver wins over the configured library for signing ...
        Assert.Equal("/profile/driver.so", vm.SigningLibraryPath);

        // ... and stays authoritative even if the shared config changes afterwards.
        config.LibraryPath = "/other/driver.so";
        Assert.Equal("/profile/driver.so", vm.SigningLibraryPath);

        // Without a selected card the configured library is the fallback.
        vm.SelectedCard = null;
        Assert.Equal("/other/driver.so", vm.SigningLibraryPath);
    }

    [Fact]
    public async Task Selection_change_reuses_the_last_scan_without_rescanning()
    {
        using var _ = new UiCultureScope("en");
        var reader = new FakeSmartCardReader();
        reader.Cards.Add(new DetectedSmartCard("Reader A", "3B8D8002"));
        var vm = CreateViewModel(
            reader: reader,
            cards:
            [
                new SmartCardProfile("3B8D8001", "Old card", "/driver-a.so"),
                new SmartCardProfile("3B8D8002", "Current card", "/driver-b.so")
            ]);

        await vm.RefreshCardPresenceAsync();
        vm.SelectedCard = vm.AvailableCards.First(c => c.Atr == "3B8D8002");
        Assert.Equal(CardPresenceState.Present, vm.CardPresence);
        Assert.Equal("/driver-b.so", vm.LibraryPath);

        vm.SelectedCard = vm.AvailableCards.First(c => c.Atr == "3B8D8001");
        Assert.Equal(CardPresenceState.Absent, vm.CardPresence);
        Assert.Equal("/driver-a.so", vm.LibraryPath);
    }

    [Fact]
    public async Task No_reader_or_scanner_reports_unavailable()
    {
        using var _ = new UiCultureScope("en");
        var vm = CreateViewModel(
            cards: [new SmartCardProfile("3B8D8001", "Corporate card", "/driver.so")]);

        await vm.RefreshCardPresenceAsync();

        Assert.Equal(CardPresenceState.Unavailable, vm.CardPresence);
        Assert.True(vm.IsCardPresenceUnknown);
        Assert.Equal(vm.Strings.SignCardUnavailable, vm.CardPresenceMessage);
    }

    [Fact]
    public async Task Saved_card_appears_on_sign_after_config_shares_the_catalog()
    {
        using var _ = new UiCultureScope("en");
        var root = Path.Combine(Path.GetTempPath(), $"p7m-sign-cards-{Guid.NewGuid():N}");
        var profilesPath = Path.Combine(root, "signing-profiles.json");
        Directory.CreateDirectory(root);
        try
        {
            var reader = new FakeSmartCardReader();
            reader.Cards.Add(new DetectedSmartCard("Reader A", "3B8D8001"));
            var shell = new MainWindowViewModel(
                new FakePreviewService(),
                signingProfilesPath: profilesPath,
                smartCardReader: reader);

            shell.ConfigView.SigningProfiles.Cards.Add(
                new SmartCardProfile("3B8D8001", "Corporate card", "/usr/lib/opensc-pkcs11.so"));
            shell.ShowSign();
            await shell.Sign.RefreshCardPresenceAsync();

            Assert.Equal("Corporate card", Assert.Single(shell.Sign.AvailableCards).Name);
            Assert.Equal(CardPresenceState.Present, shell.Sign.CardPresence);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Presence_text_follows_language_switch()
    {
        using var _ = new UiCultureScope("en");
        var root = Path.Combine(Path.GetTempPath(), $"p7m-sign-lang-{Guid.NewGuid():N}");
        var profilesPath = Path.Combine(root, "signing-profiles.json");
        Directory.CreateDirectory(root);
        try
        {
            var reader = new FakeSmartCardReader();
            reader.Cards.Add(new DetectedSmartCard("Reader A", "3B8D8001"));
            var shell = new MainWindowViewModel(
                new FakePreviewService(),
                signingProfilesPath: profilesPath,
                smartCardReader: reader);
            shell.ConfigView.SigningProfiles.Cards.Add(
                new SmartCardProfile("3B8D8001", "Corporate card", "/usr/lib/opensc-pkcs11.so"));
            shell.ShowSign();
            await shell.Sign.RefreshCardPresenceAsync();
            Assert.Equal("Ready to sign", shell.Sign.CardPresenceMessage);

            shell.ConfigView.SelectedLanguage = "it";

            Assert.Equal("Pronto per la firma", shell.Sign.CardPresenceMessage);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Sign_view_binds_the_card_combo_and_green_indicator()
    {
        using var _ = new UiCultureScope("en");
        var reader = new FakeSmartCardReader();
        reader.Cards.Add(new DetectedSmartCard("Reader A", "3B8D8001"));
        var vm = CreateViewModel(
            reader: reader,
            cards: [new SmartCardProfile("3B8D8001", "Corporate card", "/usr/lib/opensc-pkcs11.so")]);
        await vm.RefreshCardPresenceAsync();

        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(SignCardPresenceTests).Assembly);
        await session.Dispatch(() =>
        {
            var view = new SignView { DataContext = vm };
            var window = new Window { Content = view, Width = 1100, Height = 700 };
            window.Show();
            try
            {
                window.UpdateLayout();
                var combo = view.FindControl<ComboBox>("SavedCardBox");
                Assert.NotNull(combo);
                Assert.Equal(1, combo.ItemCount);
                Assert.Same(vm.SelectedCard, combo.SelectedItem);

                var present = view.FindControl<Ellipse>("CardPresentIndicator");
                var absent = view.FindControl<Ellipse>("CardAbsentIndicator");
                Assert.NotNull(present);
                Assert.NotNull(absent);
                Assert.True(present.IsVisible);
                Assert.False(absent.IsVisible);

                var libraryBox = view.FindControl<TextBox>("LibraryPathBox");
                Assert.NotNull(libraryBox);
                Assert.True(libraryBox.IsReadOnly);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    private static SignViewModel CreateViewModel(
        ISmartCardReaderService? reader = null,
        IPkcs11TokenScanner? scanner = null,
        IReadOnlyList<SmartCardProfile>? cards = null)
    {
        var catalog = SigningProfileCatalog.CreateDefault();
        if (cards is not null)
            catalog.Cards.AddRange(cards);
        return new SignViewModel(
            new UiStrings(),
            new ToolConfig(),
            new FakePreviewService(),
            signingProfiles: catalog,
            smartCardReader: reader,
            tokenScanner: scanner);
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
