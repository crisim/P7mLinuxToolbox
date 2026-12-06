// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.ViewModels;
using P7mLinuxToolbox.Gui.Views;

namespace P7mLinuxToolbox.Tests;

public sealed class ConfigViewTests
{
    [Fact]
    public async Task Config_view_renders_general_signing_and_tsa_with_plugin_tabs()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(ConfigViewTests).Assembly);
        await session.Dispatch(() =>
        {
            var directory = Path.Combine(Path.GetTempPath(), $"p7m-configview-{Guid.NewGuid():N}");
            Directory.CreateDirectory(directory);
            try
            {
                var shell = new MainWindowViewModel(
                    new FakePreviewService(),
                    pluginSource: () => [new FakeSettingsPlugin()],
                    catalogPath: Path.Combine(directory, "tsa-providers.json"));
                var view = new ConfigView { DataContext = shell.ConfigView };
                var window = new Window { Content = view, Width = 800, Height = 600 };
                window.Show();
                try
                {
                    window.UpdateLayout();
                    var sections = view.FindControl<TabControl>("ConfigSections");
                    Assert.NotNull(sections);
                    Assert.Equal(3, sections.ItemCount);

                    sections.SelectedIndex = 1;
                    window.UpdateLayout();

                    var signing = view
                        .GetLogicalDescendants()
                        .OfType<TabControl>()
                        .FirstOrDefault(t => t.Name == "SigningTabControl");
                    Assert.NotNull(signing);
                    Assert.Equal(3, signing.ItemCount);

                    shell.SelectedLanguage = "it";
                    window.UpdateLayout();
                    Assert.Equal("Generale", ((TabItem)sections.Items[0]!).Header);
                    Assert.Equal("Firma", ((TabItem)sections.Items[1]!).Header);
                    Assert.Equal("TSA", ((TabItem)sections.Items[2]!).Header);
                    shell.SelectedLanguage = "en";
                }
                finally
                {
                    shell.SelectedLanguage = "en";
                    window.Close();
                }
            }
            finally
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Pfx_config_view_renders_the_transient_password_test()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(ConfigViewTests).Assembly);
        await session.Dispatch(() =>
        {
            var viewModel = new PfxConfigViewModel(new UiStrings(), new SigningProfileCatalog());
            var view = new PfxConfigView { DataContext = viewModel };
            var window = new Window { Content = view, Width = 800, Height = 600 };
            window.Show();
            try
            {
                window.UpdateLayout();

                var testButton = view
                    .GetVisualDescendants()
                    .OfType<Button>()
                    .FirstOrDefault(button => button.Name == "TestPfxButton");
                Assert.NotNull(testButton);
                Assert.Same(viewModel.TestCommand, testButton.Command);

                var passwordBox = view
                    .GetVisualDescendants()
                    .OfType<TextBox>()
                    .FirstOrDefault(box => box.Name == "PfxTestPasswordBox");
                Assert.NotNull(passwordBox);
                Assert.Equal('•', passwordBox.PasswordChar);

                viewModel.Password = "p@ss";
                Assert.Equal("p@ss", passwordBox.Text);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }
}
