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
    public static string Cli_Help_TestFiles => Get(nameof(Cli_Help_TestFiles));
    public static string Cli_Help_PadesSign => Get(nameof(Cli_Help_PadesSign));
    public static string Cli_Help_PadesVerify => Get(nameof(Cli_Help_PadesVerify));
    public static string Cli_Help_PadesFields => Get(nameof(Cli_Help_PadesFields));
    public static string Cli_Help_XadesSign => Get(nameof(Cli_Help_XadesSign));
    public static string Cli_Help_XadesVerify => Get(nameof(Cli_Help_XadesVerify));
    public static string Cli_Help_XadesCountersign => Get(nameof(Cli_Help_XadesCountersign));
    public static string Cli_Error_PluginNotFound(string id) => Format(nameof(Cli_Error_PluginNotFound), id);
    public static string Plugin_Skipped(string path, string message) => Format(nameof(Plugin_Skipped), path, message);
    public static string Cli_Error_TooManyCredentials => Get(nameof(Cli_Error_TooManyCredentials));
    public static string Cli_Error_InvalidPackaging(string value) => Format(nameof(Cli_Error_InvalidPackaging), value);
    public static string Cli_Error_MissingVisibleRect => Get(nameof(Cli_Error_MissingVisibleRect));
    public static string Cli_Error_UnknownCommand(string command) => Format(nameof(Cli_Error_UnknownCommand), command);
    public static string Cli_Error_MissingOption(string name) => Format(nameof(Cli_Error_MissingOption), name);
    public static string Cli_Help_Tsa => Get(nameof(Cli_Help_Tsa));
    public static string Cli_Help_TsaSign => Get(nameof(Cli_Help_TsaSign));
    public static string Cli_Error_TsaRequired(string level) => Format(nameof(Cli_Error_TsaRequired), level);
    public static string Cli_Error_InvalidLevel(string value) => Format(nameof(Cli_Error_InvalidLevel), value);
    public static string Cli_Tsa_ListHeader => Get(nameof(Cli_Tsa_ListHeader));
    public static string Cli_Tsa_Selected => Get(nameof(Cli_Tsa_Selected));
    public static string Cli_Tsa_NotQualified => Get(nameof(Cli_Tsa_NotQualified));
    public static string Cli_Verify_ReportSaved(string path) => Format(nameof(Cli_Verify_ReportSaved), path);
    public static string Gui_TsaLabel => Get(nameof(Gui_TsaLabel));
    public static string Gui_TsaNone => Get(nameof(Gui_TsaNone));
    public static string Gui_TsaAdd => Get(nameof(Gui_TsaAdd));
    public static string Gui_TsaRemove => Get(nameof(Gui_TsaRemove));
    public static string Gui_TsaSave => Get(nameof(Gui_TsaSave));
    public static string Gui_TsaName => Get(nameof(Gui_TsaName));
    public static string Gui_TsaUrl => Get(nameof(Gui_TsaUrl));
    public static string Gui_TsaDescription => Get(nameof(Gui_TsaDescription));
    public static string Gui_TsaWarning => Get(nameof(Gui_TsaWarning));
    public static string Gui_TsaSelected => Get(nameof(Gui_TsaSelected));
    public static string Gui_LevelLabel => Get(nameof(Gui_LevelLabel));
    public static string Gui_SelectedTsaLabel => Get(nameof(Gui_SelectedTsaLabel));
    public static string Gui_TsaProviders => Get(nameof(Gui_TsaProviders));
    public static string Gui_TsaId => Get(nameof(Gui_TsaId));
    public static string Gui_TsaQualifiedClaim => Get(nameof(Gui_TsaQualifiedClaim));
    public static string Gui_TsaStatus => Get(nameof(Gui_TsaStatus));
    public static string Gui_LevelDesc_BB => Get(nameof(Gui_LevelDesc_BB));
    public static string Gui_LevelDesc_BT => Get(nameof(Gui_LevelDesc_BT));
    public static string Gui_LevelDesc_BLT => Get(nameof(Gui_LevelDesc_BLT));
    public static string Gui_LevelDesc_BLTA => Get(nameof(Gui_LevelDesc_BLTA));
    public static string Gui_TsaHint => Get(nameof(Gui_TsaHint));
    public static string Gui_TsaMissingWarning => Get(nameof(Gui_TsaMissingWarning));
    public static string Gui_MethodPkcs11 => Get(nameof(Gui_MethodPkcs11));
    public static string Gui_MethodPfx => Get(nameof(Gui_MethodPfx));
    public static string Gui_Ok => Get(nameof(Gui_Ok));
    public static string Gui_Cancel => Get(nameof(Gui_Cancel));
    public static string Gui_PluginNotFound(string id) => Format(nameof(Gui_PluginNotFound), id);
    public static string Gui_PluginUsername => Get(nameof(Gui_PluginUsername));
    public static string Gui_PluginPassword => Get(nameof(Gui_PluginPassword));
    public static string Gui_PluginOtp => Get(nameof(Gui_PluginOtp));
    public static string Gui_PluginSettings => Get(nameof(Gui_PluginSettings));
    public static string Gui_PluginSettingsNone => Get(nameof(Gui_PluginSettingsNone));
    public static string Gui_ConfigGeneral => Get(nameof(Gui_ConfigGeneral));
    public static string Gui_ConfigSigning => Get(nameof(Gui_ConfigSigning));
    public static string Gui_ConfigTsa => Get(nameof(Gui_ConfigTsa));
    public static string Gui_ConfigSigningPkcs11 => Get(nameof(Gui_ConfigSigningPkcs11));
    public static string Gui_ConfigSigningPfx => Get(nameof(Gui_ConfigSigningPfx));
    public static string Gui_SigningPinHint => Get(nameof(Gui_SigningPinHint));
    public static string Gui_SmartCardScanTitle => Get(nameof(Gui_SmartCardScanTitle));
    public static string Gui_SmartCardScanHint => Get(nameof(Gui_SmartCardScanHint));
    public static string Gui_SmartCardScan => Get(nameof(Gui_SmartCardScan));
    public static string Gui_SmartCardScanning => Get(nameof(Gui_SmartCardScanning));
    public static string Gui_SmartCardDetected => Get(nameof(Gui_SmartCardDetected));
    public static string Gui_SmartCardNone => Get(nameof(Gui_SmartCardNone));
    public static string Gui_SmartCardSaved => Get(nameof(Gui_SmartCardSaved));
    public static string Gui_SmartCardSavedNone => Get(nameof(Gui_SmartCardSavedNone));
    public static string Gui_SmartCardScanFailed(string message) => Format(nameof(Gui_SmartCardScanFailed), message);
    public static string Gui_SmartCardFound(int count) => Format(nameof(Gui_SmartCardFound), count);
    public static string Gui_SmartCardUnavailable => Get(nameof(Gui_SmartCardUnavailable));
    public static string Gui_SmartCardEditor => Get(nameof(Gui_SmartCardEditor));
    public static string Gui_SmartCardNameLabel => Get(nameof(Gui_SmartCardNameLabel));
    public static string Gui_SmartCardAtrLabel => Get(nameof(Gui_SmartCardAtrLabel));
    public static string Gui_SmartCardDriverLabel => Get(nameof(Gui_SmartCardDriverLabel));
    public static string Gui_SmartCardSave => Get(nameof(Gui_SmartCardSave));
    public static string Gui_SmartCardRemove => Get(nameof(Gui_SmartCardRemove));
    public static string Gui_SmartCardUseDriver => Get(nameof(Gui_SmartCardUseDriver));
    public static string Gui_SmartCardNeedName => Get(nameof(Gui_SmartCardNeedName));
    public static string Gui_SmartCardNeedDriver => Get(nameof(Gui_SmartCardNeedDriver));
    public static string Gui_SmartCardSavedStatus => Get(nameof(Gui_SmartCardSavedStatus));
    public static string Gui_SmartCardRemovedStatus => Get(nameof(Gui_SmartCardRemovedStatus));
    public static string Gui_SmartCardDriverApplied(string name) => Format(nameof(Gui_SmartCardDriverApplied), name);
    public static string Gui_PfxProfiles => Get(nameof(Gui_PfxProfiles));
    public static string Gui_PfxPasswordHint => Get(nameof(Gui_PfxPasswordHint));
    public static string Gui_PfxNone => Get(nameof(Gui_PfxNone));
    public static string Gui_PfxNameLabel => Get(nameof(Gui_PfxNameLabel));
    public static string Gui_PfxFileLabel => Get(nameof(Gui_PfxFileLabel));
    public static string Gui_PfxAdd => Get(nameof(Gui_PfxAdd));
    public static string Gui_PfxRemove => Get(nameof(Gui_PfxRemove));
    public static string Gui_PfxNeedName => Get(nameof(Gui_PfxNeedName));
    public static string Gui_PfxNeedPath => Get(nameof(Gui_PfxNeedPath));
    public static string Gui_PfxMissing(string path) => Format(nameof(Gui_PfxMissing), path);
    public static string Gui_PfxAddedStatus => Get(nameof(Gui_PfxAddedStatus));
    public static string Gui_PfxRemovedStatus => Get(nameof(Gui_PfxRemovedStatus));
    public static string Gui_RemoveBox => Get(nameof(Gui_RemoveBox));
    public static string Gui_ShowManualBoxControls => Get(nameof(Gui_ShowManualBoxControls));
    public static string Gui_InvalidRectangle => Get(nameof(Gui_InvalidRectangle));
    public static string Gui_ImageLabel => Get(nameof(Gui_ImageLabel));
    public static string Gui_ImageNone => Get(nameof(Gui_ImageNone));
    public static string Gui_ImageFromFile => Get(nameof(Gui_ImageFromFile));
    public static string Gui_ImageHandwritten => Get(nameof(Gui_ImageHandwritten));
    public static string Gui_FitWidth => Get(nameof(Gui_FitWidth));
    public static string Gui_FitPage => Get(nameof(Gui_FitPage));
    public static string Gui_SignCancelled => Get(nameof(Gui_SignCancelled));
    public static string Gui_ImageMissing => Get(nameof(Gui_ImageMissing));
    public static string Gui_InvisibleSignTitle => Get(nameof(Gui_InvisibleSignTitle));
    public static string Gui_InvisibleSignMessage => Get(nameof(Gui_InvisibleSignMessage));
}
