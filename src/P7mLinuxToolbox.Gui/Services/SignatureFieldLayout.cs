// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>Position of an empty signature field in PDF points (bottom-left origin), 1-based page.</summary>
public sealed record SignatureFieldLayout(
    string Name,
    int Page,
    double X,
    double Y,
    double Width,
    double Height);
