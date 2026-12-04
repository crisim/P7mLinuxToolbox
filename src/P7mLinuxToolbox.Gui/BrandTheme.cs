// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Styling;

namespace P7mLinuxToolbox.Gui;

/// <summary>Keeps the paired Light/Dark branding images in sync with the active theme.</summary>
internal static class BrandTheme
{
    /// <summary>
    /// Registers <paramref name="lightName"/> and <paramref name="darkName"/> as a theme pair.
    /// The controls must be named <see cref="Image"/> elements in the owner's XAML.
    /// </summary>
    public static void AttachImagePair(Control owner, string lightName, string darkName)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(lightName);
        ArgumentException.ThrowIfNullOrWhiteSpace(darkName);

        void Apply()
        {
            var isDark = owner.ActualThemeVariant == ThemeVariant.Dark;
            if (owner.FindControl<Image>(lightName) is { } light)
                light.IsVisible = !isDark;
            if (owner.FindControl<Image>(darkName) is { } dark)
                dark.IsVisible = isDark;
        }

        owner.ActualThemeVariantChanged += (_, _) => Apply();
        owner.AttachedToVisualTree += (_, _) => Apply();
        Apply();
    }
}
