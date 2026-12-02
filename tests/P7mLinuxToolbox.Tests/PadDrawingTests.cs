// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using P7mLinuxToolbox.Gui.ViewModels;
using P7mLinuxToolbox.Gui.Views;

namespace P7mLinuxToolbox.Tests;

public sealed class HeadlessTestApp : Application
{
    public HeadlessTestApp() => Styles.Add(new FluentTheme());
}

public sealed class PadDrawingTests
{
    [Fact]
    public async Task Dragging_on_pad_creates_stroke_and_polyline_points()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(PadDrawingTests).Assembly);
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewServiceForPad());
        await vm.LoadDocumentAsync(MinimalPdf(), "pad.pdf");
        await session.Dispatch(() =>
        {
            var view = new SignView { DataContext = vm };
            var window = new Window { Content = view, Width = 1100, Height = 700 };
            window.Show();
            try
            {
                var pad = view.FindControl<Canvas>("PadCanvas");
                Assert.NotNull(pad);
                var start = pad.TranslatePoint(new Point(10, 10), window) ?? new Point(10, 10);
                var end = pad.TranslatePoint(new Point(60, 50), window) ?? new Point(60, 50);

                window.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
                window.MouseMove(end, RawInputModifiers.None);
                window.MouseUp(end, MouseButton.Left, RawInputModifiers.None);

                Assert.Single(vm.PadStrokes);
                Assert.True(vm.PadStrokes[0].Points.Count >= 2);
                var polyline = Assert.Single(pad.Children.OfType<Polyline>());
                Assert.True(polyline.Points.Count >= 2);
                Assert.IsAssignableFrom<System.Collections.Specialized.INotifyCollectionChanged>(polyline.Points);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Dragging_on_pad_gives_polyline_nonempty_bounds()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(PadDrawingTests).Assembly);
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewServiceForPad());
        await vm.LoadDocumentAsync(MinimalPdf(), "pad.pdf");
        await session.Dispatch(() =>
        {
            var view = new SignView { DataContext = vm };
            var window = new Window { Content = view, Width = 1100, Height = 700 };
            window.Show();
            try
            {
                var pad = view.FindControl<Canvas>("PadCanvas");
                Assert.NotNull(pad);
                var start = pad.TranslatePoint(new Point(10, 10), window) ?? new Point(10, 10);
                var end = pad.TranslatePoint(new Point(80, 60), window) ?? new Point(80, 60);

                window.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
                window.MouseMove(end, RawInputModifiers.None);
                window.MouseUp(end, MouseButton.Left, RawInputModifiers.None);

                var polyline = Assert.Single(pad.Children.OfType<Polyline>());
                Assert.True(polyline.Bounds.Width > 0 && polyline.Bounds.Height > 0);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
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

    private sealed class FakePreviewServiceForPad : P7mLinuxToolbox.Gui.Services.IPdfPreviewService
    {
        public int GetPageCount(byte[] pdfDocument) => 1;

        public ValueTask<P7mLinuxToolbox.Gui.Services.PdfBitmap> RenderPageAsync(byte[] pdfDocument, int pageIndex, double scaleFactor, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(new P7mLinuxToolbox.Gui.Services.PdfBitmap(10, 10, new byte[400], scaleFactor));
    }
}
