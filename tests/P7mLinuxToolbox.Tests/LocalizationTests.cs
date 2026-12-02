// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using P7mLinuxToolbox.Core.Localization;

namespace P7mLinuxToolbox.Tests;

public sealed class LocalizationTests
{
    [Fact]
    public void Resolves_english_by_default_and_italian_when_requested()
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            Assert.Equal("Commands:", Strings.Cli_Help_Commands);
            Assert.Equal("Unknown command 'bad'.", Strings.Cli_Error_UnknownCommand("bad"));

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("it");
            Assert.Equal("Comandi:", Strings.Cli_Help_Commands);
            Assert.Equal("Comando sconosciuto 'bad'.", Strings.Cli_Error_UnknownCommand("bad"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }
}
