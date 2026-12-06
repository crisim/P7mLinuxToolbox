// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Gui.Services;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui;

public partial class MainWindow : Window
{
    private readonly string _settingsPath;
    private readonly CheckBox? _themeSwitch;
    private bool _syncingTheme;

    public MainWindow() : this(null)
    {
    }

    public MainWindow(string? settingsPath)
    {
        _settingsPath = settingsPath ?? GuiSettingsStore.DefaultPath();
        var settings = GuiSettingsStore.Load(_settingsPath);
        ApplySavedTheme(settings.Theme);
        InitializeComponent();
        DataContext = new MainWindowViewModel(
            initialLanguage: settings.Language,
            persistLanguage: PersistLanguage,
            signingProfilesPath: Path.Combine(Path.GetDirectoryName(_settingsPath)!, "signing-profiles.json"),
            smartCardReader: new PcscSmartCardReaderService(),
            tokenScanner: new Pkcs11TokenScanner(),
            cardTester: new Pkcs11CardTester(),
            pfxTester: new PfxCertificateTester());
        _themeSwitch = this.FindControl<CheckBox>("ThemeSwitch");
        if (_themeSwitch is not null)
            _themeSwitch.IsCheckedChanged += (_, _) => OnThemeSwitchChanged();
        BrandTheme.AttachImagePair(this, "LightBrandLogo", "DarkBrandLogo");
        ActualThemeVariantChanged += (_, _) => SyncThemeSwitch();
        AttachedToVisualTree += (_, _) => SyncThemeSwitch();
        SyncThemeSwitch();
        ApplyWindowIcon();
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private void ApplySavedTheme(string? theme)
    {
        var variant = theme?.Trim().ToLowerInvariant() switch
        {
            "dark" => ThemeVariant.Dark,
            "light" => ThemeVariant.Light,
            _ => null
        };
        if (variant is null)
            return;
        if (Application.Current is { } app)
            app.RequestedThemeVariant = variant;
        else
            RequestedThemeVariant = variant;
    }

    private void OnThemeSwitchChanged()
    {
        if (_syncingTheme)
            return;

        var dark = _themeSwitch?.IsChecked == true;
        var variant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        if (Application.Current is { } app)
            app.RequestedThemeVariant = variant;
        else
            RequestedThemeVariant = variant;

        PersistSettings(settings => settings.Theme = dark
            ? GuiSettingsStore.DarkTheme
            : GuiSettingsStore.LightTheme);
    }

    private void PersistLanguage(string language)
        => PersistSettings(settings => settings.Language = language);

    private void PersistSettings(Action<GuiSettings> update)
    {
        try
        {
            var settings = GuiSettingsStore.Load(_settingsPath);
            update(settings);
            GuiSettingsStore.Save(settings, _settingsPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // UI preferences must keep working even when the config directory is read-only.
        }
    }

    private void SyncThemeSwitch()
    {
        if (_themeSwitch is null)
            return;

        _syncingTheme = true;
        try
        {
            _themeSwitch.IsChecked = ActualThemeVariant == ThemeVariant.Dark;
        }
        finally
        {
            _syncingTheme = false;
        }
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
