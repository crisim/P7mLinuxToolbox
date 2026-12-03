// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

// Plugin-owned settings view model. Keep only non-secret connection settings here:
// credentials and OTP belong to the sign-time login view. The host renders this view
// on its Config page but never reads or stores the values: persist them yourself
// (for example in ~/.config/P7mLinuxToolbox/<plugin-id>.json) and load them in
// ConnectAsync. CLI users pass the same keys with --plugin-opt.

using System.ComponentModel;

namespace P7mLinuxToolbox.Plugin.Template;

public sealed class TemplateSettingsViewModel : INotifyPropertyChanged
{
    private string _endpoint = "https://example.test/sign";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Endpoint
    {
        get => _endpoint;
        set
        {
            if (EqualityComparer<string>.Default.Equals(_endpoint, value))
                return;
            _endpoint = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Endpoint)));
            // TODO: save the value in your plugin's own settings store.
        }
    }
}
