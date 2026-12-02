// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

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
    private static bool _headlessStarted;

    private static void EnsureHeadless()
    {
        if (_headlessStarted)
            return;
        AppBuilder.Configure<HeadlessTestApp>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true })
            .SetupWithoutStarting();
        _headlessStarted = true;
    }

    [Fact]
    public void Dragging_on_pad_creates_stroke_and_polyline_points()
    {
        EnsureHeadless();
        var vm = new SignViewModel(new UiStrings(), new ToolConfig(), new FakePreviewServiceForPad());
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
            // Live ink requires a notifying collection; a plain List<> records points without ever repainting.
            Assert.IsAssignableFrom<System.Collections.Specialized.INotifyCollectionChanged>(polyline.Points);
        }
        finally
        {
            window.Close();
        }
    }

    private sealed class FakePreviewServiceForPad : P7mLinuxToolbox.Gui.Services.IPdfPreviewService
    {
        public int GetPageCount(byte[] pdfDocument) => 1;

        public ValueTask<P7mLinuxToolbox.Gui.Services.PdfBitmap> RenderPageAsync(byte[] pdfDocument, int pageIndex, double scaleFactor, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(new P7mLinuxToolbox.Gui.Services.PdfBitmap(10, 10, new byte[400], scaleFactor));
    }
}
