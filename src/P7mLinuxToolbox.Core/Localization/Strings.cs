// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using System.Resources;

namespace P7mLinuxToolbox.Core.Localization;

/// <summary>Central access to localizable user-facing strings. Default culture is English; add Strings.&lt;culture&gt;.resx for translations.</summary>
public static class Strings
{
    private static readonly ResourceManager Rm = new("P7mLinuxToolbox.Core.Localization.Strings", typeof(Strings).Assembly);

    public static string Get(string name) => Rm.GetString(name, CultureInfo.CurrentUICulture) ?? name;

    public static string Format(string name, params object[] args) =>
        string.Format(CultureInfo.CurrentUICulture, Get(name), args);

    public static string Cli_Help_Header => Get(nameof(Cli_Help_Header));
    public static string Cli_Help_Commands => Get(nameof(Cli_Help_Commands));
    public static string Cli_Help_Sign => Get(nameof(Cli_Help_Sign));
    public static string Cli_Help_Verify => Get(nameof(Cli_Help_Verify));
    public static string Cli_Help_Extract => Get(nameof(Cli_Help_Extract));
    public static string Cli_Help_Countersign => Get(nameof(Cli_Help_Countersign));
    public static string Cli_Help_Tokens => Get(nameof(Cli_Help_Tokens));
    public static string Cli_Help_Plugins => Get(nameof(Cli_Help_Plugins));
    public static string Cli_Help_PadesSign => Get(nameof(Cli_Help_PadesSign));
    public static string Cli_Help_PadesVerify => Get(nameof(Cli_Help_PadesVerify));
    public static string Cli_Help_PadesFields => Get(nameof(Cli_Help_PadesFields));
    public static string Cli_Help_XadesSign => Get(nameof(Cli_Help_XadesSign));
    public static string Cli_Help_XadesVerify => Get(nameof(Cli_Help_XadesVerify));
    public static string Cli_Help_XadesCountersign => Get(nameof(Cli_Help_XadesCountersign));
    public static string Cli_Error_PluginNotFound(string id) => Format(nameof(Cli_Error_PluginNotFound), id);
    public static string Cli_Error_TooManyCredentials => Get(nameof(Cli_Error_TooManyCredentials));
    public static string Cli_Error_InvalidPackaging(string value) => Format(nameof(Cli_Error_InvalidPackaging), value);
    public static string Cli_Error_MissingVisibleRect => Get(nameof(Cli_Error_MissingVisibleRect));
    public static string Cli_Error_UnknownCommand(string command) => Format(nameof(Cli_Error_UnknownCommand), command);
    public static string Cli_Error_MissingOption(string name) => Format(nameof(Cli_Error_MissingOption), name);
}
