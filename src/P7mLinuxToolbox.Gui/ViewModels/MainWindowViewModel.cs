// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Collections.ObjectModel;
using System.Globalization;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Gui.Services;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Shell state for Task 11: file/token selection, format, language, PDF preview, and signature placement.</summary>
/// <remarks>Signing/verification actions arrive in Task 12; this ViewModel only gathers validated inputs.</remarks>
public sealed class MainWindowViewModel : ViewModelBase
{
    public const double DefaultPreviewScale = 2.0;

    private readonly IPdfPreviewService _preview;
    private readonly PadesOperations _pades = new();

    private string _inputPath = string.Empty;
    private string _libraryPath = string.Empty;
    private string _pin = string.Empty;
    private DocumentFormat _selectedFormat = DocumentFormat.Cades;
    private string _selectedLanguage = "en";
    private int _pageCount;
    private int _currentPage = 1;
    private PdfBitmap? _pageImage;
    private string _statusMessage = string.Empty;
    private bool _isPlacingBox;
    private string? _selectedField;
    private double _manualX = 40;
    private double _manualY = 40;
    private double _manualWidth = 180;
    private double _manualHeight = 60;
    private byte[]? _freehandPng;
    private byte[]? _loadedPdf;

    public MainWindowViewModel(IPdfPreviewService? preview = null)
    {
        _preview = preview ?? new DocnetPdfPreviewService();
        Strings = new UiStrings();
        Formats = [DocumentFormat.Cades, DocumentFormat.Pades, DocumentFormat.Xades];
        Languages = ["en", "it"];
        Boxes = [];
        AvailableFields = [];
        PadStrokes = [];
        StatusMessage = Strings.StatusReady;

        GoPreviousPageCommand = new AsyncRelayCommand(async (_, ct) => await GoToPageAsync(CurrentPage - 1, ct));
        GoNextPageCommand = new AsyncRelayCommand(async (_, ct) => await GoToPageAsync(CurrentPage + 1, ct));
        AddManualBoxCommand = new RelayCommand(_ => AddManualBox());
        ClearPadCommand = new RelayCommand(_ => { PadStrokes.Clear(); FreehandPng = null; });
    }

    public UiStrings Strings { get; }

    public IReadOnlyList<DocumentFormat> Formats { get; }

    public IReadOnlyList<string> Languages { get; }

    public ObservableCollection<SignatureBox> Boxes { get; }

    public ObservableCollection<string> AvailableFields { get; }

    public ObservableCollection<PadStroke> PadStrokes { get; }

    public AsyncRelayCommand GoPreviousPageCommand { get; }

    public AsyncRelayCommand GoNextPageCommand { get; }

    public RelayCommand AddManualBoxCommand { get; }

    public RelayCommand ClearPadCommand { get; }

    public string InputPath { get => _inputPath; set => Set(ref _inputPath, value); }
    public string LibraryPath { get => _libraryPath; set => Set(ref _libraryPath, value); }
    public string Pin { get => _pin; set => Set(ref _pin, value); }
    public DocumentFormat SelectedFormat { get => _selectedFormat; set => Set(ref _selectedFormat, value); }
    public int PageCount { get => _pageCount; private set => Set(ref _pageCount, value); }
    public int CurrentPage { get => _currentPage; private set => Set(ref _currentPage, value); }
    public PdfBitmap? PageImage { get => _pageImage; private set => Set(ref _pageImage, value); }
    public string StatusMessage { get => _statusMessage; private set => Set(ref _statusMessage, value); }
    public bool IsPlacingBox { get => _isPlacingBox; set => Set(ref _isPlacingBox, value); }
    public string? SelectedField { get => _selectedField; set => Set(ref _selectedField, value); }
    public double ManualX { get => _manualX; set => Set(ref _manualX, value); }
    public double ManualY { get => _manualY; set => Set(ref _manualY, value); }
    public double ManualWidth { get => _manualWidth; set => Set(ref _manualWidth, value); }
    public double ManualHeight { get => _manualHeight; set => Set(ref _manualHeight, value); }
    public byte[]? FreehandPng { get => _freehandPng; set => Set(ref _freehandPng, value); }

    public bool HasDocument => PageCount > 0;

    public bool HasFreehandImage => FreehandPng is { Length: > 0 };

    public string SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (Set(ref _selectedLanguage, value))
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(value);
                Strings.Refresh();
                StatusMessage = Strings.StatusReady;
            }
        }
    }

    /// <summary>Loads a document: counts PDF pages and renders page 1; for other formats just records the path.</summary>
    public async Task LoadDocumentAsync(byte[] content, string displayPath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        InputPath = displayPath;
        _loadedPdf = SelectedFormat == DocumentFormat.Pades && IsPdf(content) ? content : null;
        Boxes.Clear();
        SelectedField = null;

        if (SelectedFormat == DocumentFormat.Pades && IsPdf(content))
        {
            PageCount = _preview.GetPageCount(content);
            AvailableFields.Clear();
            foreach (var field in await _pades.ListEmptySignatureFieldsAsync(content, cancellationToken))
                AvailableFields.Add(field);
            await GoToPageAsync(1, cancellationToken);
            StatusMessage = $"p{CurrentPage}/{PageCount}";
        }
        else
        {
            PageCount = 0;
            PageImage = null;
            AvailableFields.Clear();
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
        PageImage = await _preview.RenderPageAsync(_loadedPdf, target - 1, DefaultPreviewScale, cancellationToken);
        CurrentPage = target;
        StatusMessage = $"p{CurrentPage}/{PageCount}";
    }

    /// <summary>Adds a signature box in PDF points; returns null when the rectangle is invalid.</summary>
    public SignatureBox? AddBox(double x, double y, double width, double height)
    {
        if (width <= 0 || height <= 0)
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
        StatusMessage = box is null ? "Invalid rectangle" : box.ToString();
    }

    public void SelectBox(SignatureBox? box)
    {
        foreach (var b in Boxes)
            b.IsSelected = ReferenceEquals(b, box);
    }

    public bool RemoveBox(SignatureBox box) => Boxes.Remove(box);

    /// <summary>Converts overlay canvas pixels to PDF points (flips Y: PDF origin is bottom-left).</summary>
    public (double X, double Y) CanvasPixelsToPoints(double pixelX, double pixelY)
    {
        var img = PageImage;
        if (img is null)
            return (pixelX / DefaultPreviewScale, pixelY / DefaultPreviewScale);
        return (pixelX / img.ScaleFactor, (img.HeightPixels - pixelY) / img.ScaleFactor);
    }

    /// <summary>Converts a signature box to overlay canvas pixels (left, top, width, height).</summary>
    public (double Left, double Top, double Width, double Height) PointsToCanvasPixels(SignatureBox box)
    {
        ArgumentNullException.ThrowIfNull(box);
        var img = PageImage;
        var scale = img?.ScaleFactor ?? DefaultPreviewScale;
        var heightPixels = img?.HeightPixels ?? 0;
        var width = box.Width * scale;
        var height = box.Height * scale;
        return (box.X * scale, heightPixels - ((box.Y + box.Height) * scale), width, height);
    }

    private static bool IsPdf(byte[] content) =>
        content.Length > 4 && content[0] == (byte)'%' && content[1] == (byte)'P' && content[2] == (byte)'D' && content[3] == (byte)'F';
}
