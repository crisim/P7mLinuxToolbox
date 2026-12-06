// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
using Ellipse = Avalonia.Controls.Shapes.Ellipse;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.ViewModels;
using P7mLinuxToolbox.Gui.Views;

namespace P7mLinuxToolbox.Tests;

/// <summary>The Sign page lists Config's saved PFX files and shows whether the selected file exists.</summary>
public sealed class SignPfxPresenceTests
{
    [Fact]
    public void Present_file_shows_ready_state()
    {
        using var _ = new UiCultureScope("en");
        var file = Path.GetTempFileName();
        try
        {
            var vm = CreateViewModel([new PfxProfile("manual", "Manual signer", file)]);

            Assert.NotNull(vm.SelectedPfxProfile);
            Assert.Equal(file, vm.PfxPath);
            Assert.Equal(PfxPresenceState.Present, vm.PfxPresence);
            Assert.True(vm.IsPfxPresent);
            Assert.False(vm.IsPfxAbsent);
            Assert.True(vm.ShowPfxPresence);
            Assert.Equal("Ready to sign", vm.PfxPresenceMessage);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void Missing_file_shows_not_found_instruction()
    {
        using var _ = new UiCultureScope("en");
        var missing = Path.Combine(Path.GetTempPath(), $"p7m-missing-{Guid.NewGuid():N}.pfx");
        var vm = CreateViewModel([new PfxProfile("manual", "Manual signer", missing)]);

        Assert.Equal(PfxPresenceState.Absent, vm.PfxPresence);
        Assert.True(vm.IsPfxAbsent);
        Assert.False(vm.IsPfxPresent);
        var message = vm.PfxPresenceMessage;
        Assert.Contains("Manual signer", message, StringComparison.Ordinal);
        Assert.Contains("was not found", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Selection_change_updates_path_and_presence()
    {
        using var _ = new UiCultureScope("en");
        var file = Path.GetTempFileName();
        var missing = Path.Combine(Path.GetTempPath(), $"p7m-missing-{Guid.NewGuid():N}.pfx");
        try
        {
            var vm = CreateViewModel(
            [
                new PfxProfile("present", "Present file", file),
                new PfxProfile("absent", "Absent file", missing)
            ]);

            vm.SelectedPfxProfile = vm.AvailablePfxFiles.First(p => p.Id == "absent");
            Assert.Equal(missing, vm.PfxPath);
            Assert.Equal(PfxPresenceState.Absent, vm.PfxPresence);

            vm.SelectedPfxProfile = vm.AvailablePfxFiles.First(p => p.Id == "present");
            Assert.Equal(file, vm.PfxPath);
            Assert.Equal(PfxPresenceState.Present, vm.PfxPresence);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void Manual_path_matching_a_saved_file_selects_it()
    {
        using var _ = new UiCultureScope("en");
        var file = Path.GetTempFileName();
        var other = Path.GetTempFileName();
        try
        {
            var vm = CreateViewModel(
            [
                new PfxProfile("first", "First file", file),
                new PfxProfile("second", "Second file", other)
            ]);
            vm.SelectedPfxProfile = vm.AvailablePfxFiles[0];
            Assert.Equal(PfxPresenceState.Present, vm.PfxPresence);

            vm.PfxPath = other;

            Assert.Same(vm.AvailablePfxFiles[1], vm.SelectedPfxProfile);
            Assert.Equal(PfxPresenceState.Present, vm.PfxPresence);
        }
        finally
        {
            File.Delete(file);
            File.Delete(other);
        }
    }

    [Fact]
    public void Deleted_file_turns_absent_on_refresh()
    {
        using var _ = new UiCultureScope("en");
        var file = Path.GetTempFileName();
        var vm = CreateViewModel([new PfxProfile("manual", "Manual signer", file)]);
        Assert.Equal(PfxPresenceState.Present, vm.PfxPresence);

        File.Delete(file);
        vm.RefreshPfxPresenceCommand.Execute(null);

        Assert.Equal(PfxPresenceState.Absent, vm.PfxPresence);
    }

    [Fact]
    public void No_saved_files_hides_combo_hint_and_presence()
    {
        using var _ = new UiCultureScope("en");
        var vm = CreateViewModel();

        Assert.False(vm.HasSavedPfxFiles);
        Assert.Null(vm.SelectedPfxProfile);
        Assert.Equal(PfxPresenceState.Unknown, vm.PfxPresence);
        Assert.False(vm.ShowPfxPresence);
        Assert.Equal(string.Empty, vm.PfxPresenceMessage);
    }

    [Fact]
    public void Saved_file_appears_on_sign_after_config_shares_the_catalog()
    {
        using var _ = new UiCultureScope("en");
        var root = Path.Combine(Path.GetTempPath(), $"p7m-sign-pfx-{Guid.NewGuid():N}");
        var profilesPath = Path.Combine(root, "signing-profiles.json");
        Directory.CreateDirectory(root);
        var file = Path.GetTempFileName();
        try
        {
            var shell = new MainWindowViewModel(
                new FakePreviewService(),
                signingProfilesPath: profilesPath);
            shell.ConfigView.SigningProfiles.PfxFiles.Add(
                new PfxProfile("manual", "Manual signer", file));
            shell.ShowSign();

            Assert.Equal("Manual signer", Assert.Single(shell.Sign.AvailablePfxFiles).Name);
            Assert.Equal(file, shell.Sign.PfxPath);
            Assert.Equal(PfxPresenceState.Present, shell.Sign.PfxPresence);
        }
        finally
        {
            File.Delete(file);
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Presence_text_follows_language_switch()
    {
        using var _ = new UiCultureScope("en");
        var missing = Path.Combine(Path.GetTempPath(), $"p7m-missing-{Guid.NewGuid():N}.pfx");
        var root = Path.Combine(Path.GetTempPath(), $"p7m-sign-pfx-lang-{Guid.NewGuid():N}");
        var profilesPath = Path.Combine(root, "signing-profiles.json");
        Directory.CreateDirectory(root);
        try
        {
            var shell = new MainWindowViewModel(
                new FakePreviewService(),
                signingProfilesPath: profilesPath);
            shell.ConfigView.SigningProfiles.PfxFiles.Add(
                new PfxProfile("manual", "Manual signer", missing));
            shell.ShowSign();
            Assert.Contains("was not found", shell.Sign.PfxPresenceMessage, StringComparison.Ordinal);

            shell.ConfigView.SelectedLanguage = "it";

            Assert.Contains("non trovato", shell.Sign.PfxPresenceMessage, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Sign_view_binds_the_pfx_combo_and_green_indicator()
    {
        using var _ = new UiCultureScope("en");
        var file = Path.GetTempFileName();
        try
        {
            var vm = CreateViewModel([new PfxProfile("manual", "Manual signer", file)]);

            var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(SignPfxPresenceTests).Assembly);
            await session.Dispatch(() =>
            {
                var view = new SignView { DataContext = vm };
                var window = new Window { Content = view, Width = 1100, Height = 700 };
                window.Show();
                try
                {
                    window.UpdateLayout();
                    var combo = view.FindControl<ComboBox>("SavedPfxBox");
                    Assert.NotNull(combo);
                    Assert.Equal(1, combo.ItemCount);
                    Assert.Same(vm.SelectedPfxProfile, combo.SelectedItem);

                    var present = view.FindControl<Ellipse>("PfxPresentIndicator");
                    var absent = view.FindControl<Ellipse>("PfxAbsentIndicator");
                    Assert.NotNull(present);
                    Assert.NotNull(absent);
                    Assert.True(present.IsVisible);
                    Assert.False(absent.IsVisible);
                }
                finally
                {
                    window.Close();
                }
            }, CancellationToken.None);
        }
        finally
        {
            File.Delete(file);
        }
    }

    private static SignViewModel CreateViewModel(IReadOnlyList<PfxProfile>? files = null)
    {
        var catalog = SigningProfileCatalog.CreateDefault();
        if (files is not null)
            catalog.PfxFiles.AddRange(files);
        return new SignViewModel(
            new UiStrings(),
            new ToolConfig(),
            new FakePreviewService(),
            signingProfiles: catalog);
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
