// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using System.Text;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.Services;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

internal sealed class FakePreviewService : IPdfPreviewService
{
    public int GetPageCount(byte[] pdfDocument) => 3;

    public ValueTask<PdfBitmap> RenderPageAsync(byte[] pdfDocument, int pageIndex, double scaleFactor, CancellationToken cancellationToken = default)
    {
        // Scale-aware like the real renderer: page points stay constant across zooms.
        var width = Math.Max(1, (int)Math.Round(100 * scaleFactor));
        var height = Math.Max(1, (int)Math.Round(140 * scaleFactor));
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
    public void Shell_navigation_roundtrip_does_not_throw()
    {
        using var _ = new UiCultureScope("en");
        var shell = new MainWindowViewModel(new FakePreviewService());

        shell.ShowSign();
        shell.ShowVerify();
        shell.ShowExtract();
        shell.ShowConfig();
        shell.ShowSign();
        shell.ShowHome();

        Assert.IsType<HomeViewModel>(shell.CurrentView);
        Assert.False(shell.CanGoBack);
        Assert.Equal("Ready", shell.StatusMessage);
    }

    [Fact]
    public async Task Leaving_sign_resets_its_document_state()
    {
        using var _ = new UiCultureScope("en");
        var shell = new MainWindowViewModel(new FakePreviewService());
        shell.ShowSign();
        await shell.Sign.LoadDocumentAsync(MakeMinimalPdf(), "scan.pdf");
        shell.Sign.AddBox(10, 50, 30, 20);
        shell.Sign.ManualX = 99;

        shell.ShowHome();

        Assert.Equal(string.Empty, shell.Sign.InputPath);
        Assert.Equal(0, shell.Sign.PageCount);
        Assert.Null(shell.Sign.PageImage);
        Assert.Empty(shell.Sign.Boxes);
        Assert.Empty(shell.Sign.AvailableFields);
        Assert.Null(shell.Sign.SelectedField);
        Assert.False(shell.Sign.IsPlacingBox);
        Assert.Null(shell.Sign.FreehandPng);
        Assert.Equal(string.Empty, shell.Sign.ImagePath);
        Assert.Equal(SignViewModel.ImageSourceNoneId, shell.Sign.SelectedImageSource!.Id);
        Assert.False(shell.Sign.IsImageFileSource);
        Assert.Equal(40, shell.Sign.ManualX);
        Assert.False(shell.Sign.HasDocument);
        Assert.Equal(SignDocumentKind.None, shell.Sign.DocumentKind);
        Assert.False(shell.Sign.ShowSigningControls);
        Assert.False(shell.Sign.ShowPreview);
        Assert.False(shell.Sign.ShowPlacementControls);
        Assert.False(shell.Sign.ShowOpen);
        Assert.Equal("Ready", shell.Sign.StatusMessage);
    }

    [Fact]
    public async Task Leaving_verify_resets_its_form_and_report()
    {
        using var _ = new UiCultureScope("en");
        var shell = new MainWindowViewModel(new FakePreviewService());
        var missing = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.p7m");
        shell.ShowVerify();
        shell.Verify.InputPath = "scan.p7m";
        shell.Verify.TrustAnchorPath = "anchor.cer";
        Assert.Equal("CAdES", shell.Verify.DetectedMethod);

        await shell.Verify.VerifyAsync(missing);
        Assert.NotEmpty(shell.Verify.ReportLines);
        Assert.NotEqual("Ready", shell.Verify.StatusMessage);

        shell.ShowHome();

        Assert.Equal(string.Empty, shell.Verify.InputPath);
        Assert.Equal(string.Empty, shell.Verify.TrustAnchorPath);
        Assert.Equal(string.Empty, shell.Verify.DetectedMethod);
        Assert.Equal(string.Empty, shell.Verify.OverallIndication);
        Assert.Empty(shell.Verify.ReportLines);
        Assert.Equal("Ready", shell.Verify.StatusMessage);
    }

    [Fact]
    public async Task Leaving_extract_resets_its_form_and_status()
    {
        using var _ = new UiCultureScope("en");
        var shell = new MainWindowViewModel(new FakePreviewService());
        var missing = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.p7m");
        shell.ShowExtract();
        shell.Extract.InputPath = "document.p7m";

        await shell.Extract.ExtractAsync(missing, Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.bin"));
        Assert.NotEqual("Ready", shell.Extract.StatusMessage);

        shell.ShowHome();

        Assert.Equal(string.Empty, shell.Extract.InputPath);
        Assert.Equal("Ready", shell.Extract.StatusMessage);
    }

    [Fact]
    public void Shell_construction_defaults_ui_culture_to_english()
    {
        using var _ = new UiCultureScope("it");
        var shell = new MainWindowViewModel(new FakePreviewService());
        Assert.NotNull(shell.CurrentView);
        Assert.Equal("en", CultureInfo.CurrentUICulture.Name);
        Assert.Equal("en", CultureInfo.DefaultThreadCurrentUICulture?.Name);
    }

    [Fact]
    public void Shell_starts_on_home_and_navigates()
    {
        using var _ = new UiCultureScope("en");
        var shell = new MainWindowViewModel(new FakePreviewService());

        Assert.IsType<HomeViewModel>(shell.CurrentView);
        Assert.False(shell.CanGoBack);

        shell.ShowSign();
        Assert.IsType<SignViewModel>(shell.CurrentView);
        Assert.True(shell.CanGoBack);

        shell.ShowVerify();
        Assert.IsType<VerifyViewModel>(shell.CurrentView);

        shell.ShowExtract();
        Assert.IsType<ExtractViewModel>(shell.CurrentView);

        shell.ShowConfig();
        Assert.IsType<ConfigViewModel>(shell.CurrentView);

        shell.ShowHome();
        Assert.IsType<HomeViewModel>(shell.CurrentView);
        Assert.False(shell.CanGoBack);
    }

    [Fact]
    public async Task Sign_loads_pdf_renders_first_page_and_lists_fields()
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService())
        {
            SelectedFormat = DocumentFormat.Pades
        };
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
    public void Shell_language_switch_refreshes_labels()
    {
        using var _ = new UiCultureScope("en");
        var shell = new MainWindowViewModel();
        Assert.Equal("Language", shell.Strings.LanguageLabel);

        shell.SelectedLanguage = "it";

        Assert.Equal(CultureInfo.GetCultureInfo("it"), CultureInfo.CurrentUICulture);
        Assert.Equal("Lingua", shell.Strings.LanguageLabel);
        Assert.Equal("it", shell.ConfigView.SelectedLanguage);

        shell.SelectedLanguage = "en";
        Assert.Equal("Language", shell.Strings.LanguageLabel);
    }

    [Fact]
    public async Task Sign_box_placement_converts_coordinates_with_y_flip()
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService())
        {
            SelectedFormat = DocumentFormat.Pades
        };
        await vm.LoadDocumentAsync(MakeMinimalPdf(), "doc.pdf");
        await vm.SetZoomAsync(200, SignZoomMode.Manual);

        // Canvas pixels -> PDF points (scale 2.0, height 280px).
        var (x, y) = vm.CanvasPixelsToPoints(20, 20);
        Assert.Equal(10, x);
        Assert.Equal(130, y);

        var box = vm.AddBox(10, 50, 30, 20);
        Assert.NotNull(box);
        Assert.True(box.IsSelected);

        // Points -> canvas pixels (Y flipped back).
        var (left, top, width, height) = vm.PointsToCanvasPixels(box);
        Assert.Equal(20, left);
        Assert.Equal(140, top);
        Assert.Equal(60, width);
        Assert.Equal(40, height);

        Assert.Null(vm.AddBox(1, 1, 0, 5));
        Assert.Single(vm.Boxes);
    }

    [Theory]
    [InlineData("%PDF-1.4 test", "scan.pdf", DocumentFormat.Pades, DocumentFormat.Cades)]
    [InlineData("<root/>", "data.xml", DocumentFormat.Xades, DocumentFormat.Cades)]
    [InlineData("hello world", "data.bin", DocumentFormat.Cades)]
    public async Task LoadDocument_limits_formats_to_detected_type(string text, string name, params DocumentFormat[] expected)
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());

        await vm.LoadDocumentAsync(Encoding.ASCII.GetBytes(text), name);

        Assert.Equal(expected, vm.AvailableFormats);
    }

    [Fact]
    public async Task LoadDocument_coerces_incompatible_selected_format()
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService())
        {
            SelectedFormat = DocumentFormat.Xades
        };

        await vm.LoadDocumentAsync(MakeMinimalPdf(), "scan.pdf");

        Assert.Equal(DocumentFormat.Pades, vm.SelectedFormat);
        Assert.DoesNotContain(DocumentFormat.Xades, vm.AvailableFormats);
    }

    [Fact]
    public void Sign_image_source_and_box_selection_work()
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());
        Assert.Equal(3, vm.AvailableImageSources.Count);
        Assert.Equal(SignViewModel.ImageSourceNoneId, vm.SelectedImageSource!.Id);
        Assert.False(vm.IsImageFileSource);

        vm.SelectedImageSource = vm.AvailableImageSources.First(m => m.Id == SignViewModel.ImageSourceFileId);
        Assert.True(vm.IsImageFileSource);
        vm.ImagePath = "sig.png";

        vm.SelectedImageSource = vm.AvailableImageSources.First(m => m.Id == SignViewModel.ImageSourceNoneId);
        Assert.False(vm.IsImageFileSource);

        vm.SelectedImageSource = vm.AvailableImageSources.First(m => m.Id == SignViewModel.ImageSourceHandwrittenId);
        vm.FreehandPng = [0x89, 0x50];
        Assert.Equal(new byte[] { 0x89, 0x50 }, vm.FreehandPng);

        var box = vm.AddBox(5, 5, 10, 10);
        Assert.NotNull(box);
        vm.SelectBox(null);
        Assert.False(box.IsSelected);
        Assert.True(vm.RemoveBox(box));
        Assert.Empty(vm.Boxes);
    }

    [Theory]
    [InlineData("%PDF-1.4 test", "doc.bin", DocumentFormat.Pades)]
    [InlineData("<root/>", "doc.bin", DocumentFormat.Xades)]
    [InlineData("<?xml version=\"1.0\"?><a/>", "doc.bin", DocumentFormat.Xades)]
    [InlineData("hello world", "doc.pdf", DocumentFormat.Pades)]
    [InlineData("hello world", "doc.xml", DocumentFormat.Xades)]
    [InlineData("hello world", "doc.txt", DocumentFormat.Cades)]
    [InlineData("hello world", "doc.p7m", DocumentFormat.Cades)]
    public void DetectFormat_sniffs_content_then_extension(string text, string name, DocumentFormat expected)
    {
        Assert.Equal(expected, SignViewModel.DetectFormat(Encoding.ASCII.GetBytes(text), name));
    }

    [Fact]
    public async Task LoadDocumentAuto_selects_format_and_previews_pdf()
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());

        await vm.LoadDocumentAutoAsync(MakeMinimalPdf(), "scan.pdf");
        Assert.Equal(DocumentFormat.Pades, vm.SelectedFormat);
        Assert.True(vm.HasDocument);

        await vm.LoadDocumentAutoAsync("<doc/>"u8.ToArray(), "data.xml");
        Assert.Equal(DocumentFormat.Xades, vm.SelectedFormat);
        Assert.False(vm.HasDocument);

        await vm.LoadDocumentAutoAsync("opaque"u8.ToArray(), "data.bin");
        Assert.Equal(DocumentFormat.Cades, vm.SelectedFormat);

        // User can still switch afterwards (e.g., PDF to CAdES/P7M).
        vm.SelectedFormat = DocumentFormat.Cades;
        await vm.LoadDocumentAutoAsync(MakeMinimalPdf(), "scan.pdf");
        Assert.Equal(DocumentFormat.Pades, vm.SelectedFormat);
    }

    [Fact]
    public void Sign_page_starts_with_only_the_browse_section()
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());

        Assert.Equal(SignDocumentKind.None, vm.DocumentKind);
        Assert.False(vm.ShowSigningControls);
        Assert.False(vm.ShowPreview);
        Assert.False(vm.ShowPlacementControls);
        Assert.False(vm.ShowOpen);
    }

    [Fact]
    public async Task Pdf_shows_the_full_signing_page()
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());

        await vm.LoadDocumentAutoAsync(MakeMinimalPdf(), "scan.pdf");

        Assert.Equal(SignDocumentKind.Pdf, vm.DocumentKind);
        Assert.True(vm.ShowSigningControls);
        Assert.True(vm.ShowPreview);
        Assert.True(vm.ShowPlacementControls);
        Assert.False(vm.ShowOpen);
    }

    [Fact]
    public async Task P7m_with_pdf_shows_preview_but_not_placement_controls()
    {
        using var _ = new UiCultureScope("en");
        using var cert = TestCertificates.CreateSelfSigned("P7mLinuxToolbox GUI P7M Layout");
        var operations = new CadesOperations();
        var signed = await operations.SignAsync(new CadesSignOptions(
            Content: MakeMinimalPdf(),
            Certificate: cert,
            ContentType: CadesContentType.Enveloped));

        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());
        await vm.LoadDocumentAsync(signed.Signature, "document.pdf.p7m");

        Assert.Equal(SignDocumentKind.CadesPdf, vm.DocumentKind);
        Assert.True(vm.ShowSigningControls);
        Assert.True(vm.ShowPreview);
        Assert.False(vm.ShowPlacementControls);
        Assert.False(vm.ShowOpen);
    }

    [Theory]
    [InlineData("hello world", "notes.txt")]
    [InlineData("<root/>", "data.xml")]
    public async Task Unsupported_files_keep_signing_controls_and_offer_open(string text, string name)
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());

        await vm.LoadDocumentAutoAsync(Encoding.ASCII.GetBytes(text), name);

        Assert.Equal(SignDocumentKind.Other, vm.DocumentKind);
        Assert.True(vm.ShowSigningControls);
        Assert.False(vm.ShowPreview);
        Assert.False(vm.ShowPlacementControls);
        Assert.True(vm.ShowOpen);
    }

    [Fact]
    public async Task LoadP7m_wrapping_pdf_enters_countersign_with_inner_preview()
    {
        using var _ = new UiCultureScope("en");
        using var cert = TestCertificates.CreateSelfSigned("P7mLinuxToolbox GUI P7M");
        var operations = new CadesOperations();
        var signed = await operations.SignAsync(new CadesSignOptions(
            Content: MakeMinimalPdf(),
            Certificate: cert,
            ContentType: CadesContentType.Enveloped));

        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());
        await vm.LoadDocumentAsync(signed.Signature, "document.pdf.p7m");

        Assert.True(vm.IsCountersign);
        Assert.Equal([DocumentFormat.Cades], vm.AvailableFormats);
        Assert.Equal(DocumentFormat.Cades, vm.SelectedFormat);
        Assert.False(vm.CanPlaceVisibleSignature);
        Assert.True(vm.HasDocument);
        Assert.Equal(3, vm.PageCount);
        Assert.NotNull(vm.PageImage);
        Assert.False(vm.HasExtractedInnerFile);
    }

    [Fact]
    public async Task LoadP7m_wrapping_opaque_bytes_enters_countersign_without_preview()
    {
        using var _ = new UiCultureScope("en");
        using var cert = TestCertificates.CreateSelfSigned("P7mLinuxToolbox GUI P7M Opaque");
        var operations = new CadesOperations();
        var signed = await operations.SignAsync(new CadesSignOptions(
            Content: "opaque"u8.ToArray(),
            Certificate: cert,
            ContentType: CadesContentType.Enveloped));

        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());
        await vm.LoadDocumentAsync(signed.Signature, "data.p7m");

        Assert.True(vm.IsCountersign);
        Assert.False(vm.CanPlaceVisibleSignature);
        Assert.False(vm.HasDocument);
        Assert.Equal(0, vm.PageCount);
        Assert.True(vm.HasExtractedInnerFile);
        Assert.Equal("data", vm.InnerFileName);
    }

    [Fact]
    public async Task Visible_placement_allowed_for_cades_only_while_pdf_unsigned()
    {
        using var _ = new UiCultureScope("en");
        using var cert = TestCertificates.CreateSelfSigned("P7mLinuxToolbox GUI Signed PDF");
        var pades = new PadesOperations();
        var unsigned = MakeMinimalPdf();
        var signed = await pades.SignAsync(new PadesSignOptions(
            PdfDocument: unsigned,
            Certificate: cert));

        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());

        await vm.LoadDocumentAsync(unsigned, "scan.pdf");
        vm.SelectedFormat = DocumentFormat.Cades;
        Assert.True(vm.CanPlaceVisibleSignature);

        await vm.LoadDocumentAsync(signed.SignedPdf, "scan-signed.pdf");
        Assert.Contains(DocumentFormat.Cades, vm.AvailableFormats);
        vm.SelectedFormat = DocumentFormat.Cades;
        Assert.False(vm.CanPlaceVisibleSignature);

        vm.SelectedFormat = DocumentFormat.Pades;
        Assert.True(vm.CanPlaceVisibleSignature);
    }

    [Fact]
    public async Task Unsigned_pdf_allows_placement_in_pades_and_cades()
    {
        using var _ = new UiCultureScope("en");
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());
        await vm.LoadDocumentAsync(MakeMinimalPdf(), "scan.pdf");
        Assert.Equal([DocumentFormat.Pades, DocumentFormat.Cades], vm.AvailableFormats);
        Assert.True(vm.CanPlaceVisibleSignature);

        vm.SelectedFormat = DocumentFormat.Pades;
        Assert.True(vm.CanPlaceVisibleSignature);
    }

    [Fact]
    public async Task Rendered_preview_flattens_transparent_page_onto_white()
    {
        using var _ = new UiCultureScope("en");
        var svc = new DocnetPdfPreviewService();
        var bmp = await svc.RenderPageAsync(MakeMinimalPdf(), 0, 2.0);

        Assert.Equal(255, bmp.BgraBytes[0]);
        Assert.Equal(255, bmp.BgraBytes[1]);
        Assert.Equal(255, bmp.BgraBytes[2]);
        Assert.Equal(255, bmp.BgraBytes[3]);
    }

    [Fact]
    public async Task Rendered_preview_shows_visible_signature_appearance()
    {
        using var _ = new UiCultureScope("en");
        using var cert = TestCertificates.CreateSelfSigned("P7mLinuxToolbox Preview Check");
        var ops = new PadesOperations();
        var unsigned = MakePdfWithContent();
        var signed = await ops.SignAsync(new PadesSignOptions(
            PdfDocument: unsigned,
            Certificate: cert,
            VisibleSignature: new PadesVisibleSignatureOptions(
                Placement: new PadesSignatureRect(1, 40, 40, 180, 60),
                Reason: "Approval")));

        var svc = new DocnetPdfPreviewService();
        var before = await svc.RenderPageAsync(unsigned, 0, 2.0);
        var after = await svc.RenderPageAsync(signed.SignedPdf, 0, 2.0);

        Assert.NotEqual(new byte[before.BgraBytes.Length], before.BgraBytes);
        Assert.Equal(before.WidthPixels, after.WidthPixels);
        Assert.Equal(before.HeightPixels, after.HeightPixels);
        Assert.NotEqual(before.BgraBytes, after.BgraBytes);
    }

    private static byte[] MakePdfWithContent()
    {
        var sb = new StringBuilder();
        var offsets = new List<int>();
        void Obj(int id, string body) { offsets.Add(sb.Length); sb.Append($"{id} 0 obj\n{body}\nendobj\n"); }
        var content = "0.9 0.9 0.9 rg 0 0 595 842 re f\nBT /F1 24 Tf 50 700 Td 15 TL (Hello PDF) Tj ET";
        sb.Append("%PDF-1.4\n");
        Obj(1, "<< /Type /Catalog /Pages 2 0 R >>");
        Obj(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R >>");
        Obj(4, $"<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}\nendstream");
        Obj(5, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
        var xref = sb.Length;
        sb.Append($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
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
