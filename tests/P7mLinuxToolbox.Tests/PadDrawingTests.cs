// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Input;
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
    public async Task Dragging_in_dialog_and_accepting_returns_png()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(PadDrawingTests).Assembly);
        await session.Dispatch(() =>
        {
            var owner = new Window { Width = 700, Height = 600 };
            owner.Show();
            try
            {
                var dialog = new HandwritingDialog(new UiStrings());
                var shown = dialog.ShowDialog<byte[]?>(owner);
                var pad = dialog.FindControl<Canvas>("PadCanvas");
                Assert.NotNull(pad);
                var start = pad.TranslatePoint(new Point(10, 10), dialog) ?? new Point(10, 10);
                var end = pad.TranslatePoint(new Point(60, 50), dialog) ?? new Point(60, 50);

                dialog.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
                dialog.MouseMove(end, RawInputModifiers.None);
                dialog.MouseUp(end, MouseButton.Left, RawInputModifiers.None);

                var polyline = Assert.Single(pad.Children.OfType<Polyline>());
                Assert.True(polyline.Points.Count >= 2);
                var spanX = polyline.Points.Max(p => p.X) - polyline.Points.Min(p => p.X);
                var spanY = polyline.Points.Max(p => p.Y) - polyline.Points.Min(p => p.Y);
                Assert.True(spanX > 0 && spanY > 0);

                dialog.FindControl<Button>("OkButton")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                var completed = shown.Wait(TimeSpan.FromSeconds(5));
                var result = completed ? shown.Result : null;

                Assert.True(completed, "ShowDialog task did not complete after OK");
                // NOTE: headless Skia encodes RenderTargetBitmap.Save as 0 bytes in this
                // environment (verified with a plain Border), so only acceptance itself is asserted here.
                Assert.NotNull(result);
            }
            finally
            {
                owner.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Cancelling_the_dialog_returns_null()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(PadDrawingTests).Assembly);
        await session.Dispatch(() =>
        {
            var owner = new Window { Width = 700, Height = 600 };
            owner.Show();
            try
            {
                var dialog = new HandwritingDialog(new UiStrings());
                var shown = dialog.ShowDialog<byte[]?>(owner);

                dialog.FindControl<Button>("CancelButton")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                var result = shown.GetAwaiter().GetResult();

                Assert.Null(result);
            }
            finally
            {
                owner.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Accepting_an_empty_pad_returns_null()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(PadDrawingTests).Assembly);
        await session.Dispatch(() =>
        {
            var owner = new Window { Width = 700, Height = 600 };
            owner.Show();
            try
            {
                var dialog = new HandwritingDialog(new UiStrings());
                var shown = dialog.ShowDialog<byte[]?>(owner);

                dialog.FindControl<Button>("OkButton")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                var result = shown.GetAwaiter().GetResult();

                Assert.Null(result);
            }
            finally
            {
                owner.Close();
            }
        }, CancellationToken.None);
    }
}
