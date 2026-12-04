// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.Services;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>What the sign page shows for the currently selected file.</summary>
public enum SignDocumentKind
{
    /// <summary>No file selected: only the browse section is visible.</summary>
    None,

    /// <summary>PDF or PAdES-signed PDF: preview plus placement controls.</summary>
    Pdf,

    /// <summary>CAdES-signed PDF (.p7m/.p7s wrapping a PDF): preview, but no placement controls.</summary>
    CadesPdf,

    /// <summary>Anything else: signing controls plus an Open action, no preview.</summary>
    Other
}

/// <summary>How the preview zoom follows the viewport.</summary>
public enum SignZoomMode
{
    /// <summary>Fixed zoom set with the zoom controls.</summary>
    Manual,
    /// <summary>Page width always fills the viewport; updated on resize.</summary>
    FitWidth,
    /// <summary>Whole page always fits the viewport; updated on resize.</summary>
    FitPage
}

/// <summary>Sign view state: file/format/token selection, PDF preview, and signature placement.</summary>
/// <remarks>Signing actions arrive in Task 12; this ViewModel gathers validated inputs.</remarks>
public sealed class SignViewModel : ViewModelBase
{
    public const double DefaultZoomPercent = 100.0;
    public const double MinZoomPercent = 10.0;
    public const double MaxZoomPercent = 800.0;

    private readonly IPdfPreviewService _preview;
    private readonly IPdfFieldLayoutService _fieldLayouts;
    private readonly PadesOperations _pades = new();
    private readonly CadesOperations _cades = new();
    private readonly ToolConfig _config;
    private readonly string? _catalogPath;
    private readonly Func<IReadOnlyList<ISignaturePlugin>>? _pluginSource;
    private readonly string? _pluginsDir;
    private List<SignLevelOption> _levels = [];
    private TsaProvider? _selectedTsa;
    private IReadOnlyList<ISignaturePlugin> _plugins = [];
    private CredentialMethodOption? _selectedMethod;
    private object? _pluginView;

    private string _inputPath = string.Empty;
    private DocumentFormat _selectedFormat = DocumentFormat.Cades;
    private int _pageCount;
    private int _currentPage = 1;
    private PdfBitmap? _pageImage;
    private string _statusMessage = string.Empty;
    private bool _isPlacingBox;
    private string? _selectedField;
    private double _zoomPercent = DefaultZoomPercent;
    private SignZoomMode _zoomMode = SignZoomMode.FitWidth;
    private double _viewportWidth;
    private double _viewportHeight;
    private double _manualX = 40;
    private double _manualY = 40;
    private double _manualWidth = 180;
    private double _manualHeight = 60;
    private byte[]? _freehandPng;
    private byte[]? _loadedPdf;
    private bool _pdfSigned;
    private string _pfxPath = string.Empty;
    private string _pfxPassword = string.Empty;
    private XadesPackaging _packaging = XadesPackaging.Enveloped;
    private SignDocumentKind _documentKind = SignDocumentKind.None;

    public SignViewModel(
        UiStrings strings,
        ToolConfig config,
        IPdfPreviewService? preview = null,
        string? catalogPath = null,
        Func<IReadOnlyList<ISignaturePlugin>>? pluginSource = null,
        string? pluginsDir = null,
        IPdfFieldLayoutService? fieldLayouts = null)
    {
        Strings = strings;
        _config = config;
        _catalogPath = catalogPath;
        _pluginSource = pluginSource;
        _pluginsDir = pluginsDir;
        _preview = preview ?? new DocnetPdfPreviewService();
        _fieldLayouts = fieldLayouts ?? new PdfPigFieldLayoutService();
        AvailableFormats = [DocumentFormat.Cades, DocumentFormat.Pades, DocumentFormat.Xades];
        Boxes = [];
        AvailableFields = [];
        AvailableTsas = [];
        AvailableMethods = [];
        AvailableImageSources = [];
        StatusMessage = Strings.StatusReady;
        RefreshLevels();
        RefreshTsas();
        RefreshMethods();
        RefreshImageSources();

        GoPreviousPageCommand = new AsyncRelayCommand(ct => GoToPageAsync(CurrentPage - 1, ct));
        GoNextPageCommand = new AsyncRelayCommand(ct => GoToPageAsync(CurrentPage + 1, ct));
        ZoomInCommand = new AsyncRelayCommand(ct => SetZoomAsync(ZoomPercent * 1.25, SignZoomMode.Manual, ct));
        ZoomOutCommand = new AsyncRelayCommand(ct => SetZoomAsync(ZoomPercent / 1.25, SignZoomMode.Manual, ct));
        FitWidthCommand = new AsyncRelayCommand(ct => SetZoomAsync(ZoomPercent, SignZoomMode.FitWidth, ct));
        FitPageCommand = new AsyncRelayCommand(ct => SetZoomAsync(ZoomPercent, SignZoomMode.FitPage, ct));
        AddManualBoxCommand = new RelayCommand(AddManualBox);
        RemoveSelectedBoxCommand = new RelayCommand(RemoveSelectedBox, () => HasBoxes);
        Boxes.CollectionChanged += (_, _) =>
        {
            Raise(nameof(HasBoxes));
            Raise(nameof(CanDrawBox));
            Raise(nameof(CanSelectField));
            Raise(nameof(IsImageSelectionValid));
            RemoveSelectedBoxCommand.NotifyCanExecuteChanged();
        };
    }

    /// <summary>Reports an operation result in the shell status bar.</summary>
    public void SetStatus(string message) => StatusMessage = message;

    private void SetDocumentKind(SignDocumentKind kind)
    {
        if (_documentKind == kind)
            return;
        _documentKind = kind;
        Raise(nameof(DocumentKind));
        Raise(nameof(ShowSigningControls));
        Raise(nameof(ShowPreview));
        Raise(nameof(ShowPlacementControls));
        Raise(nameof(ShowOpen));
    }

    public UiStrings Strings { get; }

    public ToolConfig Config => _config;

    public IReadOnlyList<DocumentFormat> AvailableFormats { get; private set; }

    public IReadOnlyList<SignLevelOption> AvailableLevels => _levels;

    /// <summary>Selected level, matched by value so options rebuilds (language switch) cannot clear it.</summary>
    public SignLevelOption? SelectedLevel
    {
        get => _levels.FirstOrDefault(l => l.Level == _config.SignLevel);
        set
        {
            // Null arrives when the options list is rebuilt; the getter re-matches by value afterwards.
            if (value is null || _config.SignLevel == value.Level)
                return;
            _config.SignLevel = value.Level;
            Raise();
            Raise(nameof(IsTsaSelectionEnabled));
            Raise(nameof(IsTsaMissing));
        }
    }

    public ObservableCollection<TsaProvider> AvailableTsas { get; }

    public ObservableCollection<CredentialMethodOption> AvailableMethods { get; }

    public CredentialMethodOption? SelectedMethod
    {
        get => _selectedMethod;
        set
        {
            // Null write-backs from list resets are ignored; the object is re-matched afterwards.
            if (value is null || !Set(ref _selectedMethod, value))
                return;
            UpdatePluginView();
            Raise(nameof(IsPfxMethod));
            Raise(nameof(IsPkcs11Method));
            Raise(nameof(IsPluginMethod));
        }
    }

    public bool IsPfxMethod => _selectedMethod?.Id == CredentialMethodOption.CertificateFileId;

    public bool IsPkcs11Method => _selectedMethod is null || _selectedMethod.Id == CredentialMethodOption.Pkcs11Id;

    public bool IsPluginMethod => _selectedMethod?.IsPlugin == true;

    /// <summary>Configuration/login view supplied by the selected plugin's DLL (null when it provides none).</summary>
    public object? PluginView
    {
        get => _pluginView;
        private set => Set(ref _pluginView, value);
    }

    /// <summary>Host dialog for plugin login/OTP prompts. Set by the view; null skips interactive prompts.</summary>
    public PluginPromptHandler? PluginPrompt { get; set; }

    /// <summary>Handwriting dialog shown at sign time when the handwritten image source is selected. Set by the view.</summary>
    public Func<Task<byte[]?>>? HandwritingPrompt { get; set; }

    /// <summary>Discovers signature plugins and refreshes the method selector, preserving option instances and selection.</summary>
    public void RefreshMethods()
    {
        var diagnostics = new List<PluginLoadDiagnostic>();
        IReadOnlyList<ISignaturePlugin> plugins = _pluginSource is not null
            ? _pluginSource()
            : PluginLoader.LoadFromDirectory(
                _pluginsDir ?? Path.Combine(AppContext.BaseDirectory, "plugins"),
                diagnostics.Add);
        _plugins = plugins;
        if (diagnostics.Count > 0)
            StatusMessage = string.Join(
                Environment.NewLine,
                diagnostics.Select(d => Strings.PluginSkipped(Path.GetFileName(d.Path), d.Message)));

        var wanted = new List<(string Id, string Name, bool IsPlugin)>
        {
            (CredentialMethodOption.Pkcs11Id, Strings.MethodPkcs11, false),
            (CredentialMethodOption.CertificateFileId, Strings.MethodPfx, false),
        };
        wanted.AddRange(plugins.Select(p => (p.Id, p.DisplayName, true)));

        // Same set: update names in place so the ComboBox never resets its selection.
        if (AvailableMethods.Select(m => m.Id).SequenceEqual(wanted.Select(w => w.Id), StringComparer.OrdinalIgnoreCase))
        {
            for (var i = 0; i < wanted.Count; i++)
                AvailableMethods[i].UpdateName(wanted[i].Name);
            return;
        }

        var previousId = _selectedMethod?.Id;
        AvailableMethods.Clear();
        foreach (var (id, name, isPlugin) in wanted)
            AvailableMethods.Add(new CredentialMethodOption(id, name, isPlugin));

        _selectedMethod = AvailableMethods.FirstOrDefault(m => string.Equals(m.Id, previousId, StringComparison.OrdinalIgnoreCase))
            ?? AvailableMethods[0];
        UpdatePluginView();
        Raise(nameof(SelectedMethod));
        Raise(nameof(IsPfxMethod));
        Raise(nameof(IsPkcs11Method));
        Raise(nameof(IsPluginMethod));
    }

    private void UpdatePluginView()
    {
        if (_selectedMethod?.IsPlugin != true)
        {
            PluginView = null;
            return;
        }

        var plugin = _plugins.FirstOrDefault(p => string.Equals(p.Id, _selectedMethod.Id, StringComparison.OrdinalIgnoreCase));
        if (plugin is null)
        {
            PluginView = null;
            return;
        }

        // A plugin-supplied view (from its own DLL) always wins when present.
        if (plugin is ISignaturePluginViewProvider provider)
        {
            try
            {
                PluginView = provider.CreateConfigurationView() is Avalonia.Controls.Control control ? control : null;
            }
            catch (Exception ex)
            {
                PluginView = null;
                StatusMessage = Sanitize(ex.Message);
            }
            return;
        }

        // Otherwise the host offers a standard auth control, unless the plugin opts out.
        if (plugin is IPluginAuthRequirements requirements && requirements.AuthKind == PluginAuthKind.Custom)
        {
            PluginView = null;
            return;
        }

        var showOtp = plugin is IPluginAuthRequirements withOtp && withOtp.AuthKind == PluginAuthKind.UsernamePasswordOtp;
        PluginView = new PluginStandardAuthViewModel(Strings, showOtp);
    }

    public TsaProvider? SelectedTsa
    {
        get => _selectedTsa;
        set
        {
            if (!Set(ref _selectedTsa, value))
                return;
            _config.TsaUrl = value?.Url;
            Raise(nameof(ConfiguredTsa));
            Raise(nameof(IsTsaMissing));
        }
    }

    public string ConfiguredTsa => _config.TsaUrl ?? Strings.TsaNone;

    /// <summary>TSA selection is only meaningful for levels that embed timestamps.</summary>
    public bool IsTsaSelectionEnabled => _config.SignLevel != AdesLevel.BasicB;

    public bool IsTsaMissing => IsTsaSelectionEnabled && SelectedTsa is null;

    private void EnsureLevels()
    {
        if (_levels.Count > 0)
            return;
        _levels =
        [
            new SignLevelOption(AdesLevel.BasicB, "B-B", "Gui_LevelDesc_BB", Strings),
            new SignLevelOption(AdesLevel.TimestampedT, "B-T", "Gui_LevelDesc_BT", Strings),
            new SignLevelOption(AdesLevel.LongTermLt, "B-LT", "Gui_LevelDesc_BLT", Strings),
            new SignLevelOption(AdesLevel.ArchiveLta, "B-LTA", "Gui_LevelDesc_BLTA", Strings),
        ];
    }

    /// <summary>Refreshes the level descriptions in place (e.g., after a language change); instances never change.</summary>
    public void RefreshLevels()
    {
        EnsureLevels();
        foreach (var option in _levels)
            option.Update();
    }

    /// <summary>Reloads the TSA catalog (e.g., when navigating to this page after Config edits).</summary>
    public void RefreshTsas()
    {
        var catalog = TsaCatalogStore.LoadOrCreate(_catalogPath);
        AvailableTsas.Clear();
        foreach (var provider in catalog.Providers)
            AvailableTsas.Add(provider);
        var current = AvailableTsas.FirstOrDefault(p => string.Equals(p.Url, _config.TsaUrl, StringComparison.OrdinalIgnoreCase));
        if (current is null && catalog.SelectedProvider is { } selected)
            current = AvailableTsas.FirstOrDefault(p => string.Equals(p.Id, selected.Id, StringComparison.OrdinalIgnoreCase));
        current ??= AvailableTsas.FirstOrDefault();
        _selectedTsa = current;
        if (current is not null)
            _config.TsaUrl = current.Url;
        Raise(nameof(SelectedTsa));
        Raise(nameof(ConfiguredTsa));
        Raise(nameof(IsTsaMissing));
    }

    public ObservableCollection<SignatureBox> Boxes { get; }

    public ObservableCollection<string> AvailableFields { get; }

    /// <summary>Preview rectangles for the empty fields, in PDF points. Empty when positions are unknown.</summary>
    public IReadOnlyList<SignatureFieldLayout> FieldLayouts { get; private set; } = [];

    public IAsyncRelayCommand GoPreviousPageCommand { get; }

    public IAsyncRelayCommand GoNextPageCommand { get; }

    public IAsyncRelayCommand ZoomInCommand { get; }

    public IAsyncRelayCommand ZoomOutCommand { get; }

    public IAsyncRelayCommand FitWidthCommand { get; }

    public IAsyncRelayCommand FitPageCommand { get; }

    public double ZoomPercent
    {
        get => _zoomPercent;
        private set
        {
            if (Set(ref _zoomPercent, value))
                Raise(nameof(ZoomLabel));
        }
    }

    public string ZoomLabel => $"{ZoomPercent:0}%";

    public SignZoomMode ZoomMode
    {
        get => _zoomMode;
        private set
        {
            if (Set(ref _zoomMode, value))
            {
                Raise(nameof(IsFitWidthMode));
                Raise(nameof(IsFitPageMode));
            }
        }
    }

    public bool IsFitWidthMode => ZoomMode == SignZoomMode.FitWidth;

    public bool IsFitPageMode => ZoomMode == SignZoomMode.FitPage;

    /// <summary>Applies a zoom, optionally switching the fit mode, and re-renders the current page.</summary>
    public async Task SetZoomAsync(double zoomPercent, SignZoomMode mode, CancellationToken cancellationToken = default)
    {
        ZoomMode = mode;
        var clamped = Math.Clamp(zoomPercent, MinZoomPercent, MaxZoomPercent);
        var changed = Math.Abs(clamped - ZoomPercent) >= 0.5;
        if (mode != SignZoomMode.Manual)
            changed = ApplyFitFromImage() || changed;
        else if (changed)
            ZoomPercent = clamped;
        if (changed)
            await RenderCurrentPageAsync(cancellationToken);
    }

    public IRelayCommand AddManualBoxCommand { get; }

    public IRelayCommand RemoveSelectedBoxCommand { get; }

    public const string ImageSourceNoneId = "img-none";
    public const string ImageSourceFileId = "img-file";
    public const string ImageSourceHandwrittenId = "img-hand";

    public ObservableCollection<CredentialMethodOption> AvailableImageSources { get; }

    public CredentialMethodOption? SelectedImageSource
    {
        get => _selectedImageSource;
        set
        {
            // Null write-backs from list resets are ignored; the object is re-matched afterwards.
            if (value is null || !Set(ref _selectedImageSource, value))
                return;
            if (value.Id != ImageSourceHandwrittenId)
                FreehandPng = null;
            Raise(nameof(IsImageFileSource));
            Raise(nameof(IsImageSelectionValid));
        }
    }

    public bool IsImageFileSource => _selectedImageSource?.Id == ImageSourceFileId;

    public string ImagePath
    {
        get => _imagePath;
        set
        {
            if (Set(ref _imagePath, value))
                Raise(nameof(IsImageSelectionValid));
        }
    }

    /// <summary>Refreshes the signature-image selector, preserving option instances and selection.</summary>
    public void RefreshImageSources()
    {
        var names = new Dictionary<string, string>
        {
            [ImageSourceNoneId] = Strings.ImageNone,
            [ImageSourceFileId] = Strings.ImageFromFile,
            [ImageSourceHandwrittenId] = Strings.ImageHandwritten
        };
        if (AvailableImageSources.Count == 0)
        {
            foreach (var (id, name) in names)
                AvailableImageSources.Add(new CredentialMethodOption(id, name));
            _selectedImageSource = AvailableImageSources[0];
            Raise(nameof(SelectedImageSource));
            Raise(nameof(IsImageFileSource));
            return;
        }
        foreach (var option in AvailableImageSources)
        {
            if (names.TryGetValue(option.Id, out var name))
                option.UpdateName(name);
        }
    }

    /// <summary>AdES level reported by the last successful signature (used by the host for the final status).</summary>
    public string LastAchievedLevel { get; private set; } = string.Empty;

    public string InputPath { get => _inputPath; set => Set(ref _inputPath, value); }
    public DocumentFormat SelectedFormat
    {
        get => _selectedFormat;
        set
        {
            if (Set(ref _selectedFormat, value))
            {
                Raise(nameof(CanPlaceVisibleSignature));
                Raise(nameof(ShowPlacementControls));
                Raise(nameof(IsXadesFormat));
                Raise(nameof(IsImageSelectionValid));
            }
        }
    }

    public string LibraryPath
    {
        get => _config.LibraryPath;
        set { _config.LibraryPath = value; Raise(); }
    }

    public string Pin
    {
        get => _config.Pin;
        set { _config.Pin = value; Raise(); }
    }

    public int PageCount { get => _pageCount; private set => Set(ref _pageCount, value); }
    public int CurrentPage { get => _currentPage; private set => Set(ref _currentPage, value); }
    public PdfBitmap? PageImage { get => _pageImage; private set => Set(ref _pageImage, value); }
    public string StatusMessage { get => _statusMessage; private set => Set(ref _statusMessage, value); }
    public bool IsPlacingBox
    {
        get => _isPlacingBox;
        set
        {
            if (Set(ref _isPlacingBox, value))
            {
                if (value)
                    SelectedField = null;
                Raise(nameof(IsPanning));
            }
        }
    }

    public string? SelectedField
    {
        get => _selectedField;
        set
        {
            if (Set(ref _selectedField, value))
            {
                if (value is not null)
                    IsPlacingBox = false;
                Raise(nameof(IsPanning));
                Raise(nameof(CanDrawBox));
                Raise(nameof(HasSelectedField));
                Raise(nameof(IsImageSelectionValid));
            }
        }
    }

    /// <summary>Whether the document exposes empty signature fields to sign into.</summary>
    public bool HasFields => AvailableFields.Count > 0;

    public bool HasSelectedField => SelectedField is not null;

    /// <summary>Whether any signature box is drawn. Only deletion is allowed in that state.</summary>
    public bool HasBoxes => Boxes.Count > 0;

    /// <summary>Box drawing (canvas or manual) is allowed only with no field selected and no box drawn.</summary>
    public bool CanDrawBox => SelectedField is null && !HasBoxes;

    /// <summary>Field selection is allowed only while no box is drawn.</summary>
    public bool CanSelectField => !HasBoxes;

    /// <summary>True while the preview is in click-drag pan mode (no box drawing, no field targeted).</summary>
    public bool IsPanning => !IsPlacingBox && SelectedField is null;
    public double ManualX { get => _manualX; set => Set(ref _manualX, value); }
    public double ManualY { get => _manualY; set => Set(ref _manualY, value); }
    public double ManualWidth { get => _manualWidth; set => Set(ref _manualWidth, value); }
    public double ManualHeight { get => _manualHeight; set => Set(ref _manualHeight, value); }
    /// <summary>Handwritten signature PNG from the handwriting dialog (null when cancelled or unused).</summary>
    public byte[]? FreehandPng { get => _freehandPng; set => Set(ref _freehandPng, value); }

    public bool HasDocument => PageCount > 0;

    public bool IsCountersign { get; private set; }

    /// <summary>Inner file bytes when a .p7m envelope contains non-PDF content (openable with the OS handler).</summary>
    public byte[]? InnerContent { get; private set; }

    public string? InnerFileName { get; private set; }

    public bool HasExtractedInnerFile => IsCountersign && InnerContent is { Length: > 0 };

    /// <summary>What kind of file is loaded; drives which parts of the page are visible.</summary>
    public SignDocumentKind DocumentKind => _documentKind;

    /// <summary>Signing controls are shown as soon as any file is loaded.</summary>
    public bool ShowSigningControls => _documentKind != SignDocumentKind.None;

    /// <summary>The PDF preview is shown for PDFs and CAdES-signed PDFs.</summary>
    public bool ShowPreview => _documentKind is SignDocumentKind.Pdf or SignDocumentKind.CadesPdf;

    /// <summary>The placement column is shown only for plain PDFs where placement is allowed.</summary>
    public bool ShowPlacementControls => _documentKind == SignDocumentKind.Pdf && CanPlaceVisibleSignature;

    /// <summary>Files without a PDF preview offer an Open action.</summary>
    public bool ShowOpen => _documentKind == SignDocumentKind.Other;

    /// <summary>Visible boxes/images apply to PAdES, and to CAdES only while the PDF is still unsigned.</summary>
    public bool CanPlaceVisibleSignature => SelectedFormat == DocumentFormat.Pades || (SelectedFormat == DocumentFormat.Cades && !_pdfSigned);

    private string _imagePath = string.Empty;

    private CredentialMethodOption? _selectedImageSource;

    public string PfxPath { get => _pfxPath; set => Set(ref _pfxPath, value); }

    public string PfxPassword { get => _pfxPassword; set => Set(ref _pfxPassword, value); }

    public IReadOnlyList<XadesPackaging> PackagingOptions { get; } =
        [XadesPackaging.Enveloped, XadesPackaging.Enveloping, XadesPackaging.Detached];

    public XadesPackaging XadesPackagingOption { get => _packaging; set => Set(ref _packaging, value); }

    public bool IsXadesFormat => SelectedFormat == DocumentFormat.Xades;

    /// <summary>Signs (or countersigns) <paramref name="inputPath"/> into <paramref name="outputPath"/> using the configured credential, then loads the signed document. Returns false on failure.</summary>
    public async Task<bool> SignAsync(string inputPath, string outputPath, CancellationToken cancellationToken = default)
    {
        try
        {
            var content = await File.ReadAllBytesAsync(inputPath, cancellationToken);
            var (certificate, signer, remote) = await LoadCredentialAsync(cancellationToken);
            if (!await EnsureHandwrittenImageAsync())
            {
                StatusMessage = Strings.SignCancelled;
                return false;
            }
            string achievedLevel;

            switch (SelectedFormat)
            {
                case DocumentFormat.Cades:
                {
                    var operations = new CadesOperations();
                    if (IsCountersign)
                    {
                        var counterSigned = await operations.CounterSignAsync(new CadesCounterSignOptions(
                            Signature: content,
                            Signer: signer,
                            SignerIndex: 0,
                            Certificate: certificate,
                            RemoteSigner: remote,
                            Level: _config.SignLevel,
                            TsaUrl: _config.TsaUrl), cancellationToken);
                        await File.WriteAllBytesAsync(outputPath, counterSigned, cancellationToken);
                        achievedLevel = _config.SignLevel.ToString();
                    }
                    else
                    {
                        var signed = await operations.SignAsync(new CadesSignOptions(
                            Content: content,
                            Signer: signer,
                            ContentType: CadesContentType.Enveloped,
                            Level: _config.SignLevel,
                            Certificate: certificate,
                            RemoteSigner: remote,
                            TsaUrl: _config.TsaUrl), cancellationToken);
                        await File.WriteAllBytesAsync(outputPath, signed.Signature, cancellationToken);
                        achievedLevel = signed.AchievedLevel;
                    }
                    break;
                }
                case DocumentFormat.Pades:
                {
                    var operations = new PadesOperations();
                    var signed = await operations.SignAsync(new PadesSignOptions(
                        PdfDocument: content,
                        Signer: signer,
                        Level: _config.SignLevel,
                        Certificate: certificate,
                        VisibleSignature: BuildVisibleSignature(),
                        RemoteSigner: remote,
                        TsaUrl: _config.TsaUrl), cancellationToken);
                    await File.WriteAllBytesAsync(outputPath, signed.SignedPdf, cancellationToken);
                    achievedLevel = signed.AchievedLevel;
                    break;
                }
                case DocumentFormat.Xades:
                {
                    var operations = new XadesOperations();
                    if (IsCountersign)
                    {
                        var counterSigned = await operations.CounterSignAsync(new XadesCounterSignOptions(
                            SignedXml: content,
                            Signer: signer,
                            SignatureId: null,
                            SignerIndex: 0,
                            Certificate: certificate,
                            RemoteSigner: remote,
                            Level: _config.SignLevel,
                            TsaUrl: _config.TsaUrl), cancellationToken);
                        await File.WriteAllBytesAsync(outputPath, counterSigned, cancellationToken);
                        achievedLevel = _config.SignLevel.ToString();
                    }
                    else
                    {
                        var signed = await operations.SignAsync(new XadesSignOptions(
                            Content: content,
                            Signer: signer,
                            Packaging: XadesPackagingOption,
                            Level: _config.SignLevel,
                            Certificate: certificate,
                            RemoteSigner: remote,
                            TsaUrl: _config.TsaUrl), cancellationToken);
                        await File.WriteAllBytesAsync(outputPath, signed.SignedXml, cancellationToken);
                        achievedLevel = signed.AchievedLevel;
                    }
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException(nameof(SelectedFormat));
            }

            LastAchievedLevel = achievedLevel;
            StatusMessage = Strings.SignedOk(outputPath, achievedLevel);
            return true;
        }
        catch (Exception ex)
        {
            StatusMessage = Sanitize(ex.Message);
            return false;
        }
    }

    /// <summary>Whether signing may proceed: a file image source must point at an existing file when the image would be embedded.</summary>
    public bool IsImageSelectionValid =>
        _selectedImageSource?.Id != ImageSourceFileId
        || SelectedFormat != DocumentFormat.Pades
        || (!HasBoxes && SelectedField is null)
        || (!string.IsNullOrWhiteSpace(ImagePath) && File.Exists(ImagePath));

    private PadesVisibleSignatureOptions? BuildVisibleSignature()
    {
        var box = Boxes.FirstOrDefault(b => b.IsSelected) ?? Boxes.FirstOrDefault();
        if (box is null && SelectedField is null)
            return null;
        var (png, jpeg) = LoadSignatureImage();
        return new PadesVisibleSignatureOptions(
            Placement: box is null ? null : new PadesSignatureRect(box.Page, (float)box.X, (float)box.Y, (float)box.Width, (float)box.Height),
            ExistingFieldName: SelectedField,
            Reason: null,
            Location: null,
            ImagePng: png,
            ImageJpeg: jpeg,
            ShowDate: true);
    }

    /// <summary>Collects the handwritten image at sign time; false when the dialog is cancelled or unavailable.</summary>
    private async Task<bool> EnsureHandwrittenImageAsync()
    {
        if (_selectedImageSource?.Id != ImageSourceHandwrittenId)
            return true;
        // The image is only embedded in visible PAdES signatures; otherwise there is nothing to draw.
        if (SelectedFormat != DocumentFormat.Pades || (!HasBoxes && SelectedField is null))
            return true;
        if (HandwritingPrompt is null)
            return false;
        var png = await HandwritingPrompt();
        FreehandPng = png is { Length: > 0 } ? png : null;
        return FreehandPng is not null;
    }

    /// <summary>Loads the selected signature image (file or handwritten dialog result).</summary>
    private (byte[]? Png, byte[]? Jpeg) LoadSignatureImage()
    {
        var source = _selectedImageSource?.Id;
        if (source == ImageSourceHandwrittenId)
            return (FreehandPng is { Length: > 0 } ? FreehandPng : null, null);
        if (source != ImageSourceFileId)
            return (null, null);
        if (string.IsNullOrWhiteSpace(ImagePath))
            throw new InvalidOperationException(Strings.ImageMissing);
        if (!File.Exists(ImagePath))
            throw new InvalidOperationException(Strings.OpenFileMissing(ImagePath));
        var bytes = File.ReadAllBytes(ImagePath);
        return ImagePath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
            || ImagePath.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
            ? (null, bytes)
            : (bytes, null);
    }

    private async Task<(System.Security.Cryptography.X509Certificates.X509Certificate2? Certificate, Pkcs11SignerSpec? Signer, IRemoteSigner? Remote)> LoadCredentialAsync(CancellationToken cancellationToken)
    {
        if (IsPluginMethod && _selectedMethod is not null)
        {
            var plugin = _plugins.FirstOrDefault(p => string.Equals(p.Id, _selectedMethod.Id, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException(Strings.PluginNotFound(_selectedMethod.Id));
            var options = PluginView is IPluginOptionsSource source
                ? source.GetOptions()
                : new Dictionary<string, string?>();
            var remote = await plugin.ConnectAsync(options, PluginPrompt, cancellationToken);
            return (null, null, remote);
        }
        if (IsPfxMethod)
        {
            if (string.IsNullOrWhiteSpace(PfxPath))
                throw new InvalidOperationException(Strings.NeedCredential);
            var password = string.IsNullOrEmpty(PfxPassword) ? null : PfxPassword;
            var certificate = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12(
                File.ReadAllBytes(PfxPath), password,
                System.Security.Cryptography.X509Certificates.X509KeyStorageFlags.EphemeralKeySet);
            return (certificate, null, null);
        }
        if (string.IsNullOrWhiteSpace(_config.LibraryPath))
            throw new InvalidOperationException(Strings.NeedCredential);
        return (null, new Pkcs11SignerSpec(_config.LibraryPath, _config.Pin), null);
    }


    private string Sanitize(string message)
    {
        if (!string.IsNullOrEmpty(PfxPassword))
            message = message.Replace(PfxPassword, "***", StringComparison.Ordinal);
        if (!string.IsNullOrEmpty(_config.Pin))
            message = message.Replace(_config.Pin, "***", StringComparison.Ordinal);
        return message;
    }

    /// <summary>Loads a document: counts PDF pages and renders page 1; for other formats just records the path.</summary>
    public async Task LoadDocumentAsync(byte[] content, string displayPath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        InputPath = displayPath;
        Boxes.Clear();
        SelectedField = null;
        ZoomMode = SignZoomMode.FitWidth;

        if (IsP7mEnvelope(displayPath))
        {
            await LoadCountersignAsync(content, displayPath, cancellationToken);
            SetDocumentKind(PageCount > 0 ? SignDocumentKind.CadesPdf : SignDocumentKind.Other);
            return;
        }

        IsCountersign = false;
        _pdfSigned = false;
        InnerContent = null;
        InnerFileName = null;
        Raise(nameof(HasExtractedInnerFile));
        AvailableFormats = DetectFormat(content, displayPath) switch
        {
            DocumentFormat.Pades => [DocumentFormat.Pades, DocumentFormat.Cades],
            DocumentFormat.Xades => [DocumentFormat.Xades, DocumentFormat.Cades],
            _ => [DocumentFormat.Cades]
        };
        Raise(nameof(AvailableFormats));
        if (!AvailableFormats.Contains(SelectedFormat))
            SelectedFormat = AvailableFormats[0];
        var isPdf = IsPdf(content);
        _pdfSigned = isPdf && await HasPdfSignaturesAsync(content, cancellationToken);
        Raise(nameof(CanPlaceVisibleSignature));
        Raise(nameof(ShowPlacementControls));
        SetDocumentKind(isPdf ? SignDocumentKind.Pdf : SignDocumentKind.Other);
        _loadedPdf = SelectedFormat == DocumentFormat.Pades && isPdf ? content : null;
        Boxes.Clear();
        SelectedField = null;

        if (_loadedPdf is not null)
        {
            PageCount = _preview.GetPageCount(content);
            var emptyFields = await _pades.ListEmptySignatureFieldsAsync(content, cancellationToken);
            FieldLayouts = _fieldLayouts.GetLayouts(content, emptyFields);
            AvailableFields.Clear();
            foreach (var field in OrderFieldsByPosition(emptyFields))
                AvailableFields.Add(field);
            Raise(nameof(FieldLayouts));
            Raise(nameof(HasFields));
            await GoToPageAsync(1, cancellationToken);
            StatusMessage = $"p{CurrentPage}/{PageCount}";
        }
        else
        {
            PageCount = 0;
            PageImage = null;
            AvailableFields.Clear();
            FieldLayouts = [];
            Raise(nameof(FieldLayouts));
            Raise(nameof(HasFields));
            Raise(nameof(HasDocument));
            StatusMessage = displayPath;
        }
        Raise(nameof(HasDocument));
    }

    public async Task GoToPageAsync(int page, CancellationToken cancellationToken = default)
    {
        if (PageCount == 0 || _loadedPdf is null)
            return;
        var target = Math.Clamp(page, 1, PageCount);
        CurrentPage = target;
        await RenderCurrentPageAsync(cancellationToken);
        if (ZoomMode != SignZoomMode.Manual && ApplyFitFromImage())
            await RenderCurrentPageAsync(cancellationToken);
        StatusMessage = $"p{CurrentPage}/{PageCount}";
    }

    /// <summary>Current render scale: 100% means one PDF point per pixel.</summary>
    public double CurrentScale => ZoomPercent / 100.0;

    public async Task OnViewportChangedAsync(double width, double height, CancellationToken cancellationToken = default)
    {
        if (width <= 0 || height <= 0)
            return;
        if (Math.Abs(width - _viewportWidth) < 0.5 && Math.Abs(height - _viewportHeight) < 0.5)
            return;
        _viewportWidth = width;
        _viewportHeight = height;
        if (ZoomMode != SignZoomMode.Manual && PageCount > 0 && _loadedPdf is not null)
        {
            if (ApplyFitFromImage())
                await RenderCurrentPageAsync(cancellationToken);
        }
    }

    private async Task RenderCurrentPageAsync(CancellationToken cancellationToken)
    {
        if (PageCount == 0 || _loadedPdf is null)
            return;
        PageImage = await _preview.RenderPageAsync(_loadedPdf, CurrentPage - 1, CurrentScale, cancellationToken);
    }

    /// <summary>Recomputes the zoom from the active fit mode and the rendered page size. Returns true when it changed.</summary>
    private bool ApplyFitFromImage()
    {
        if (PageImage is null || _viewportWidth <= 0 || _viewportHeight <= 0)
            return false;
        var pageWidth = PageImage.WidthPixels / PageImage.ScaleFactor;
        var pageHeight = PageImage.HeightPixels / PageImage.ScaleFactor;
        if (pageWidth <= 0 || pageHeight <= 0)
            return false;
        var fitted = ZoomMode switch
        {
            SignZoomMode.FitWidth => _viewportWidth / pageWidth * 100.0,
            SignZoomMode.FitPage => Math.Min(_viewportWidth / pageWidth, _viewportHeight / pageHeight) * 100.0,
            _ => ZoomPercent
        };
        fitted = Math.Clamp(fitted, MinZoomPercent, MaxZoomPercent);
        if (Math.Abs(fitted - ZoomPercent) < 0.5)
            return false;
        ZoomPercent = fitted;
        Raise(nameof(ZoomPercent));
        Raise(nameof(ZoomLabel));
        return true;
    }

    /// <summary>Adds a signature box in PDF points; returns null when disallowed or the rectangle is invalid.</summary>
    public SignatureBox? AddBox(double x, double y, double width, double height)
    {
        if (!CanDrawBox || width <= 0 || height <= 0)
            return null;
        var box = new SignatureBox { X = x, Y = y, Width = width, Height = height, Page = CurrentPage };
        foreach (var b in Boxes)
            b.IsSelected = false;
        box.IsSelected = true;
        Boxes.Add(box);
        return box;
    }

    public void AddManualBox()
    {
        var box = AddBox(ManualX, ManualY, ManualWidth, ManualHeight);
        StatusMessage = box is null ? Strings.InvalidRectangle : box.ToString();
    }

    /// <summary>Orders fields by PDF position (page, then top-to-bottom, then left-to-right); unknown positions go last.</summary>
    private IEnumerable<string> OrderFieldsByPosition(IReadOnlyList<string> names)
    {
        var byName = FieldLayouts.ToDictionary(l => l.Name, StringComparer.Ordinal);
        return names
            .OrderBy(n => byName.TryGetValue(n, out var l) ? l.Page : int.MaxValue)
            .ThenByDescending(n => byName.TryGetValue(n, out var l) ? l.Y : double.MinValue)
            .ThenBy(n => byName.TryGetValue(n, out var l) ? l.X : double.MaxValue);
    }

    /// <summary>True when signing would produce an invisible PAdES signature; the view asks for confirmation first.</summary>
    public bool NeedsInvisibleSignatureConfirm =>
        SelectedFormat == DocumentFormat.Pades && !HasBoxes && SelectedField is null;

    /// <summary>Navigates the preview to the selected field's page. Returns false when already there or unknown.</summary>
    public async Task<bool> GoToFieldPageAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedField is null)
            return false;
        var layout = FieldLayouts.FirstOrDefault(l => string.Equals(l.Name, SelectedField, StringComparison.Ordinal));
        if (layout is null || layout.Page == CurrentPage)
            return false;
        await GoToPageAsync(layout.Page, cancellationToken);
        return true;
    }

    /// <summary>Deletes the selected box (or the last one); the only edit allowed while a box exists.</summary>
    public void RemoveSelectedBox()
    {
        var box = Boxes.FirstOrDefault(b => b.IsSelected) ?? Boxes.LastOrDefault();
        if (box is not null)
            Boxes.Remove(box);
    }

    public void SelectBox(SignatureBox? box)
    {
        foreach (var b in Boxes)
            b.IsSelected = ReferenceEquals(b, box);
    }

    public bool RemoveBox(SignatureBox box) => Boxes.Remove(box);

    /// <summary>Suggests an output file name for the Sign save dialog (never overwrites a .p7m input).</summary>
    public string SuggestOutputName(string inputPath)
    {
        var stem = Path.GetFileNameWithoutExtension(inputPath);
        var ext = SelectedFormat switch
        {
            DocumentFormat.Cades => ".p7m",
            DocumentFormat.Pades => ".signed.pdf",
            DocumentFormat.Xades => ".signed.xml",
            _ => ".signed.bin"
        };
        if (IsCountersign)
            stem += ".counter";
        return stem + ext;
    }

    /// <summary>Clears all document state (Back navigation): file, preview, boxes, fields, pad and manual values.</summary>
    public void Reset()
    {
        InputPath = string.Empty;
        SetDocumentKind(SignDocumentKind.None);
        _loadedPdf = null;
        _pdfSigned = false;
        PageCount = 0;
        CurrentPage = 1;
        PageImage = null;
        Boxes.Clear();
        AvailableFields.Clear();
        FieldLayouts = [];
        Raise(nameof(FieldLayouts));
        Raise(nameof(HasFields));
        SelectedField = null;
        IsPlacingBox = false;
        FreehandPng = null;
        ImagePath = string.Empty;
        RefreshImageSources();
        ManualX = 40;
        ManualY = 40;
        ManualWidth = 180;
        ManualHeight = 60;
        AvailableFormats = [DocumentFormat.Cades, DocumentFormat.Pades, DocumentFormat.Xades];
        Raise(nameof(AvailableFormats));
        Raise(nameof(CanPlaceVisibleSignature));
        StatusMessage = Strings.StatusReady;
        Raise(nameof(HasDocument));
    }

    /// <summary>Converts overlay canvas pixels to PDF points (flips Y: PDF origin is bottom-left).</summary>
    public (double X, double Y) CanvasPixelsToPoints(double pixelX, double pixelY)
    {
        var img = PageImage;
        if (img is null)
            return (pixelX / CurrentScale, pixelY / CurrentScale);
        return (pixelX / img.ScaleFactor, (img.HeightPixels - pixelY) / img.ScaleFactor);
    }

    /// <summary>Converts a signature box to overlay canvas pixels (left, top, width, height).</summary>
    public (double Left, double Top, double Width, double Height) PointsToCanvasPixels(SignatureBox box)
    {
        ArgumentNullException.ThrowIfNull(box);
        return PointsToCanvasPixels(box.X, box.Y, box.Width, box.Height);
    }

    /// <summary>Converts a PDF-points rectangle to overlay canvas pixels (left, top, width, height).</summary>
    public (double Left, double Top, double Width, double Height) PointsToCanvasPixels(double x, double y, double width, double height)
    {
        var img = PageImage;
        var scale = img?.ScaleFactor ?? CurrentScale;
        var heightPixels = img?.HeightPixels ?? 0;
        return (x * scale, heightPixels - ((y + height) * scale), width * scale, height * scale);
    }

    /// <summary>Auto-detects the signature format: PDF to PAdES, XML to XAdES, anything else to CAdES.</summary>
    /// <remarks>The user can still switch format afterwards (e.g., PDF to enveloped P7M/CAdES).</remarks>
    public static DocumentFormat DetectFormat(byte[] content, string displayPath)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (IsPdf(content))
            return DocumentFormat.Pades;
        if (IsXml(content))
            return DocumentFormat.Xades;
        var ext = Path.GetExtension(displayPath);
        if (ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            return DocumentFormat.Pades;
        if (ext.Equals(".xml", StringComparison.OrdinalIgnoreCase))
            return DocumentFormat.Xades;
        return DocumentFormat.Cades;
    }

    /// <summary>Loads a document after auto-selecting the format (PDF to PAdES, XML to XAdES, else CAdES).</summary>
    public Task LoadDocumentAutoAsync(byte[] content, string displayPath, CancellationToken cancellationToken = default)
    {
        SelectedFormat = DetectFormat(content, displayPath);
        return LoadDocumentAsync(content, displayPath, cancellationToken);
    }

    /// <summary>Loads a .p7m/.p7s envelope as CAdES countersign; previews the inner PDF when present.</summary>
    private async Task LoadCountersignAsync(byte[] content, string displayPath, CancellationToken cancellationToken)
    {
        IsCountersign = true;
        _pdfSigned = true;
        Raise(nameof(CanPlaceVisibleSignature));
        AvailableFormats = [DocumentFormat.Cades];
        Raise(nameof(AvailableFormats));
        SelectedFormat = DocumentFormat.Cades;
        AvailableFields.Clear();
        FieldLayouts = [];
        Raise(nameof(FieldLayouts));
        Raise(nameof(HasFields));
        Raise(nameof(CanPlaceVisibleSignature));

        InnerContent = null;
        InnerFileName = null;
        try
        {
            var inner = await _cades.ExtractAsync(content, cancellationToken);
            if (IsPdf(inner.Content))
            {
                _loadedPdf = inner.Content;
                PageCount = _preview.GetPageCount(inner.Content);
                await GoToPageAsync(1, cancellationToken);
                StatusMessage = Strings.CounterSignNotice;
                Raise(nameof(HasDocument));
                return;
            }
            InnerContent = inner.Content;
            InnerFileName = Path.GetFileNameWithoutExtension(displayPath);
            Raise(nameof(HasExtractedInnerFile));
        }
        catch (InvalidOperationException)
        {
        }

        _loadedPdf = null;
        PageCount = 0;
        PageImage = null;
        StatusMessage = Strings.CounterSignNotice;
        Raise(nameof(HasDocument));
    }

    private async Task<bool> HasPdfSignaturesAsync(byte[] content, CancellationToken cancellationToken)
    {
        try
        {
            return await _pades.CountSignaturesAsync(content, cancellationToken) > 0;
        }
        catch (Exception)
        {
            // Unparseable content cannot proceed to signing; leave placement enabled.
            return false;
        }
    }

    private static bool IsP7mEnvelope(string displayPath)
    {
        var ext = Path.GetExtension(displayPath);
        return ext.Equals(".p7m", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".p7s", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsPdf(byte[] content) =>
        content.Length > 4 && content[0] == (byte)'%' && content[1] == (byte)'P' && content[2] == (byte)'D' && content[3] == (byte)'F';

    private static bool IsXml(byte[] content)
    {
        var i = 0;
        // Skip UTF-8 BOM.
        if (content.Length >= 3 && content[0] == 0xEF && content[1] == 0xBB && content[2] == 0xBF)
            i = 3;
        while (i < content.Length && char.IsWhiteSpace((char)content[i]))
            i++;
        return i < content.Length && content[i] == (byte)'<';
    }
}
