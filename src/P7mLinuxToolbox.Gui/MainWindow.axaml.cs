// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
        BrandTheme.AttachImagePair(this, "LightBrandLogo", "DarkBrandLogo");
        ApplyWindowIcon();
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private void ApplyWindowIcon()
    {
        using var stream = AssetLoader.Open(
            new Uri("avares://P7mLinuxToolbox.Gui/Assets/app-icon.ico"));
        Icon = new WindowIcon(stream);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not MainWindowViewModel shell)
            return;
        // Note: DataTransfer.Items holds IDataTransferItem wrappers, not files;
        // TryGetFiles() performs the correct extraction.
        var file = e.DataTransfer.TryGetFiles()?.OfType<IStorageFile>().FirstOrDefault();
        string? path = null;
        try
        {
            path = file?.Path.LocalPath;
        }
        catch
        {
            path = null;
        }
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return;
        shell.ShowSign();
        var bytes = await File.ReadAllBytesAsync(path);
        await shell.Sign.LoadDocumentAutoAsync(bytes, path);
        e.Handled = true;
    }
}
