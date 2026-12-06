// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using CommunityToolkit.Mvvm.ComponentModel;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Supported signature formats in the GUI.</summary>
public enum DocumentFormat
{
    Cades,
    Pades,
    Xades
}

/// <summary>One visible signature rectangle in PDF points (1-based page).</summary>
public sealed partial class SignatureBox : ViewModelBase
{
    [ObservableProperty]
    private double _x;

    [ObservableProperty]
    private double _y;

    [ObservableProperty]
    private double _width = 180;

    [ObservableProperty]
    private double _height = 60;

    [ObservableProperty]
    private int _page = 1;

    [ObservableProperty]
    private bool _isSelected;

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
