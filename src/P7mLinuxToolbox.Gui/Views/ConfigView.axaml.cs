// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

public partial class ConfigView : UserControl
{
    public ConfigView()
    {
        InitializeComponent();
        var browse = this.FindControl<Button>("BrowseLibraryButton");
        if (browse is not null)
            browse.Click += async (_, _) => await BrowseLibraryAsync();
        var pin = this.FindControl<TextBox>("PinBox");
        if (pin is not null)
            pin.TextChanged += (_, _) =>
            {
                if (DataContext is ConfigViewModel vm)
                    vm.Config.Pin = pin.Text ?? string.Empty;
            };
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async Task BrowseLibraryAsync()
    {
        if (DataContext is not ConfigViewModel vm)
            return;
        var provider = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (provider is null)
            return;
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions { AllowMultiple = false });
        if (files.Count > 0)
            vm.Config.LibraryPath = files[0].Path.LocalPath;
    }
}
