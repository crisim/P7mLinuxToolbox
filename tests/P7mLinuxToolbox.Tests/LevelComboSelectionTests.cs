// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia.Controls;
using Avalonia.Headless;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.ViewModels;
using P7mLinuxToolbox.Gui.Views;

namespace P7mLinuxToolbox.Tests;

/// <summary>Task 17: the level ComboBox keeps its selection across language switches (stable option identity).</summary>
public sealed class LevelComboSelectionTests
{
    [Fact]
    public async Task Real_combo_keeps_selection_across_language_switch()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(LevelComboSelectionTests).Assembly);
        await session.Dispatch(() =>
        {
            var shell = new MainWindowViewModel(new FakePreviewService());
            var view = new SignView { DataContext = shell.Sign };
            var window = new Window { Content = view, Width = 1100, Height = 700 };
            window.Show();
            try
            {
                window.UpdateLayout();
                var combo = view.FindControl<ComboBox>("LevelComboBox");
                Assert.NotNull(combo);

                shell.Sign.SelectedLevel = shell.Sign.AvailableLevels.First(l => l.Level == AdesLevel.LongTermLt);
                window.UpdateLayout();
                Assert.Equal("B-LT", ((SignLevelOption?)combo.SelectedItem)?.Code);

                shell.SelectedLanguage = "it";
                window.UpdateLayout();
                Assert.Equal(AdesLevel.LongTermLt, shell.Sign.SelectedLevel?.Level);
                Assert.Equal("B-LT", ((SignLevelOption?)combo.SelectedItem)?.Code);
                Assert.Equal(4, combo.ItemCount);

                shell.SelectedLanguage = "en";
                window.UpdateLayout();
                Assert.Equal(AdesLevel.LongTermLt, shell.Sign.SelectedLevel?.Level);
                Assert.Equal("B-LT", ((SignLevelOption?)combo.SelectedItem)?.Code);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }
}
