// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

/// <summary>Modal handwriting pad. Returns the signature PNG on OK, null on Cancel or when empty.</summary>
public partial class HandwritingDialog : Window
{
    private readonly List<PadStroke> _strokes = [];
    private PadStroke? _activeStroke;
    private Polyline? _activePolyline;

    public HandwritingDialog()
        : this(new UiStrings())
    {
    }

    public HandwritingDialog(UiStrings strings)
    {
        DataContext = strings;
        InitializeComponent();
        var pad = this.FindControl<Canvas>("PadCanvas");
        if (pad is not null)
        {
            pad.PointerPressed += OnPadPointerPressed;
            pad.PointerMoved += OnPadPointerMoved;
            pad.PointerReleased += (_, _) => { _activeStroke = null; _activePolyline = null; };
        }
        var clear = this.FindControl<Button>("ClearButton");
        if (clear is not null)
            clear.Click += (_, _) => ClearPad();
        var ok = this.FindControl<Button>("OkButton");
        if (ok is not null)
            ok.Click += async (_, _) => await AcceptAsync();
        var cancel = this.FindControl<Button>("CancelButton");
        if (cancel is not null)
            cancel.Click += (_, _) => Close(null);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void OnPadPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var canvas = (Canvas)sender!;
        var pos = e.GetPosition(canvas);
        e.Pointer.Capture(canvas);
        _activeStroke = new PadStroke();
        _activeStroke.Points.Add(new StrokePoint(pos.X, pos.Y));
        _strokes.Add(_activeStroke);
        _activePolyline = new Polyline
        {
            Stroke = Brushes.Black,
            StrokeThickness = 2,
            Points = new Avalonia.Collections.AvaloniaList<Point> { new(pos.X, pos.Y) }
        };
        canvas.Children.Add(_activePolyline);
        e.Handled = true;
    }

    private void OnPadPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_activeStroke is null || _activePolyline is null)
            return;
        var canvas = (Canvas)sender!;
        var pos = e.GetPosition(canvas);
        _activeStroke.Points.Add(new StrokePoint(pos.X, pos.Y));
        // Re-assign (not mutate) so the new geometry is guaranteed to be picked up and repainted.
        _activePolyline.Points = new Avalonia.Collections.AvaloniaList<Point>(_activePolyline.Points) { new(pos.X, pos.Y) };
        _activePolyline.InvalidateVisual();
    }

    private void ClearPad()
    {
        _strokes.Clear();
        _activeStroke = null;
        _activePolyline = null;
        var pad = this.FindControl<Canvas>("PadCanvas");
        pad?.Children.Clear();
    }

    private async Task AcceptAsync()
    {
        var pad = this.FindControl<Canvas>("PadCanvas");
        if (pad is null || _strokes.Count == 0)
        {
            Close(null);
            return;
        }
        var pixelSize = new PixelSize((int)Math.Max(1, pad.Bounds.Width), (int)Math.Max(1, pad.Bounds.Height));
        using var target = new RenderTargetBitmap(pixelSize, new Vector(96, 96));
        target.Render(pad);
        using var ms = new MemoryStream();
        target.Save(ms);
        Close(ms.ToArray());
        await Task.CompletedTask;
    }
}
