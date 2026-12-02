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

        var extract = this.FindControl<Button>("ExtractButton");
        if (extract is not null)
            extract.Click += async (_, _) => await ExtractAsync();
    }

    private async Task ExtractAsync()
    {
        if (DataContext is not ExtractViewModel vm || string.IsNullOrWhiteSpace(vm.InputPath))
            return;
        var top = TopLevel.GetTopLevel(this);
        if (top is null)
            return;
        var suggested = System.IO.Path.GetFileNameWithoutExtension(vm.InputPath);
        if (string.IsNullOrWhiteSpace(suggested))
            suggested = "extracted";
        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = vm.Strings.Extract,
            SuggestedFileName = suggested
        });
        if (file is null)
            return;
        await vm.ExtractAsync(vm.InputPath, file.Path.LocalPath);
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
