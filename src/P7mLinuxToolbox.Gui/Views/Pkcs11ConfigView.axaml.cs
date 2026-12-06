// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

public partial class Pkcs11ConfigView : UserControl
{
    private bool _scanned;
    private Pkcs11ConfigViewModel? _viewModel;

    public Pkcs11ConfigView()
    {
        InitializeComponent();

        var browseDriver = this.FindControl<Button>("BrowseDriverButton");
        if (browseDriver is not null)
            browseDriver.Click += async (_, _) => await BrowseDriverAsync();

        var browseLibrary = this.FindControl<Button>("BrowseLibraryButton");
        if (browseLibrary is not null)
            browseLibrary.Click += async (_, _) => await BrowseLibraryAsync();

        DataContextChanged += (_, _) => AttachViewModel();
        AttachedToVisualTree += async (_, _) => await AutoScanAsync();
        AttachViewModel();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void AttachViewModel()
    {
        if (_viewModel is not null)
            _viewModel.CertificatesTested -= OnCertificatesTested;

        _viewModel = DataContext as Pkcs11ConfigViewModel;
        if (_viewModel is not null)
            _viewModel.CertificatesTested += OnCertificatesTested;
    }

    private void OnCertificatesTested(object? sender, IReadOnlyList<SigningCertificateInfo> certificates)
    {
        if (certificates.Count > 0)
            _ = ShowCertificatesAsync(certificates);
    }

    private async Task ShowCertificatesAsync(IReadOnlyList<SigningCertificateInfo> certificates)
    {
        var strings = _viewModel?.Strings ?? new UiStrings();
        var dialog = new CertificateListDialog(certificates, strings, strings.CertificateListHint);
        if (TopLevel.GetTopLevel(this) is Window owner)
            await dialog.ShowDialog(owner);
        else
            dialog.Show();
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
