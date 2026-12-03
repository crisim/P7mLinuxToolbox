// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text;
using P7mLinuxToolbox.Gui.Services;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

/// <summary>Task 17: placement mutual-exclusion rules (fields vs drawn boxes).</summary>
public sealed class PlacementRulesTests
{
    [Fact]
    public async Task Pdf_without_fields_hides_field_selector_and_allows_drawing()
    {
        using var _ = new UiCultureScope("en");
        var vm = NewVm();

        await vm.LoadDocumentAutoAsync(MakeMinimalPdf(), "doc.pdf");

        Assert.False(vm.HasFields);
        Assert.Empty(vm.AvailableFields);
        Assert.Empty(vm.FieldLayouts);
        Assert.True(vm.CanDrawBox);
        Assert.True(vm.CanSelectField);
        Assert.False(vm.HasBoxes);
    }

    [Fact]
    public async Task Pdf_with_field_shows_selector_and_blocks_drawing_while_selected()
    {
        using var _ = new UiCultureScope("en");
        var vm = NewVm();

        await vm.LoadDocumentAutoAsync(MakePdfWithEmptySigField("SignHere"), "doc.pdf");

        Assert.True(vm.HasFields);
        Assert.Equal(["SignHere"], vm.AvailableFields);
        var layout = Assert.Single(vm.FieldLayouts);
        Assert.Equal("SignHere", layout.Name);
        Assert.Equal(1, layout.Page);
        Assert.Equal(50, layout.X);
        Assert.Equal(50, layout.Y);
        Assert.Equal(200, layout.Width);
        Assert.Equal(70, layout.Height);
        Assert.True(vm.CanDrawBox);

        vm.SelectedField = "SignHere";

        Assert.False(vm.CanDrawBox);
        Assert.Null(vm.AddBox(10, 10, 100, 50));

        vm.SelectedField = null;

        Assert.True(vm.CanDrawBox);
        Assert.NotNull(vm.AddBox(10, 10, 100, 50));
    }

    [Fact]
    public async Task Drawn_box_blocks_field_selection_and_new_boxes_until_deleted()
    {
        using var _ = new UiCultureScope("en");
        var vm = NewVm();

        await vm.LoadDocumentAutoAsync(MakePdfWithEmptySigField("SignHere"), "doc.pdf");
        var box = vm.AddBox(10, 10, 100, 50);
        Assert.NotNull(box);

        Assert.True(vm.HasBoxes);
        Assert.False(vm.CanSelectField);
        Assert.False(vm.CanDrawBox);
        Assert.Null(vm.AddBox(200, 200, 50, 50));
        Assert.True(vm.RemoveSelectedBoxCommand.CanExecute(null));

        vm.SelectBox(box);
        vm.RemoveSelectedBoxCommand.Execute(null);

        Assert.False(vm.HasBoxes);
        Assert.True(vm.CanSelectField);
        Assert.True(vm.CanDrawBox);
        Assert.False(vm.RemoveSelectedBoxCommand.CanExecute(null));

        // Field selection works again after deletion.
        vm.SelectedField = "SignHere";
        Assert.Equal("SignHere", vm.SelectedField);
    }

    [Fact]
    public async Task Loading_fits_width_and_resize_refits()
    {
        using var _ = new UiCultureScope("en");
        var vm = NewVm();

        await vm.LoadDocumentAutoAsync(MakeMinimalPdf(), "doc.pdf");

        Assert.Equal(100, vm.ZoomPercent);
        Assert.True(vm.IsFitWidthMode);

        await vm.OnViewportChangedAsync(200, 500);

        Assert.Equal(200, vm.ZoomPercent);
        Assert.Equal("200%", vm.ZoomLabel);

        await vm.OnViewportChangedAsync(300, 500);

        Assert.Equal(300, vm.ZoomPercent);
    }

    [Fact]
    public async Task Manual_zoom_ignores_resize_and_fit_page_uses_min_ratio()
    {
        using var _ = new UiCultureScope("en");
        var vm = NewVm();

        await vm.LoadDocumentAutoAsync(MakeMinimalPdf(), "doc.pdf");
        await vm.OnViewportChangedAsync(200, 500);
        Assert.Equal(200, vm.ZoomPercent);

        await vm.SetZoomAsync(150, SignZoomMode.Manual);

        Assert.Equal(150, vm.ZoomPercent);
        Assert.False(vm.IsFitWidthMode);
        Assert.False(vm.IsFitPageMode);

        await vm.OnViewportChangedAsync(400, 900);
        Assert.Equal(150, vm.ZoomPercent);

        await vm.SetZoomAsync(150, SignZoomMode.FitPage);

        Assert.True(vm.IsFitPageMode);
        Assert.Equal(400, vm.ZoomPercent);
    }

    [Fact]
    public async Task Invisible_pades_sign_needs_confirmation_until_box_or_field()
    {
        using var _ = new UiCultureScope("en");
        var vm = NewVm();

        await vm.LoadDocumentAutoAsync(MakeMinimalPdf(), "doc.pdf");

        Assert.True(vm.NeedsInvisibleSignatureConfirm);

        vm.AddBox(10, 10, 100, 50);
        Assert.False(vm.NeedsInvisibleSignatureConfirm);

        vm.RemoveSelectedBox();
        Assert.True(vm.NeedsInvisibleSignatureConfirm);

        vm.SelectedFormat = DocumentFormat.Cades;
        Assert.False(vm.NeedsInvisibleSignatureConfirm);
    }

    [Fact]
    public async Task Selecting_field_navigates_to_its_page()
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService(), fieldLayouts: new SecondPageFieldLayouts());

        await vm.LoadDocumentAutoAsync(MakePdfWithEmptySigField("SignHere"), "doc.pdf");
        Assert.Equal(1, vm.CurrentPage);

        vm.SelectedField = "SignHere";
        Assert.True(await vm.GoToFieldPageAsync());
        Assert.Equal(2, vm.CurrentPage);

        Assert.False(await vm.GoToFieldPageAsync());

        vm.SelectedField = null;
        Assert.False(await vm.GoToFieldPageAsync());
    }

    [Fact]
    public async Task Fields_are_ordered_top_to_bottom_on_the_same_page()
    {
        using var _ = new UiCultureScope("en");
        var vm = NewVm();

        // Signature2 sits above Signature1 in the PDF.
        await vm.LoadDocumentAutoAsync(MakePdfWithTwoEmptySigFields("Signature1", "Signature2"), "doc.pdf");

        Assert.Equal(["Signature2", "Signature1"], vm.AvailableFields);
    }

    [Fact]
    public async Task Fields_are_ordered_by_page_first()
    {
        using var _ = new UiCultureScope("en");
        var vm = NewVm();

        await vm.LoadDocumentAutoAsync(MakePdfWithFieldsOnPages([(3, "A_Third"), (1, "Z_First"), (2, "M_Second")], 3), "doc.pdf");

        Assert.Equal(["Z_First", "M_Second", "A_Third"], vm.AvailableFields);
    }

    private static SignViewModel NewVm() => new(new UiStrings(), new ToolConfig(), new FakePreviewService());

    private sealed class SecondPageFieldLayouts : IPdfFieldLayoutService
    {
        public IReadOnlyList<SignatureFieldLayout> GetLayouts(byte[] pdfDocument, IReadOnlyList<string> emptyFieldNames) =>
            emptyFieldNames.Contains("SignHere")
                ? [new SignatureFieldLayout("SignHere", 2, 50, 600, 200, 70)]
                : [];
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

    private static byte[] MakePdfWithTwoEmptySigFields(string lower, string upper)
    {
        var sb = new StringBuilder();
        var offsets = new List<int>();
        sb.Append("%PDF-1.4\n");
        void Obj(int id, string body) { offsets.Add(sb.Length); sb.Append($"{id} 0 obj\n{body}\nendobj\n"); }
        Obj(1, "<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [4 0 R 5 0 R] /SigFlags 3 >> >>");
        Obj(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Annots [4 0 R 5 0 R] >>");
        Obj(4, $"<< /Type /Annot /Subtype /Widget /FT /Sig /T ({lower}) /Rect [50 50 250 120] /P 3 0 R >>");
        Obj(5, $"<< /Type /Annot /Subtype /Widget /FT /Sig /T ({upper}) /Rect [50 400 250 470] /P 3 0 R >>");
        var xref = sb.Length;
        sb.Append($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private static byte[] MakePdfWithFieldsOnPages(IReadOnlyList<(int Page, string Name)> fields, int pageCount)
    {
        var sb = new StringBuilder();
        var offsets = new List<int>();
        sb.Append("%PDF-1.4\n");
        void Obj(int id, string body) { offsets.Add(sb.Length); sb.Append($"{id} 0 obj\n{body}\nendobj\n"); }
        var kids = string.Join(" ", Enumerable.Range(3, pageCount).Select(id => $"{id} 0 R"));
        var fieldIds = new Dictionary<int, int>();
        var nextId = 3 + pageCount;
        foreach (var (page, _) in fields)
            fieldIds.TryAdd(page, nextId++);
        Obj(1, $"<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [{string.Join(" ", fieldIds.Values.Select(id => $"{id} 0 R"))}] /SigFlags 3 >> >>");
        Obj(2, $"<< /Type /Pages /Kids [{kids}] /Count {pageCount} >>");
        for (var page = 1; page <= pageCount; page++)
        {
            var annots = fieldIds.TryGetValue(page, out var fieldId) ? $" /Annots [{fieldId} 0 R]" : string.Empty;
            Obj(2 + page, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842]{annots} >>");
        }
        foreach (var (page, name) in fields)
            Obj(fieldIds[page], $"<< /Type /Annot /Subtype /Widget /FT /Sig /T ({name}) /Rect [50 50 250 120] /P {2 + page} 0 R >>");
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
