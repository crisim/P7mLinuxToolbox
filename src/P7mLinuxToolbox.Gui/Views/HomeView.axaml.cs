// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace P7mLinuxToolbox.Gui.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
        BrandTheme.AttachImagePair(this, "LightBanner", "DarkBanner");
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
