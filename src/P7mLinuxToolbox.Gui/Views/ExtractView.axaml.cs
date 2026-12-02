// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

public partial class ExtractView : UserControl
{
    public ExtractView()
    {
        InitializeComponent();
        var browse = this.FindControl<Button>("BrowseButton");
        if (browse is not null)
            browse.Click += async (_, _) => await BrowseAsync();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async Task BrowseAsync()
    {
        if (DataContext is not ExtractViewModel vm)
            return;
        var provider = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (provider is null)
            return;
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions { AllowMultiple = false });
        if (files.Count > 0)
            vm.InputPath = files[0].Path.LocalPath;
    }
}
