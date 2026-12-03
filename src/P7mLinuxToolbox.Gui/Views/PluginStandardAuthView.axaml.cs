// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

public partial class PluginStandardAuthView : UserControl
{
    public PluginStandardAuthView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            var password = this.FindControl<TextBox>("AuthPasswordBox");
            if (password is not null)
                password.TextChanged += (_, _) =>
                {
                    if (DataContext is PluginStandardAuthViewModel vm)
                        vm.Password = password.Text ?? string.Empty;
                };
        };
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
