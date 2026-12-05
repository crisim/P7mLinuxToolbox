// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

public partial class PfxConfigView : UserControl
{
    public PfxConfigView()
    {
        InitializeComponent();
        var browse = this.FindControl<Button>("BrowsePfxButton");
        if (browse is not null)
            browse.Click += async (_, _) => await BrowsePfxAsync();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async Task BrowsePfxAsync()
    {
        if (DataContext is not PfxConfigViewModel vm)
            return;
        var provider = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (provider is null)
            return;
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = vm.Strings.PfxLabel,
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("PKCS#12") { Patterns = ["*.pfx", "*.p12"] }]
        });
        if (files.Count > 0)
            vm.ProfilePath = files[0].Path.LocalPath;
    }
}
