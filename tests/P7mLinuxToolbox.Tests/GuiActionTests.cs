// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.Services;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

public sealed class GuiActionTests
{
    [Fact]
    public async Task Sign_cades_via_pfx_and_verify_passes()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            var trust = Path.Combine(dir, "trust.cer");
            WritePfx(pfx, "CN=GUI CAdES", "test");
            using (var c = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), "test", X509KeyStorageFlags.EphemeralKeySet))
                await File.WriteAllBytesAsync(trust, c.Export(X509ContentType.Cert));

            var input = Path.Combine(dir, "doc.bin");
            var output = Path.Combine(dir, "doc.bin.p7m");
            await File.WriteAllBytesAsync(input, "gui payload"u8.ToArray());

            var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreview());
            vm.SelectedMethod = vm.AvailableMethods.First(m => m.Id == CredentialMethodOption.CertificateFileId);
            vm.PfxPath = pfx;
            vm.PfxPassword = "test";
            await vm.SignAsync(input, output);

            Assert.True(File.Exists(output));
            Assert.Contains("Signed:", vm.StatusMessage);

            var verify = new VerifyViewModel(new UiStrings()) { TrustAnchorPath = trust };
            await verify.VerifyAsync(output);
            Assert.Equal("TotalPassed", verify.OverallIndication);
            Assert.Equal("CAdES", verify.DetectedMethod);
            Assert.NotEmpty(verify.ReportLines);
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    [Fact]
    public async Task Sign_pades_visible_with_box_and_verify_passes()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            var trust = Path.Combine(dir, "trust.cer");
            WritePfx(pfx, "CN=GUI PAdES", "test");
            using (var c = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), "test", X509KeyStorageFlags.EphemeralKeySet))
                await File.WriteAllBytesAsync(trust, c.Export(X509ContentType.Cert));

            var input = Path.Combine(dir, "doc.pdf");
            var output = Path.Combine(dir, "doc.signed.pdf");
            await File.WriteAllBytesAsync(input, MakeMinimalPdf());

            var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreview())
            {
                SelectedFormat = DocumentFormat.Pades
            };
            vm.SelectedMethod = vm.AvailableMethods.First(m => m.Id == CredentialMethodOption.CertificateFileId);
            vm.PfxPath = pfx;
            vm.PfxPassword = "test";
            await vm.LoadDocumentAsync(await File.ReadAllBytesAsync(input), input);
            vm.AddBox(40, 40, 180, 60);
            await vm.SignAsync(input, output);

            Assert.True(File.Exists(output));
            var verify = new VerifyViewModel(new UiStrings()) { TrustAnchorPath = trust };
            await verify.VerifyAsync(output);
            Assert.Equal("TotalPassed", verify.OverallIndication);
            Assert.Contains(verify.ReportLines, l => l.Contains("TotalPassed"));
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    [Fact]
    public async Task Sign_pades_handwritten_prompts_at_sign_time()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            WritePfx(pfx, "CN=GUI Hand", "test");

            var input = Path.Combine(dir, "doc.pdf");
            var output = Path.Combine(dir, "doc.signed.pdf");
            await File.WriteAllBytesAsync(input, MakeMinimalPdf());

            var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreview())
            {
                SelectedFormat = DocumentFormat.Pades
            };
            vm.SelectedMethod = vm.AvailableMethods.First(m => m.Id == CredentialMethodOption.CertificateFileId);
            vm.PfxPath = pfx;
            vm.PfxPassword = "test";
            await vm.LoadDocumentAsync(await File.ReadAllBytesAsync(input), input);
            vm.AddBox(40, 40, 180, 60);
            vm.SelectedImageSource = vm.AvailableImageSources.First(m => m.Id == SignViewModel.ImageSourceHandwrittenId);

            var prompted = false;
            vm.HandwritingPrompt = () =>
            {
                prompted = true;
                return Task.FromResult<byte[]?>(Convert.FromBase64String(
                    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="));
            };
            Assert.True(await vm.SignAsync(input, output));
            Assert.True(prompted);
            Assert.True(File.Exists(output));
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    [Fact]
    public async Task Sign_pades_handwritten_cancelled_aborts_sign()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            WritePfx(pfx, "CN=GUI Hand Cancel", "test");

            var input = Path.Combine(dir, "doc.pdf");
            var output = Path.Combine(dir, "doc.signed.pdf");
            await File.WriteAllBytesAsync(input, MakeMinimalPdf());

            var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreview())
            {
                SelectedFormat = DocumentFormat.Pades
            };
            vm.SelectedMethod = vm.AvailableMethods.First(m => m.Id == CredentialMethodOption.CertificateFileId);
            vm.PfxPath = pfx;
            vm.PfxPassword = "test";
            await vm.LoadDocumentAsync(await File.ReadAllBytesAsync(input), input);
            vm.AddBox(40, 40, 180, 60);
            vm.SelectedImageSource = vm.AvailableImageSources.First(m => m.Id == SignViewModel.ImageSourceHandwrittenId);
            vm.HandwritingPrompt = () => Task.FromResult<byte[]?>(null);

            Assert.False(await vm.SignAsync(input, output));
            Assert.Contains("cancelled", vm.StatusMessage, StringComparison.OrdinalIgnoreCase);
            Assert.False(File.Exists(output));
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    [Fact]
    public async Task Sign_pades_file_image_missing_blocks_sign()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            WritePfx(pfx, "CN=GUI Img", "test");

            var input = Path.Combine(dir, "doc.pdf");
            var output = Path.Combine(dir, "doc.signed.pdf");
            await File.WriteAllBytesAsync(input, MakeMinimalPdf());

            var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreview())
            {
                SelectedFormat = DocumentFormat.Pades
            };
            vm.SelectedMethod = vm.AvailableMethods.First(m => m.Id == CredentialMethodOption.CertificateFileId);
            vm.PfxPath = pfx;
            vm.PfxPassword = "test";
            await vm.LoadDocumentAsync(await File.ReadAllBytesAsync(input), input);
            vm.AddBox(40, 40, 180, 60);
            vm.SelectedImageSource = vm.AvailableImageSources.First(m => m.Id == SignViewModel.ImageSourceFileId);

            Assert.False(vm.IsImageSelectionValid);
            Assert.False(await vm.SignAsync(input, output));
            Assert.Contains("Select an image file", vm.StatusMessage, StringComparison.OrdinalIgnoreCase);
            Assert.False(File.Exists(output));

            await File.WriteAllBytesAsync(Path.Combine(dir, "sig.png"), Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="));
            vm.ImagePath = Path.Combine(dir, "sig.png");

            Assert.True(vm.IsImageSelectionValid);
            Assert.True(await vm.SignAsync(input, output));
            Assert.True(File.Exists(output));
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    [Fact]
    public async Task Sign_xades_enveloped_and_verify_passes()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            var trust = Path.Combine(dir, "trust.cer");
            WritePfx(pfx, "CN=GUI XAdES", "test");
            using (var c = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), "test", X509KeyStorageFlags.EphemeralKeySet))
                await File.WriteAllBytesAsync(trust, c.Export(X509ContentType.Cert));

            var input = Path.Combine(dir, "doc.xml");
            var output = Path.Combine(dir, "doc.signed.xml");
            await File.WriteAllBytesAsync(input, "<doc><v>1</v></doc>"u8.ToArray());

            var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreview())
            {
                SelectedFormat = DocumentFormat.Xades
            };
            vm.SelectedMethod = vm.AvailableMethods.First(m => m.Id == CredentialMethodOption.CertificateFileId);
            vm.PfxPath = pfx;
            vm.PfxPassword = "test";
            await vm.SignAsync(input, output);

            Assert.True(File.Exists(output));
            var verify = new VerifyViewModel(new UiStrings()) { TrustAnchorPath = trust };
            await verify.VerifyAsync(output);
            Assert.Equal("TotalPassed", verify.OverallIndication);
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    [Fact]
    public async Task Countersign_p7m_adds_countersignature()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var pfx1 = Path.Combine(dir, "s1.pfx");
            var pfx2 = Path.Combine(dir, "s2.pfx");
            WritePfx(pfx1, "CN=GUI Counter 1", "test");
            WritePfx(pfx2, "CN=GUI Counter 2", "test");
            using var anchor2 = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx2), "test", X509KeyStorageFlags.EphemeralKeySet);
            var trust = Path.Combine(dir, "trust2.cer");
            await File.WriteAllBytesAsync(trust, anchor2.Export(X509ContentType.Cert));

            var ops = new CadesOperations();
            using var c1 = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx1), "test", X509KeyStorageFlags.EphemeralKeySet);
            var first = await ops.SignAsync(new CadesSignOptions("counter me"u8.ToArray(), Certificate: c1));
            var input = Path.Combine(dir, "doc.pdf.p7m");
            var output = Path.Combine(dir, "doc.counter.p7m");
            await File.WriteAllBytesAsync(input, first.Signature);

            var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreview());
            await vm.LoadDocumentAsync(first.Signature, input);
            Assert.True(vm.IsCountersign);
            vm.SelectedMethod = vm.AvailableMethods.First(m => m.Id == CredentialMethodOption.CertificateFileId);
            vm.PfxPath = pfx2;
            vm.PfxPassword = "test";
            await vm.SignAsync(input, output);

            Assert.True(File.Exists(output));
            var verify = new VerifyViewModel(new UiStrings()) { TrustAnchorPath = trust };
            Assert.Equal("CAdES", VerifyViewModel.MethodDisplayName(VerifyViewModel.DetectMethod(output)));
            await verify.VerifyAsync(output);
            Assert.Contains(verify.ReportLines, l => l.Contains("counter"));
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    [Fact]
    public async Task Extract_roundtrip_returns_original_bytes()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            WritePfx(pfx, "CN=GUI Extract", "test");
            var ops = new CadesOperations();
            using var cert = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), "test", X509KeyStorageFlags.EphemeralKeySet);
            var signed = await ops.SignAsync(new CadesSignOptions("extract me"u8.ToArray(), Certificate: cert));
            var input = Path.Combine(dir, "doc.bin.p7m");
            var output = Path.Combine(dir, "doc.out.bin");
            await File.WriteAllBytesAsync(input, signed.Signature);

            var vm = new ExtractViewModel(new UiStrings());
            await vm.ExtractAsync(input, output);

            Assert.Equal("extract me"u8.ToArray(), await File.ReadAllBytesAsync(output));
            Assert.Equal(output, vm.StatusMessage);
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    [Fact]
    public async Task Failed_sign_sets_status_without_leaking_secrets()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var input = Path.Combine(dir, "doc.bin");
            await File.WriteAllBytesAsync(input, "x"u8.ToArray());

            var config = new ToolConfig { LibraryPath = Path.Combine(dir, "missing-lib.so") };
            var vm = new SignViewModel(new UiStrings(), config, new FakePreview()) { Pin = "s3cr3t-pin" };
            await vm.SignAsync(input, Path.Combine(dir, "out.p7m"));

            Assert.NotEmpty(vm.StatusMessage);
            Assert.DoesNotContain("s3cr3t-pin", vm.StatusMessage);
            Assert.False(File.Exists(Path.Combine(dir, "out.p7m")));
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    [Fact]
    public async Task Verify_tampered_reports_failure_or_error()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            var trust = Path.Combine(dir, "trust.cer");
            WritePfx(pfx, "CN=GUI Tamper", "test");
            using (var c = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), "test", X509KeyStorageFlags.EphemeralKeySet))
                await File.WriteAllBytesAsync(trust, c.Export(X509ContentType.Cert));

            var ops = new CadesOperations();
            using var cert = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), "test", X509KeyStorageFlags.EphemeralKeySet);
            var signed = await ops.SignAsync(new CadesSignOptions("tamper me"u8.ToArray(), Certificate: cert));
            var tampered = (byte[])signed.Signature.Clone();
            tampered[tampered.Length / 2] ^= 0xFF;
            var input = Path.Combine(dir, "t.p7m");
            await File.WriteAllBytesAsync(input, tampered);

            var verify = new VerifyViewModel(new UiStrings()) { TrustAnchorPath = trust };
            await verify.VerifyAsync(input);

            Assert.NotEmpty(verify.StatusMessage);
            Assert.NotEmpty(verify.ReportLines);
            Assert.NotEqual("TotalPassed", verify.OverallIndication);
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    private sealed class FakePreview : IPdfPreviewService
    {
        public int GetPageCount(byte[] pdfDocument) => 1;

        public ValueTask<PdfBitmap> RenderPageAsync(byte[] pdfDocument, int pageIndex, double scaleFactor, CancellationToken cancellationToken = default)
        {
            var size = Math.Max(1, (int)Math.Round(100 * scaleFactor));
            return ValueTask.FromResult(new PdfBitmap(size, size, new byte[size * size * 4], scaleFactor));
        }
    }

    [Fact]
    public async Task Extract_xml_strips_signatures()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var pfx = Path.Combine(dir, "signer.pfx");
            WritePfx(pfx, "CN=GUI Strip", "test");
            using var cert = X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), "test", X509KeyStorageFlags.EphemeralKeySet);

            var ops = new XadesOperations();
            var xml = "<doc><value>ORIGINAL</value></doc>"u8.ToArray();
            var signed = await ops.SignAsync(new XadesSignOptions(Content: xml, Certificate: cert));
            var input = Path.Combine(dir, "doc.signed.xml");
            var output = Path.Combine(dir, "doc.stripped.xml");
            await File.WriteAllBytesAsync(input, signed.SignedXml);

            var vm = new ExtractViewModel(new UiStrings());
            await vm.ExtractAsync(input, output);

            Assert.True(File.Exists(output));
            using var expectedStream = new MemoryStream(xml);
            await using var actualStream = File.OpenRead(output);
            var expected = System.Xml.Linq.XDocument.Load(expectedStream);
            var actual = System.Xml.Linq.XDocument.Load(actualStream);
            Assert.True(System.Xml.Linq.XNode.DeepEquals(expected, actual));
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    [Fact]
    public async Task Extract_unsupported_type_reports_clear_error()
    {
        using var _ = new UiCultureScope("en");
        var dir = NewTempDir();
        try
        {
            var input = Path.Combine(dir, "doc.pdf");
            await File.WriteAllBytesAsync(input, "not a real pdf"u8.ToArray());

            var vm = new ExtractViewModel(new UiStrings());
            await vm.ExtractAsync(input, Path.Combine(dir, "out.bin"));

            Assert.Contains("not supported", vm.StatusMessage, StringComparison.OrdinalIgnoreCase);
            Assert.False(File.Exists(Path.Combine(dir, "out.bin")));
        }
        finally
        {
            DeleteDir(dir);
        }
    }

    private sealed class UiCultureScope : IDisposable
    {
        private readonly CultureInfo _previous;
        public UiCultureScope(string culture) { _previous = CultureInfo.CurrentUICulture; CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture); }
        public void Dispose() => CultureInfo.CurrentUICulture = _previous;
    }

    private static string NewTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "p7m-guiactions-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void DeleteDir(string dir)
    {
        try { Directory.Delete(dir, true); } catch { }
    }

    private static void WritePfx(string path, string subject, string password)
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest(subject, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, false));
        using var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        File.WriteAllBytes(path, cert.Export(X509ContentType.Pfx, password));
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
}
