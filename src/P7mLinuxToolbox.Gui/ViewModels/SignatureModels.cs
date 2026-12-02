// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Supported signature formats in the GUI.</summary>
public enum DocumentFormat
{
    Cades,
    Pades,
    Xades
}

/// <summary>One visible signature rectangle in PDF points (1-based page).</summary>
public sealed class SignatureBox : ViewModelBase
{
    private double _x;
    private double _y;
    private double _width = 180;
    private double _height = 60;
    private int _page = 1;
    private bool _isSelected;

    public double X { get => _x; set => Set(ref _x, value); }
    public double Y { get => _y; set => Set(ref _y, value); }
    public double Width { get => _width; set => Set(ref _width, value); }
    public double Height { get => _height; set => Set(ref _height, value); }
    public int Page { get => _page; set => Set(ref _page, value); }
    public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }

    public override string ToString() => $"p{Page} ({X:F0},{Y:F0}) {Width:F0}x{Height:F0}";
}

/// <summary>One freehand stroke on the signature pad (pad-pixel coordinates).</summary>
public sealed class PadStroke
{
    public PadStroke() => Points = [];

    public List<StrokePoint> Points { get; }
}

/// <summary>UI-framework-free 2D point for pad strokes (testable without Avalonia platform).</summary>
public readonly record struct StrokePoint(double X, double Y);
