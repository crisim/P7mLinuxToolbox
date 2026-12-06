// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

public partial class PfxConfigView : UserControl
{
    private PfxConfigViewModel? _viewModel;

    public PfxConfigView()
    {
        InitializeComponent();
        var browse = this.FindControl<Button>("BrowsePfxButton");
        if (browse is not null)
            browse.Click += async (_, _) => await BrowsePfxAsync();

        DataContextChanged += (_, _) => AttachViewModel();
        AttachViewModel();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void AttachViewModel()
    {
        if (_viewModel is not null)
            _viewModel.CertificatesTested -= OnCertificatesTested;

        _viewModel = DataContext as PfxConfigViewModel;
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
        var dialog = new CertificateListDialog(certificates, strings, strings.PfxCertificateListHint);
        if (TopLevel.GetTopLevel(this) is Window owner)
            await dialog.ShowDialog(owner);
        else
            dialog.Show();
    }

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
