// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using System.Text;
using P7mLinuxToolbox.Gui.Services;
using P7mLinuxToolbox.Gui.ViewModels;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

internal sealed class FakePreviewService : IPdfPreviewService
{
    public int GetPageCount(byte[] pdfDocument) => 3;

    public ValueTask<PdfBitmap> RenderPageAsync(byte[] pdfDocument, int pageIndex, double scaleFactor, CancellationToken cancellationToken = default)
    {
        var width = 100;
        var height = 140;
        var bytes = new byte[width * height * 4];
        for (var i = 0; i < bytes.Length; i += 4)
        {
            bytes[i] = 0x11;
            bytes[i + 1] = 0x22;
            bytes[i + 2] = 0x33;
            bytes[i + 3] = 0xFF;
        }
        return ValueTask.FromResult(new PdfBitmap(width, height, bytes, scaleFactor));
    }
}

public sealed class GuiViewModelTests
{
    [Fact]
    public async Task Load_pdf_renders_first_page_and_lists_fields()
    {
        using var _ = new UiCultureScope("en");
        var vm = new MainWindowViewModel(new FakePreviewService()) { SelectedFormat = DocumentFormat.Pades };
        Assert.Equal("en", vm.SelectedLanguage);
        Assert.Empty(vm.Boxes);

        await vm.LoadDocumentAsync(MakePdfWithEmptySigField("FormA"), "form.pdf");

        Assert.Equal(3, vm.PageCount);
        Assert.Equal(1, vm.CurrentPage);
        Assert.NotNull(vm.PageImage);
        Assert.Equal(100, vm.PageImage.WidthPixels);
        Assert.Equal(["FormA"], vm.AvailableFields);
        Assert.True(vm.HasDocument);
    }

    [Fact]
    public async Task Language_switch_refreshes_labels()
    {
        using var _ = new UiCultureScope("en");
        var vm = new MainWindowViewModel(new FakePreviewService());
        Assert.Equal("Language", vm.Strings.LanguageLabel);

        vm.SelectedLanguage = "it";

        Assert.Equal(CultureInfo.GetCultureInfo("it"), CultureInfo.CurrentUICulture);
        Assert.Equal("Lingua", vm.Strings.LanguageLabel);

        vm.SelectedLanguage = "en";
        Assert.Equal("Language", vm.Strings.LanguageLabel);
    }

    [Fact]
    public async Task Box_placement_converts_coordinates_with_y_flip()
    {
        using var _ = new UiCultureScope("en");
        var vm = new MainWindowViewModel(new FakePreviewService()) { SelectedFormat = DocumentFormat.Pades };
        await vm.LoadDocumentAsync(MakeMinimalPdf(), "doc.pdf");

        // Canvas pixels -> PDF points (scale 2.0, height 140px).
        var (x, y) = vm.CanvasPixelsToPoints(20, 20);
        Assert.Equal(10, x);
        Assert.Equal(60, y);

        var box = vm.AddBox(10, 50, 30, 20);
        Assert.NotNull(box);
        Assert.True(box.IsSelected);

        // Points -> canvas pixels (Y flipped back).
        var (left, top, width, height) = vm.PointsToCanvasPixels(box);
        Assert.Equal(20, left);
        Assert.Equal(0, top);
        Assert.Equal(60, width);
        Assert.Equal(40, height);

        Assert.Null(vm.AddBox(1, 1, 0, 5));
        Assert.Single(vm.Boxes);
    }

    [Fact]
    public void Pad_strokes_and_box_selection_work()
    {
        var vm = new MainWindowViewModel(new FakePreviewService());
        var stroke = new PadStroke();
        stroke.Points.Add(new StrokePoint(1, 2));
        stroke.Points.Add(new StrokePoint(3, 4));
        vm.PadStrokes.Add(stroke);
        Assert.Single(vm.PadStrokes);
        Assert.Equal(2, vm.PadStrokes[0].Points.Count);
        Assert.False(vm.HasFreehandImage);

        var box = vm.AddBox(5, 5, 10, 10);
        Assert.NotNull(box);
        vm.SelectBox(null);
        Assert.False(box.IsSelected);
        Assert.True(vm.RemoveBox(box));
        Assert.Empty(vm.Boxes);
    }

    private sealed class UiCultureScope : IDisposable
    {
        private readonly CultureInfo _previous;
        public UiCultureScope(string culture) { _previous = CultureInfo.CurrentUICulture; CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture); }
        public void Dispose() => CultureInfo.CurrentUICulture = _previous;
    }

    private static byte[] MakeMinimalPdf()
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

    private static byte[] MakePdfWithEmptySigField(string fieldName)
    {
        var sb = new StringBuilder();
        var offsets = new List<int>();
        sb.Append("%PDF-1.4\n");
        void Obj(int id, string body) { offsets.Add(sb.Length); sb.Append($"{id} 0 obj\n{body}\nendobj\n"); }
        Obj(1, "<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [4 0 R] /SigFlags 3 >> >>");
        Obj(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Annots [4 0 R] >>");
        Obj(4, $"<< /Type /Annot /Subtype /Widget /FT /Sig /T ({fieldName}) /Rect [50 50 250 120] /P 3 0 R >>");
        var xref = sb.Length;
        sb.Append($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }
}
