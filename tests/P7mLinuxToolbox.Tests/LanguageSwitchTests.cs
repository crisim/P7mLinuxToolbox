// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

/// <summary>Language switching must refresh every localized select, not just live-bound labels.</summary>
public sealed class LanguageSwitchTests
{
    [Fact]
    public void Switching_languages_refreshes_all_selects()
    {
        using var _ = new UiCultureScope("en");
        var shell = new MainWindowViewModel(new FakePreviewService());
        shell.ShowConfig();
        shell.ConfigView.SelectedLanguage = "it";

        Assert.Equal("Annulla", shell.Strings.Cancel);
        Assert.Equal("Tema scuro", shell.Strings.ThemeDark);
        Assert.Equal("Token hardware (PKCS#11)", shell.Sign.AvailableMethods[0].DisplayName);
        Assert.Equal("File certificato (.pfx)", shell.Sign.AvailableMethods[1].DisplayName);
        Assert.Equal("Nessuna immagine", shell.Sign.AvailableImageSources[0].DisplayName);
        Assert.Equal("Immagine da file", shell.Sign.AvailableImageSources[1].DisplayName);
        Assert.Equal("Firma a mano", shell.Sign.AvailableImageSources[2].DisplayName);
        Assert.Equal("Firma base, senza marca temporale", shell.Sign.AvailableLevels[0].Description);

        shell.ConfigView.SelectedLanguage = "en";

        Assert.Equal("Cancel", shell.Strings.Cancel);
        Assert.Equal("Dark theme", shell.Strings.ThemeDark);
        Assert.Equal("Hardware token (PKCS#11)", shell.Sign.AvailableMethods[0].DisplayName);
        Assert.Equal("No image", shell.Sign.AvailableImageSources[0].DisplayName);
        Assert.Equal("Basic signature, no timestamp", shell.Sign.AvailableLevels[0].Description);
    }

    [Fact]
    public void Language_switch_persists_process_wide_for_later_flows()
    {
        using var _ = new UiCultureScope("en");
        var shell = new MainWindowViewModel(new FakePreviewService());
        shell.ShowConfig();
        try
        {
            shell.ConfigView.SelectedLanguage = "it";

            // Fresh dispatcher messages/threads fall back to the process defaults, not the
            // AsyncLocal flow culture: without persisting them, views created later come up English.
            Assert.Equal("it", System.Globalization.CultureInfo.DefaultThreadCurrentUICulture?.Name);
            Assert.Equal("it", System.Globalization.CultureInfo.DefaultThreadCurrentCulture?.Name);
        }
        finally
        {
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en");
            System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en");
        }
    }

    [Fact]
    public void Level_selection_survives_language_switch()
    {
        using var _ = new UiCultureScope("en");
        var shell = new MainWindowViewModel(new FakePreviewService());
        shell.ShowConfig();

        shell.Sign.SelectedLevel = shell.Sign.AvailableLevels.First(l => l.Level == AdesLevel.LongTermLt);
        shell.ConfigView.SelectedLanguage = "it";

        Assert.Equal(AdesLevel.LongTermLt, shell.Sign.SelectedLevel?.Level);
        Assert.Equal("B-LT", Assert.Single(shell.Sign.AvailableLevels, l => l.Level == shell.Sign.SelectedLevel!.Level).Code);
        Assert.Contains("Lungo termine", shell.Sign.AvailableLevels[2].Description, StringComparison.OrdinalIgnoreCase);

        shell.ConfigView.SelectedLanguage = "en";

        Assert.Equal(AdesLevel.LongTermLt, shell.Sign.SelectedLevel?.Level);
        Assert.Contains("Long-term", shell.Sign.AvailableLevels[2].Description, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Late_null_writeback_after_rebuild_does_not_clear_selection()
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());
        vm.SelectedLevel = vm.AvailableLevels.First(l => l.Level == AdesLevel.LongTermLt);

        // What the ComboBox does on ItemsSource replace: clear SelectedItem, then read back.
        vm.RefreshLevels();
        vm.SelectedLevel = null;

        Assert.Equal(AdesLevel.LongTermLt, vm.SelectedLevel?.Level);
    }

    [Fact]
    public async Task Sign_with_unconfigured_method_fails_before_handwriting_prompt()
    {
        using var _ = new UiCultureScope("en");
        var dir = Path.Combine(Path.GetTempPath(), $"p7m-credorder-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            var input = Path.Combine(dir, "doc.pdf");
            var output = Path.Combine(dir, "doc.signed.pdf");
            await File.WriteAllBytesAsync(input, MinimalPdf());

            // PKCS#11 selected but no library configured: must fail without asking for handwriting.
            var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());
            await vm.LoadDocumentAsync(await File.ReadAllBytesAsync(input), input);
            vm.AddBox(10, 10, 100, 50);
            vm.SelectedImageSource = vm.AvailableImageSources.First(m => m.Id == SignViewModel.ImageSourceHandwrittenId);
            var prompted = false;
            vm.HandwritingPrompt = () =>
            {
                prompted = true;
                return Task.FromResult<byte[]?>(null);
            };

            Assert.False(await vm.SignAsync(input, output));
            Assert.False(prompted);
            Assert.False(File.Exists(output));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static byte[] MinimalPdf()
    {
        var sb = new System.Text.StringBuilder();
        var offsets = new List<int>();
        sb.Append("%PDF-1.4\n");
        void Obj(int id, string body) { offsets.Add(sb.Length); sb.Append($"{id} 0 obj\n{body}\nendobj\n"); }
        Obj(1, "<< /Type /Catalog /Pages 2 0 R >>");
        Obj(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] >>");
        var xref = sb.Length;
        sb.Append($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return System.Text.Encoding.ASCII.GetBytes(sb.ToString());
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
