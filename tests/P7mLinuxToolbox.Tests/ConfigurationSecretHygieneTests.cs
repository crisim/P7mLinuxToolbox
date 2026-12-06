// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

/// <summary>Guards the rule that secrets never live on a type that is written to disk.</summary>
public sealed class ConfigurationSecretHygieneTests
{
    private static readonly Type[] PersistedConfigurationTypes =
    [
        typeof(ToolConfig),
        typeof(SigningProfileCatalog),
        typeof(SmartCardProfile),
        typeof(PfxProfile),
        typeof(TsaCatalog),
        typeof(TsaProvider),
        typeof(GuiSettings)
    ];

    [Fact]
    public void Persisted_configuration_types_expose_no_pin_or_password_property()
    {
        foreach (var type in PersistedConfigurationTypes)
        {
            var propertyNames = type.GetProperties()
                .Select(property => property.Name)
                .ToArray();

            Assert.DoesNotContain(
                propertyNames,
                name => name.Contains("pin", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(
                propertyNames,
                name => name.Contains("password", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Session_secrets_live_on_the_view_models_that_collect_them()
    {
        // The PIN and PFX password are transient page state, not shell configuration.
        Assert.Contains(
            typeof(SignViewModel).GetProperties(),
            property => property.Name == "Pin");
        Assert.Contains(
            typeof(SignViewModel).GetProperties(),
            property => property.Name == "PfxPassword");
        Assert.Contains(
            typeof(Pkcs11ConfigViewModel).GetProperties(),
            property => property.Name == "Pin");
        Assert.Contains(
            typeof(PfxConfigViewModel).GetProperties(),
            property => property.Name == "Password");
    }
}
