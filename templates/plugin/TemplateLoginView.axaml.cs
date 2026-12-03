// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace P7mLinuxToolbox.Plugin.Template;

public partial class TemplateLoginView : UserControl
{
    public TemplateLoginView()
    {
        InitializeComponent();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
