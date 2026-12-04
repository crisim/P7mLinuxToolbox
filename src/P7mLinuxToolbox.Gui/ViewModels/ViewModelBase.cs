// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Host view-model base built on <see cref="ObservableObject"/> from CommunityToolkit.Mvvm.</summary>
public abstract class ViewModelBase : ObservableObject
{
    /// <summary>Sets a backing field and raises <see cref="ObservableObject.PropertyChanged"/> when the value changes.</summary>
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null) =>
        SetProperty(ref field, value, name);

    /// <summary>Raises <see cref="ObservableObject.PropertyChanged"/> for the given (or calling) member.</summary>
    protected void Raise([CallerMemberName] string? name = null) => OnPropertyChanged(name);
}
