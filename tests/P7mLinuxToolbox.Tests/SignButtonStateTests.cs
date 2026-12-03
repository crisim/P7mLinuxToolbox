// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text;
using Avalonia.Controls;
using Avalonia.Headless;
using P7mLinuxToolbox.Gui.ViewModels;
using P7mLinuxToolbox.Gui.Views;

namespace P7mLinuxToolbox.Tests;

/// <summary>Task 17: the Sign button enables/disables with the image-source validation, through the real view bindings.</summary>
public sealed class SignButtonStateTests
{
    [Fact]
    public async Task Sign_button_disables_until_file_image_picked()
    {
        using var _ = new UiCultureScope("en");
        var png = Path.Combine(Path.GetTempPath(), $"p7m-img-{Guid.NewGuid():N}.png");
        await File.WriteAllBytesAsync(png, Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="));
        try
        {
            var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService())
            {
                SelectedFormat = DocumentFormat.Pades
            };
            await vm.LoadDocumentAsync(MinimalPdf(), "doc.pdf");

            var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(SignButtonStateTests).Assembly);
            await session.Dispatch(() =>
            {
                var view = new SignView { DataContext = vm };
                var window = new Window { Content = view, Width = 1100, Height = 700 };
                window.Show();
                try
                {
                    var button = view.FindControl<Button>("SignButton");
                    Assert.NotNull(button);
                    Assert.True(button.IsEnabled);

                    vm.AddBox(10, 10, 100, 50);
                    vm.SelectedImageSource = vm.AvailableImageSources.First(m => m.Id == SignViewModel.ImageSourceFileId);
                    Assert.False(button.IsEnabled);

                    vm.ImagePath = png;
                    Assert.True(button.IsEnabled);

                    vm.ImagePath = string.Empty;
                    Assert.False(button.IsEnabled);
                }
                finally
                {
                    window.Close();
                }
            }, CancellationToken.None);
        }
        finally
        {
            File.Delete(png);
        }
    }

    private static byte[] MinimalPdf()
    {
        var sb = new StringBuilder();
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
        return Encoding.ASCII.GetBytes(sb.ToString());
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
