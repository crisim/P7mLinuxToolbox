// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

public partial class VerifyView : UserControl
{
    public VerifyView()
    {
        InitializeComponent();
        var browse = this.FindControl<Button>("BrowseButton");
        if (browse is not null)
            browse.Click += async (_, _) => await BrowseAsync();

        var browseTrust = this.FindControl<Button>("BrowseTrustButton");
        if (browseTrust is not null)
            browseTrust.Click += async (_, _) => await BrowseTrustAsync();

        var verify = this.FindControl<Button>("VerifyButton");
        if (verify is not null)
            verify.Click += async (_, _) =>
            {
                if (DataContext is VerifyViewModel vm && !string.IsNullOrWhiteSpace(vm.InputPath))
                    await vm.VerifyAsync(vm.InputPath);
            };
    }

    private async Task BrowseTrustAsync()
    {
        if (DataContext is not VerifyViewModel vm)
            return;
        var provider = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (provider is null)
            return;
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions { AllowMultiple = false });
        if (files.Count > 0)
            vm.TrustAnchorPath = files[0].Path.LocalPath;
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async Task BrowseAsync()
    {
        if (DataContext is not VerifyViewModel vm)
            return;
        var provider = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (provider is null)
            return;
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions { AllowMultiple = false });
        if (files.Count > 0)
            vm.InputPath = files[0].Path.LocalPath;
    }
}
