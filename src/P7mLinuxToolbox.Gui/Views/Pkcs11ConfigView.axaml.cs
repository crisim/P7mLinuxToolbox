// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

public partial class Pkcs11ConfigView : UserControl
{
    private bool _scanned;

    public Pkcs11ConfigView()
    {
        InitializeComponent();

        var browseDriver = this.FindControl<Button>("BrowseDriverButton");
        if (browseDriver is not null)
            browseDriver.Click += async (_, _) => await BrowseDriverAsync();

        var browseLibrary = this.FindControl<Button>("BrowseLibraryButton");
        if (browseLibrary is not null)
            browseLibrary.Click += async (_, _) => await BrowseLibraryAsync();

        var pin = this.FindControl<TextBox>("PinBox");
        if (pin is not null)
            pin.TextChanged += (_, _) =>
            {
                if (DataContext is Pkcs11ConfigViewModel vm)
                    vm.Config.Pin = pin.Text ?? string.Empty;
            };

        DataContextChanged += (_, _) => SyncPin();
        AttachedToVisualTree += async (_, _) => await AutoScanAsync();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void SyncPin()
    {
        var pin = this.FindControl<TextBox>("PinBox");
        if (pin is not null && DataContext is Pkcs11ConfigViewModel vm)
            pin.Text = vm.Config.Pin;
    }

    private async Task AutoScanAsync()
    {
        if (_scanned || DataContext is not Pkcs11ConfigViewModel vm || vm.IsScanning)
            return;
        _scanned = true;
        await vm.ScanAsync();
    }

    private async Task BrowseDriverAsync()
    {
        if (DataContext is not Pkcs11ConfigViewModel vm)
            return;
        var path = await PickFileAsync("PKCS#11 driver");
        if (!string.IsNullOrWhiteSpace(path))
            vm.CardDriverPath = path;
    }

    private async Task BrowseLibraryAsync()
    {
        if (DataContext is not Pkcs11ConfigViewModel vm)
            return;
        var path = await PickFileAsync("PKCS#11 library");
        if (!string.IsNullOrWhiteSpace(path))
            vm.Config.LibraryPath = path;
    }

    private async Task<string?> PickFileAsync(string title)
    {
        var provider = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (provider is null)
            return null;
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("PKCS#11 module")
                {
                    Patterns = OperatingSystem.IsWindows() ? ["*.dll"] : ["*.so", "*.dylib", "*.dll"]
                },
                new FilePickerFileType("All files") { Patterns = ["*"] }
            ]
        });
        return files.Count > 0 ? files[0].Path.LocalPath : null;
    }
}
