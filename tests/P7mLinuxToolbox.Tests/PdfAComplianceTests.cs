// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text;
using P7mLinuxToolbox.Gui.Services;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

/// <summary>Best-effort PDF/A detection and the non-blocking eIDAS/PAdES warning.</summary>
public sealed class PdfAComplianceTests
{
    [Fact]
    public void Detects_pdfa_2b_from_xmp_markers()
    {
        var pdf = PdfWith($"""
            %PDF-1.7
            <x:xmpmeta><rdf:Description>
              <pdfaid:part>2</pdfaid:part>
              <pdfaid:conformance>B</pdfaid:conformance>
            </rdf:Description></x:xmpmeta>
            %%EOF
            """);

        var info = PdfAComplianceDetector.Detect(pdf);

        Assert.Equal("1.7", info.PdfVersion);
        Assert.Equal("2", info.PdfAPart);
        Assert.Equal("B", info.PdfAConformance);
        Assert.True(info.IsPdfA);
        Assert.Equal("PDF/A-2B", info.PdfALabel);
    }

    [Fact]
    public void Plain_pdf_has_no_pdfa_marker()
    {
        var pdf = PdfWith("%PDF-1.4\n1 0 obj\n<<>>\nendobj\n%%EOF\n");

        var info = PdfAComplianceDetector.Detect(pdf);

        Assert.Equal("1.4", info.PdfVersion);
        Assert.False(info.IsPdfA);
        Assert.Null(info.PdfALabel);
    }

    [Fact]
    public void Malformed_or_empty_input_is_not_detected()
    {
        Assert.False(PdfAComplianceDetector.Detect([]).IsPdfA);
        Assert.Null(PdfAComplianceDetector.Detect([]).PdfVersion);
        Assert.False(PdfAComplianceDetector.Detect(Encoding.Latin1.GetBytes("not a pdf")).IsPdfA);
    }

    [Fact]
    public async Task SignView_warns_for_non_pdfa_but_allows_loading()
    {
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());

        var pdf = PdfWith("%PDF-1.4\n%%EOF\n");
        await vm.LoadDocumentAsync(pdf, "plain.pdf");

        Assert.True(vm.ShowPdfAComplianceWarning);
        Assert.Contains("PDF 1.4", vm.PdfAComplianceWarning);
        Assert.NotEmpty(vm.PdfAComplianceWarning);
        // Loading/signing is not blocked.
        Assert.True(vm.ShowSigningControls);
    }

    [Fact]
    public async Task SignView_does_not_warn_for_pdfa2()
    {
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());

        var pdf = PdfWith("%PDF-1.7\n<pdfaid:part>2</pdfaid:part><pdfaid:conformance>U</pdfaid:conformance>\n%%EOF\n");
        await vm.LoadDocumentAsync(pdf, "archival.pdf");

        Assert.False(vm.ShowPdfAComplianceWarning);
        Assert.Equal(string.Empty, vm.PdfAComplianceWarning);
    }

    [Fact]
    public async Task SignView_warns_for_pdfa1_and_clears_on_reset()
    {
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewService());

        var pdf = PdfWith("%PDF-1.4\n<pdfaid:part>1</pdfaid:part><pdfaid:conformance>B</pdfaid:conformance>\n%%EOF\n");
        await vm.LoadDocumentAsync(pdf, "old.pdf");

        Assert.True(vm.ShowPdfAComplianceWarning);
        Assert.Contains("PDF/A-1B", vm.PdfAComplianceWarning);

        vm.Reset();
        Assert.False(vm.ShowPdfAComplianceWarning);
    }

    private static byte[] PdfWith(string content) => Encoding.Latin1.GetBytes(content);
}
