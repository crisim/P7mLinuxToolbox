// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.ComponentModel;
using P7mLinuxToolbox.Core.Localization;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Localized UI labels. Re-reads resources on every access; call <see cref="Refresh"/> after changing culture.</summary>
public sealed class UiStrings : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string this[string key] => Strings.Get(key);

    public string AppTitle => Strings.Get("Gui_AppTitle");
    public string FileLabel => Strings.Get("Gui_FileLabel");
    public string Browse => Strings.Get("Gui_Browse");
    public string FormatLabel => Strings.Get("Gui_FormatLabel");
    public string LibraryLabel => Strings.Get("Gui_LibraryLabel");
    public string PinLabel => Strings.Get("Gui_PinLabel");
    public string LanguageLabel => Strings.Get("Gui_LanguageLabel");
    public string PreviewTitle => Strings.Get("Gui_PreviewTitle");
    public string PageLabel => Strings.Get("Gui_PageLabel");
    public string PlacementTitle => Strings.Get("Gui_PlacementTitle");
    public string DrawBox => Strings.Get("Gui_DrawBox");
    public string FieldsLabel => Strings.Get("Gui_FieldsLabel");
    public string CoordsHint => Strings.Get("Gui_CoordsHint");
    public string AddBox => Strings.Get("Gui_AddBox");
    public string BoxesLabel => Strings.Get("Gui_BoxesLabel");
    public string PadTitle => Strings.Get("Gui_PadTitle");
    public string ClearPad => Strings.Get("Gui_ClearPad");
    public string StatusReady => Strings.Get("Gui_StatusReady");

    public void Refresh()
    {
        foreach (var name in new[]
        {
            "Item[]", nameof(AppTitle), nameof(FileLabel), nameof(Browse), nameof(FormatLabel),
            nameof(LibraryLabel), nameof(PinLabel), nameof(LanguageLabel), nameof(PreviewTitle),
            nameof(PageLabel), nameof(PlacementTitle), nameof(DrawBox), nameof(FieldsLabel),
            nameof(CoordsHint), nameof(AddBox), nameof(BoxesLabel), nameof(PadTitle),
            nameof(ClearPad), nameof(StatusReady)
        })
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
