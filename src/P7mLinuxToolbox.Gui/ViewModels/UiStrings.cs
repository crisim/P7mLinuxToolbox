// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using CommunityToolkit.Mvvm.ComponentModel;
using P7mLinuxToolbox.Core.Localization;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Localized UI labels. Re-reads resources on every access; call <see cref="Refresh"/> after changing culture.</summary>
public sealed class UiStrings : ObservableObject
{
    public string this[string key] => Strings.Get(key);

    public string AppTitle => Strings.Get("Gui_AppTitle");
    public string FileLabel => Strings.Get("Gui_FileLabel");
    public string Browse => Strings.Get("Gui_Browse");
    public string FormatLabel => Strings.Get("Gui_FormatLabel");
    public string LibraryLabel => Strings.Get("Gui_LibraryLabel");
    public string PinLabel => Strings.Get("Gui_PinLabel");
    public string LanguageLabel => Strings.Get("Gui_LanguageLabel");
    public string ThemeDark => Strings.Get("Gui_ThemeDark");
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
    public string Sign => Strings.Get("Gui_Sign");
    public string Verify => Strings.Get("Gui_Verify");
    public string Extract => Strings.Get("Gui_Extract");
    public string Config => Strings.Get("Gui_Config");
    public string Back => Strings.Get("Gui_Back");
    public string HomeTitle => Strings.Get("Gui_HomeTitle");
    public string BrandTagline => Strings.Get("Gui_BrandTagline");
    public string SignTitle => Strings.Get("Gui_SignTitle");
    public string VerifyTitle => Strings.Get("Gui_VerifyTitle");
    public string ExtractTitle => Strings.Get("Gui_ExtractTitle");
    public string ConfigTitle => Strings.Get("Gui_ConfigTitle");
    public string CounterSignNotice => Strings.Get("Gui_CountersignNotice");
    public string OpenInnerFile => Strings.Get("Gui_OpenInnerFile");
    public string OpenFile => Strings.Get("Gui_OpenFile");
    public string OpenFileMissing(string path) => Strings.Format("Gui_OpenFileMissing", path);
    public string OpenFileFailed => Strings.Get("Gui_OpenFileFailed");
    public string ClearSelection => Strings.Get("Gui_ClearSelection");
    public string PfxLabel => Strings.Get("Gui_PfxLabel");
    public string PfxPassword => Strings.Get("Gui_PfxPassword");
    public string PackagingLabel => Strings.Get("Gui_PackagingLabel");
    public string SignAction => Strings.Get("Gui_SignAction");
    public string NeedCredential => Strings.Get("Gui_NeedCredential");
    public string TrustAnchor => Strings.Get("Gui_TrustAnchor");
    public string MethodLabel => Strings.Get("Gui_MethodLabel");
    public string UnsupportedFileType(string ext) => Strings.Format("Gui_UnsupportedFileType", ext);
    public string SignedOk(string path, string level) => Strings.Format("Gui_SignedOk", path, level);
    public string TsaLabel => Strings.Get("Gui_TsaLabel");
    public string TsaNone => Strings.Get("Gui_TsaNone");
    public string TsaAdd => Strings.Get("Gui_TsaAdd");
    public string TsaRemove => Strings.Get("Gui_TsaRemove");
    public string TsaSave => Strings.Get("Gui_TsaSave");
    public string TsaName => Strings.Get("Gui_TsaName");
    public string TsaUrl => Strings.Get("Gui_TsaUrl");
    public string TsaDescription => Strings.Get("Gui_TsaDescription");
    public string TsaWarning => Strings.Get("Gui_TsaWarning");
    public string TsaSelected => Strings.Get("Gui_TsaSelected");
    public string LevelLabel => Strings.Get("Gui_LevelLabel");
    public string SelectedTsaLabel => Strings.Get("Gui_SelectedTsaLabel");
    public string TsaProviders => Strings.Get("Gui_TsaProviders");
    public string TsaId => Strings.Get("Gui_TsaId");
    public string TsaQualifiedClaim => Strings.Get("Gui_TsaQualifiedClaim");
    public string TsaStatus => Strings.Get("Gui_TsaStatus");
    public string LevelDescBB => Strings.Get("Gui_LevelDesc_BB");
    public string LevelDescBT => Strings.Get("Gui_LevelDesc_BT");
    public string LevelDescBLT => Strings.Get("Gui_LevelDesc_BLT");
    public string LevelDescBLTA => Strings.Get("Gui_LevelDesc_BLTA");
    public string TsaHint => Strings.Get("Gui_TsaHint");
    public string TsaMissingWarning => Strings.Get("Gui_TsaMissingWarning");
    public string MethodPkcs11 => Strings.Get("Gui_MethodPkcs11");
    public string MethodPfx => Strings.Get("Gui_MethodPfx");
    public string Ok => Strings.Get("Gui_Ok");
    public string Cancel => Strings.Get("Gui_Cancel");
    public string PluginNotFound(string id) => Strings.Format("Gui_PluginNotFound", id);
    public string PluginSkipped(string path, string message) => Strings.Plugin_Skipped(path, message);
    public string PluginUsername => Strings.Get("Gui_PluginUsername");
    public string PluginPassword => Strings.Get("Gui_PluginPassword");
    public string PluginOtp => Strings.Get("Gui_PluginOtp");
    public string PluginSettings => Strings.Get("Gui_PluginSettings");
    public string PluginSettingsNone => Strings.Get("Gui_PluginSettingsNone");
    public string ConfigGeneral => Strings.Get("Gui_ConfigGeneral");
    public string ConfigSigning => Strings.Get("Gui_ConfigSigning");
    public string ConfigTsa => Strings.Get("Gui_ConfigTsa");
    public string ConfigSigningPkcs11 => Strings.Get("Gui_ConfigSigningPkcs11");
    public string ConfigSigningPfx => Strings.Get("Gui_ConfigSigningPfx");
    public string Pkcs11ModuleHint => Strings.Get("Gui_Pkcs11ModuleHint");
    public string SigningPinHint => Strings.Get("Gui_SigningPinHint");
    public string SmartCardTestTitle => Strings.Get("Gui_SmartCardTestTitle");
    public string SmartCardTestHint => Strings.Get("Gui_SmartCardTestHint");
    public string SmartCardTestPinLabel => Strings.Get("Gui_SmartCardTestPinLabel");
    public string SmartCardTestButton => Strings.Get("Gui_SmartCardTestButton");
    public string SmartCardTestTesting => Strings.Get("Gui_SmartCardTestTesting");
    public string SmartCardTestNoModule => Strings.Get("Gui_SmartCardTestNoModule");
    public string SmartCardTestNoPin => Strings.Get("Gui_SmartCardTestNoPin");
    public string SmartCardTestSuccess(int count) => Strings.Format("Gui_SmartCardTestSuccess", count);
    public string SmartCardTestFailed(string error) => Strings.Format("Gui_SmartCardTestFailed", error);
    public string SmartCardTestPinFailed(string error) => Strings.Format("Gui_SmartCardTestPinFailed", error);
    public string CertificateListTitle => Strings.Get("Gui_CertificateListTitle");
    public string CertificateListHint => Strings.Get("Gui_CertificateListHint");
    public string CertificateLabelFormat(string label) => Strings.Format("Gui_CertificateLabelFormat", label);
    public string CertificateIssuerFormat(string issuer) => Strings.Format("Gui_CertificateIssuerFormat", issuer);
    public string CertificateValidUntilFormat(string value) => Strings.Format("Gui_CertificateValidUntilFormat", value);
    public string CertificateTokenFormat(string token) => Strings.Format("Gui_CertificateTokenFormat", token);
    public string CertificateThumbprintFormat(string thumbprint) => Strings.Format("Gui_CertificateThumbprintFormat", thumbprint);
    public string SmartCardScanTitle => Strings.Get("Gui_SmartCardScanTitle");
    public string SmartCardScanHint => Strings.Get("Gui_SmartCardScanHint");
    public string SmartCardScan => Strings.Get("Gui_SmartCardScan");
    public string SmartCardScanning => Strings.Get("Gui_SmartCardScanning");
    public string SmartCardDetected => Strings.Get("Gui_SmartCardDetected");
    public string SmartCardNone => Strings.Get("Gui_SmartCardNone");
    public string SmartCardSaved => Strings.Get("Gui_SmartCardSaved");
    public string SmartCardSavedNone => Strings.Get("Gui_SmartCardSavedNone");
    public string SmartCardScanFailed(string message) => Strings.Format("Gui_SmartCardScanFailed", message);
    public string SmartCardFound(int count) => Strings.Format("Gui_SmartCardFound", count);
    public string SmartCardUnavailable => Strings.Get("Gui_SmartCardUnavailable");
    public string SmartCardEditor => Strings.Get("Gui_SmartCardEditor");
    public string SmartCardNameLabel => Strings.Get("Gui_SmartCardNameLabel");
    public string SmartCardAtrLabel => Strings.Get("Gui_SmartCardAtrLabel");
    public string SmartCardDriverLabel => Strings.Get("Gui_SmartCardDriverLabel");
    public string SmartCardSave => Strings.Get("Gui_SmartCardSave");
    public string SmartCardRemove => Strings.Get("Gui_SmartCardRemove");
    public string SmartCardUseDriver => Strings.Get("Gui_SmartCardUseDriver");
    public string SmartCardNeedName => Strings.Get("Gui_SmartCardNeedName");
    public string SmartCardNeedDriver => Strings.Get("Gui_SmartCardNeedDriver");
    public string SmartCardSavedStatus => Strings.Get("Gui_SmartCardSavedStatus");
    public string SmartCardRemovedStatus => Strings.Get("Gui_SmartCardRemovedStatus");
    public string SmartCardDriverApplied(string name) => Strings.Format("Gui_SmartCardDriverApplied", name);
    public string SmartCardNoReaders => Strings.Get("Gui_SmartCardNoReaders");
    public string SmartCardLibraryMissing => Strings.Get("Gui_SmartCardLibraryMissing");
    public string SmartCardServiceUnavailable => Strings.Get("Gui_SmartCardServiceUnavailable");
    public string SoftwareTokensFound(int count) => Strings.Format("Gui_SoftwareTokensFound", count);
    public string SoftwareTokenScanFailed(string error) => Strings.Format("Gui_SoftwareTokenScanFailed", error);
    public string PfxProfiles => Strings.Get("Gui_PfxProfiles");
    public string PfxPasswordHint => Strings.Get("Gui_PfxPasswordHint");
    public string PfxNone => Strings.Get("Gui_PfxNone");
    public string PfxNameLabel => Strings.Get("Gui_PfxNameLabel");
    public string PfxFileLabel => Strings.Get("Gui_PfxFileLabel");
    public string PfxAdd => Strings.Get("Gui_PfxAdd");
    public string PfxRemove => Strings.Get("Gui_PfxRemove");
    public string PfxNeedName => Strings.Get("Gui_PfxNeedName");
    public string PfxNeedPath => Strings.Get("Gui_PfxNeedPath");
    public string PfxMissing(string path) => Strings.Format("Gui_PfxMissing", path);
    public string PfxAddedStatus => Strings.Get("Gui_PfxAddedStatus");
    public string PfxRemovedStatus => Strings.Get("Gui_PfxRemovedStatus");
    public string PfxTestTitle => Strings.Get("Gui_PfxTestTitle");
    public string PfxTestHint => Strings.Get("Gui_PfxTestHint");
    public string PfxTestPasswordLabel => Strings.Get("Gui_PfxTestPasswordLabel");
    public string PfxTestButton => Strings.Get("Gui_PfxTestButton");
    public string PfxTestTesting => Strings.Get("Gui_PfxTestTesting");
    public string PfxTestNoFile => Strings.Get("Gui_PfxTestNoFile");
    public string PfxTestNoPassword => Strings.Get("Gui_PfxTestNoPassword");
    public string PfxTestUnavailable => Strings.Get("Gui_PfxTestUnavailable");
    public string PfxTestSuccess(int count) => Strings.Format("Gui_PfxTestSuccess", count);
    public string PfxTestFailed(string error) => Strings.Format("Gui_PfxTestFailed", error);
    public string PfxTestPasswordFailed(string error) => Strings.Format("Gui_PfxTestPasswordFailed", error);
    public string PfxCertificateListHint => Strings.Get("Gui_PfxCertificateListHint");
    public string RemoveBox => Strings.Get("Gui_RemoveBox");
    public string ShowManualBoxControls => Strings.Get("Gui_ShowManualBoxControls");
    public string InvalidRectangle => Strings.Get("Gui_InvalidRectangle");
    public string ImageLabel => Strings.Get("Gui_ImageLabel");
    public string ImageNone => Strings.Get("Gui_ImageNone");
    public string ImageFromFile => Strings.Get("Gui_ImageFromFile");
    public string ImageHandwritten => Strings.Get("Gui_ImageHandwritten");
    public string FitWidth => Strings.Get("Gui_FitWidth");
    public string FitPage => Strings.Get("Gui_FitPage");
    public string SignCancelled => Strings.Get("Gui_SignCancelled");
    public string ImageMissing => Strings.Get("Gui_ImageMissing");
    public string InvisibleSignTitle => Strings.Get("Gui_InvisibleSignTitle");
    public string InvisibleSignMessage => Strings.Get("Gui_InvisibleSignMessage");
    public string SignSavedCardLabel => Strings.Get("Gui_SignSavedCardLabel");
    public string SignCardReady => Strings.Get("Gui_SignCardReady");
    public string SignCardInsert(string name) => Strings.Format("Gui_SignCardInsert", name);
    public string SignCardChecking => Strings.Get("Gui_SignCardChecking");
    public string SignCardUnavailable => Strings.Get("Gui_SignCardUnavailable");
    public string SignCardSelect => Strings.Get("Gui_SignCardSelect");
    public string SignCardNotChecked => Strings.Get("Gui_SignCardNotChecked");
    public string SignNoSavedCards => Strings.Get("Gui_SignNoSavedCards");
    public string SignRefreshCard => Strings.Get("Gui_SignRefreshCard");
    public string SignSavedPfxLabel => Strings.Get("Gui_SignSavedPfxLabel");
    public string SignPfxReady => Strings.Get("Gui_SignPfxReady");
    public string SignPfxMissing(string name) => Strings.Format("Gui_SignPfxMissing", name);
    public string SignPfxSelect => Strings.Get("Gui_SignPfxSelect");
    public string SignNoSavedPfx => Strings.Get("Gui_SignNoSavedPfx");
    public string SignRefreshPfx => Strings.Get("Gui_SignRefreshPfx");

    public void Refresh()
    {
        foreach (var name in new[]
        {
            "Item[]", nameof(AppTitle), nameof(FileLabel), nameof(Browse), nameof(FormatLabel),
            nameof(LibraryLabel), nameof(PinLabel), nameof(LanguageLabel), nameof(ThemeDark), nameof(PreviewTitle),
            nameof(PageLabel), nameof(PlacementTitle), nameof(DrawBox), nameof(FieldsLabel),
            nameof(CoordsHint), nameof(AddBox), nameof(BoxesLabel), nameof(PadTitle),
            nameof(ClearPad), nameof(StatusReady), nameof(Sign), nameof(Verify), nameof(Extract), nameof(Config), nameof(Back), nameof(HomeTitle), nameof(BrandTagline), nameof(SignTitle), nameof(VerifyTitle), nameof(ExtractTitle), nameof(ConfigTitle), nameof(CounterSignNotice), nameof(OpenInnerFile), nameof(OpenFile), nameof(OpenFileMissing), nameof(OpenFileFailed), nameof(ClearSelection), nameof(MethodLabel), nameof(UnsupportedFileType), nameof(PfxLabel), nameof(PfxPassword), nameof(PackagingLabel), nameof(SignAction), nameof(NeedCredential), nameof(SignedOk), nameof(TrustAnchor),
            nameof(TsaLabel), nameof(TsaNone), nameof(TsaAdd), nameof(TsaRemove), nameof(TsaSave),
            nameof(TsaName), nameof(TsaUrl), nameof(TsaDescription), nameof(TsaWarning), nameof(TsaSelected),
            nameof(LevelLabel), nameof(SelectedTsaLabel), nameof(TsaProviders), nameof(TsaId),
            nameof(TsaQualifiedClaim), nameof(TsaStatus), nameof(LevelDescBB), nameof(LevelDescBT),
            nameof(LevelDescBLT), nameof(LevelDescBLTA), nameof(TsaHint), nameof(TsaMissingWarning),
            nameof(MethodPkcs11), nameof(MethodPfx), nameof(Ok), nameof(Cancel),
            nameof(PluginUsername), nameof(PluginPassword), nameof(PluginOtp), nameof(PluginSkipped),
            nameof(PluginSettings), nameof(PluginSettingsNone), nameof(RemoveBox),
            nameof(ConfigGeneral), nameof(ConfigSigning), nameof(ConfigTsa),
            nameof(ConfigSigningPkcs11), nameof(ConfigSigningPfx), nameof(Pkcs11ModuleHint), nameof(SigningPinHint),
            nameof(SmartCardTestTitle), nameof(SmartCardTestHint), nameof(SmartCardTestPinLabel),
            nameof(SmartCardTestButton), nameof(SmartCardTestTesting), nameof(SmartCardTestNoModule),
            nameof(SmartCardTestNoPin), nameof(CertificateListTitle), nameof(CertificateListHint),
            nameof(SmartCardScanTitle), nameof(SmartCardScanHint), nameof(SmartCardScan),
            nameof(SmartCardScanning), nameof(SmartCardDetected), nameof(SmartCardNone),
            nameof(SmartCardSaved), nameof(SmartCardSavedNone), nameof(SmartCardScanFailed),
            nameof(SmartCardFound), nameof(SmartCardUnavailable), nameof(SmartCardEditor),
            nameof(SmartCardNameLabel), nameof(SmartCardAtrLabel), nameof(SmartCardDriverLabel),
            nameof(SmartCardSave), nameof(SmartCardRemove), nameof(SmartCardUseDriver),
            nameof(SmartCardNeedName), nameof(SmartCardNeedDriver), nameof(SmartCardSavedStatus),
            nameof(SmartCardRemovedStatus), nameof(SmartCardDriverApplied),
            nameof(SmartCardNoReaders), nameof(SmartCardLibraryMissing), nameof(SmartCardServiceUnavailable),
            nameof(SoftwareTokensFound), nameof(SoftwareTokenScanFailed),
            nameof(PfxProfiles), nameof(PfxPasswordHint), nameof(PfxNone), nameof(PfxNameLabel),
            nameof(PfxFileLabel), nameof(PfxAdd), nameof(PfxRemove), nameof(PfxNeedName),
            nameof(PfxNeedPath), nameof(PfxMissing), nameof(PfxAddedStatus), nameof(PfxRemovedStatus),
            nameof(PfxTestTitle), nameof(PfxTestHint), nameof(PfxTestPasswordLabel),
            nameof(PfxTestButton), nameof(PfxTestTesting), nameof(PfxTestNoFile),
            nameof(PfxTestNoPassword), nameof(PfxTestUnavailable), nameof(PfxCertificateListHint),
            nameof(ShowManualBoxControls), nameof(InvalidRectangle), nameof(ImageLabel),
            nameof(ImageNone), nameof(ImageFromFile), nameof(ImageHandwritten),
            nameof(FitWidth), nameof(FitPage), nameof(SignCancelled), nameof(ImageMissing),
            nameof(InvisibleSignTitle), nameof(InvisibleSignMessage),
            nameof(SignSavedCardLabel), nameof(SignCardReady), nameof(SignCardChecking),
            nameof(SignCardUnavailable), nameof(SignCardSelect), nameof(SignCardNotChecked),
            nameof(SignNoSavedCards), nameof(SignRefreshCard),
            nameof(SignSavedPfxLabel), nameof(SignPfxReady), nameof(SignPfxSelect),
            nameof(SignNoSavedPfx), nameof(SignRefreshPfx)
        })
            OnPropertyChanged(name);
    }
}
