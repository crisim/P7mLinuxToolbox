// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

/// <summary>Read-only dialog listing the signing certificates found on a tested token or certificate file.</summary>
public partial class CertificateListDialog : Window
{
    public CertificateListDialog()
        : this([], new UiStrings(), string.Empty)
    {
    }

    public CertificateListDialog(
        IReadOnlyList<SigningCertificateInfo> certificates,
        UiStrings strings,
        string hint)
    {
        DataContext = new CertificateListViewModel(certificates, strings, hint);
        InitializeComponent();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
