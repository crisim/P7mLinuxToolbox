// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Gui.Views;

public partial class SignView : UserControl
{
    private SignViewModel? _vm;
    private Avalonia.Point? _boxStart;
    private Border? _boxPreview;
    private Avalonia.Point? _panPointerStart;
    private Vector _panScrollStart;

    public SignView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach((SignViewModel?)DataContext);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private static readonly bool DebugPad =
        System.Environment.GetEnvironmentVariable("P7M_GUI_DEBUG") == "1";

    private static void Dbg(string message)
    {
        if (!DebugPad)
            return;
        try
        {
            System.IO.File.AppendAllText(
                System.IO.Path.Combine(System.IO.Path.GetTempPath(), "P7mLinuxToolbox-pad.log"),
                $"{DateTime.Now:HH:mm:ss.fff} {message}\n");
        }
        catch
        {
        }
    }

    private void Attach(SignViewModel? vm)
    {
        Dbg($"Attach vm={(vm is null ? "null" : "ok")}");
        // TEMP-DIAG-LANG (remove after diagnosis): proves when each Sign view instance is born.
        try
        {
            System.IO.File.AppendAllText(
                System.IO.Path.Combine(System.IO.Path.GetTempPath(), "P7mLinuxToolbox-lang.log"),
                $"{DateTime.Now:HH:mm:ss.fff} SignView.Attach view={GetHashCode()} vm={(vm is null ? "null" : vm.GetHashCode().ToString())} culture={System.Globalization.CultureInfo.CurrentUICulture.Name}\n");
        }
        catch
        {
        }
        if (_vm is not null)
        {
            _vm.PropertyChanged -= OnVmChanged;
            _vm.Boxes.CollectionChanged -= OnBoxesChanged;
        }
        _vm = vm;
        if (_vm is null)
            return;
        _vm.PropertyChanged += OnVmChanged;
        _vm.Boxes.CollectionChanged += OnBoxesChanged;

        var browse = this.FindControl<Button>("BrowseButton");
        if (browse is not null)
            browse.Click += async (_, _) => await BrowseDocumentAsync();

        var open = this.FindControl<Button>("OpenButton");
        if (open is not null)
            open.Click += async (_, _) => await OpenSelectedFileAsync();

        var pin = this.FindControl<TextBox>("PinBox");
        if (pin is not null)
            pin.TextChanged += (_, _) => _vm.Pin = pin.Text ?? string.Empty;

        var browsePfx = this.FindControl<Button>("BrowsePfxButton");
        if (browsePfx is not null)
            browsePfx.Click += async (_, _) => await BrowsePfxAsync();

        var pfxPassword = this.FindControl<TextBox>("PfxPasswordBox");
        if (pfxPassword is not null)
            pfxPassword.TextChanged += (_, _) => _vm.PfxPassword = pfxPassword.Text ?? string.Empty;

        var sign = this.FindControl<Button>("SignButton");
        if (sign is not null)
            sign.Click += async (_, _) => await SignAsync();

        _vm.PluginPrompt = ShowPromptDialogAsync;

        var clearField = this.FindControl<Button>("ClearFieldButton");
        if (clearField is not null)
            clearField.Click += (_, _) =>
            {
                if (_vm is not null)
                    _vm.SelectedField = null;
            };

        var fieldCombo = this.FindControl<ComboBox>("FieldComboBox");
        if (fieldCombo is not null)
            fieldCombo.SelectionChanged += async (_, _) => await OnFieldSelectedAsync();

        var browseImage = this.FindControl<Button>("BrowseImageButton");
        if (browseImage is not null)
            browseImage.Click += async (_, _) => await BrowseImageAsync();

        _vm.HandwritingPrompt = ShowHandwritingDialogAsync;

        var openInner = this.FindControl<Button>("OpenInnerButton");
        if (openInner is not null)
            openInner.Click += async (_, _) => await OpenInnerFileAsync();

        var scroller = this.FindControl<ScrollViewer>("PreviewScroll");
        if (scroller is not null)
            scroller.SizeChanged += async (_, e) =>
            {
                if (_vm is not null)
                    await _vm.OnViewportChangedAsync(e.NewSize.Width, e.NewSize.Height);
            };

        var canvas = this.FindControl<Canvas>("BoxCanvas");
        if (canvas is not null)
        {
            canvas.PointerPressed += OnBoxPointerPressed;
            canvas.PointerMoved += OnBoxPointerMoved;
            canvas.PointerReleased += OnBoxPointerReleased;
        }

        RenderPageImage();
        RedrawBoxes();
    }

    private void OnVmChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SignViewModel.PageImage))
            RenderPageImage();
        if (e.PropertyName is nameof(SignViewModel.Boxes)
            or nameof(SignViewModel.CurrentPage)
            or nameof(SignViewModel.PageImage)
            or nameof(SignViewModel.SelectedField)
            or nameof(SignViewModel.FieldLayouts))
            RedrawBoxes();
    }

    private void OnBoxesChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => RedrawBoxes();

    private async Task BrowseDocumentAsync()
    {
        if (_vm is null)
            return;
        var provider = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (provider is null)
            return;
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _vm.Strings["Gui_FileLabel"],
            AllowMultiple = false
        });
        var file = files.Count > 0 ? files[0] : null;
        if (file is null)
            return;
        await using var stream = await file.OpenReadAsync();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        await _vm.LoadDocumentAutoAsync(ms.ToArray(), file.Path.LocalPath);
    }

    private async Task OpenSelectedFileAsync()
    {
        if (_vm is null)
            return;
        var path = _vm.InputPath;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            _vm.SetStatus(_vm.Strings.OpenFileMissing(path));
            return;
        }

        var top = TopLevel.GetTopLevel(this);
        if (top is null)
        {
            _vm.SetStatus(_vm.Strings.OpenFileFailed);
            return;
        }

        var file = await top.StorageProvider.TryGetFileFromPathAsync(path);
        var opened = file is not null && await top.Launcher.LaunchFileAsync(file);
        if (!opened)
            _vm.SetStatus(_vm.Strings.OpenFileFailed);
    }

    private async Task OpenInnerFileAsync()
    {
        if (_vm?.InnerContent is not { Length: > 0 } bytes)
            return;
        var top = TopLevel.GetTopLevel(this);
        if (top is null)
            return;
        var safeName = string.IsNullOrWhiteSpace(_vm.InnerFileName) ? "inner" : _vm.InnerFileName;
        foreach (var c in System.IO.Path.GetInvalidFileNameChars())
            safeName = safeName.Replace(c, '_');
        var tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "p7m-" + Guid.NewGuid().ToString("N") + "-" + safeName);
        await File.WriteAllBytesAsync(tempPath, bytes);
        var file = await top.StorageProvider.TryGetFileFromPathAsync(tempPath);
        if (file is not null)
            await top.Launcher.LaunchFileAsync(file);
    }

    private async Task BrowsePfxAsync()
    {
        if (_vm is null)
            return;
        var provider = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (provider is null)
            return;
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _vm.Strings.PfxLabel,
            AllowMultiple = false
        });
        if (files.Count > 0)
            _vm.PfxPath = files[0].Path.LocalPath;
    }

    /// <summary>Navigates to the selected field's page and centers the viewport on it.</summary>
    private async Task OnFieldSelectedAsync()
    {
        if (_vm?.SelectedField is not { } name)
            return;
        await _vm.GoToFieldPageAsync();
        var layout = _vm.FieldLayouts.FirstOrDefault(l => string.Equals(l.Name, name, StringComparison.Ordinal));
        var scroller = this.FindControl<ScrollViewer>("PreviewScroll");
        if (layout is null || scroller is null)
            return;
        var (left, top, width, height) = _vm.PointsToCanvasPixels(layout.X, layout.Y, layout.Width, layout.Height);
        scroller.Offset = new Vector(
            Math.Max(0, left + width / 2 - scroller.Viewport.Width / 2),
            Math.Max(0, top + height / 2 - scroller.Viewport.Height / 2));
    }

    private async Task BrowseImageAsync()
    {
        if (_vm is null)
            return;
        var provider = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (provider is null)
            return;
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _vm.Strings.ImageLabel,
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Images") { Patterns = ["*.png", "*.jpg", "*.jpeg"] }]
        });
        if (files.Count > 0)
            _vm.ImagePath = files[0].Path.LocalPath;
    }

    /// <summary>OK/Cancel confirmation dialog. Returns true when the user confirms.</summary>
    private async Task<bool> ShowConfirmDialogAsync(string title, string message)
    {
        if (_vm is null)
            return false;
        var top = TopLevel.GetTopLevel(this);
        if (top is not Window owner)
            return false;

        var confirmed = false;
        var dialog = new Window
        {
            Title = title,
            Width = 380,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Spacing = 12,
                Margin = new Thickness(16),
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    new StackPanel
                    {
                        Orientation = Avalonia.Layout.Orientation.Horizontal,
                        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                        Spacing = 8,
                        Children =
                        {
                            new Button { Content = _vm.Strings.Ok, IsDefault = true },
                            new Button { Content = _vm.Strings.Cancel, IsCancel = true }
                        }
                    }
                }
            }
        };
        foreach (var button in ((StackPanel)((StackPanel)dialog.Content!).Children[1]).Children.OfType<Button>())
            button.Click += (_, _) =>
            {
                confirmed = button.IsDefault;
                dialog.Close();
            };

        await dialog.ShowDialog(owner);
        return confirmed;
    }

    /// <summary>Handwriting prompt shown at sign time when the handwritten image source is selected.</summary>
    private async Task<byte[]?> ShowHandwritingDialogAsync()
    {
        if (_vm is null)
            return null;
        var top = TopLevel.GetTopLevel(this);
        if (top is not Window owner)
            return null;
        return await new HandwritingDialog(_vm.Strings).ShowDialog<byte[]?>(owner);
    }

    /// <summary>Host dialog for plugin login/OTP prompts (Aruba-style step-up authentication).</summary>
    private async ValueTask<string?> ShowPromptDialogAsync(P7mLinuxToolbox.Core.Abstractions.PluginPromptRequest request, CancellationToken cancellationToken)
    {
        if (_vm is null)
            return null;
        var top = TopLevel.GetTopLevel(this);
        if (top is null)
            return null;

        var input = new TextBox
        {
            Width = 280,
            PasswordChar = request.IsSecret ? '•' : '\0',
            PlaceholderText = request.Placeholder
        };
        var dialog = new Window
        {
            Title = request.Title,
            Width = 320,
            Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Spacing = 8,
                Margin = new Thickness(16),
                Children =
                {
                    new TextBlock { Text = request.Message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    input,
                    new StackPanel
                    {
                        Orientation = Avalonia.Layout.Orientation.Horizontal,
                        Spacing = 8,
                        Children =
                        {
                            new Button { Content = _vm.Strings.Ok, IsDefault = true, Tag = "ok" },
                            new Button { Content = _vm.Strings.Cancel, IsCancel = true, Tag = "cancel" }
                        }
                    }
                }
            }
        };

        string? result = null;
        foreach (var button in ((StackPanel)((StackPanel)dialog.Content!).Children[2]).Children.OfType<Button>())
            button.Click += (_, _) =>
            {
                result = (string?)button.Tag == "ok" ? input.Text : null;
                dialog.Close();
            };

        await dialog.ShowDialog((Window)top);
        return result;
    }

    /// <summary>Signs first and asks where to save only on success; cancelling the save restores the original document.</summary>
    private async Task SignAsync()
    {
        if (_vm is null || string.IsNullOrWhiteSpace(_vm.InputPath))
            return;
        var top = TopLevel.GetTopLevel(this);
        if (top is null)
            return;
        if (_vm.NeedsInvisibleSignatureConfirm &&
            !await ShowConfirmDialogAsync(_vm.Strings.InvisibleSignTitle, _vm.Strings.InvisibleSignMessage))
        {
            _vm.SetStatus(_vm.Strings.SignCancelled);
            return;
        }
        var originalPath = _vm.InputPath;
        var suggested = _vm.SuggestOutputName(originalPath);
        var tmpPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "p7m-" + Guid.NewGuid().ToString("N") + "-" + suggested);
        try
        {
            if (!await _vm.SignAsync(originalPath, tmpPath))
                return;
            var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = _vm.Strings.SignAction,
                SuggestedFileName = suggested
            });
            if (file is null)
            {
                await _vm.LoadDocumentAutoAsync(await File.ReadAllBytesAsync(originalPath), originalPath);
                _vm.SetStatus(_vm.Strings.StatusReady);
                return;
            }
            var finalPath = file.Path.LocalPath;
            File.Copy(tmpPath, finalPath, overwrite: true);
            await _vm.LoadDocumentAutoAsync(await File.ReadAllBytesAsync(finalPath), finalPath);
            _vm.SetStatus(_vm.Strings.SignedOk(finalPath, _vm.LastAchievedLevel));
        }
        finally
        {
            try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
        }
    }

    private void RenderPageImage()
    {
        var view = this.FindControl<Image>("PageImageView");
        var canvas = this.FindControl<Canvas>("BoxCanvas");
        if (view is null || canvas is null)
            return;
        var bitmap = _vm?.PageImage;
        if (bitmap is null)
        {
            view.Source = null;
            return;
        }
        var wb = new WriteableBitmap(
            new PixelSize(bitmap.WidthPixels, bitmap.HeightPixels),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Unpremul);
        using (var locked = wb.Lock())
            Marshal.Copy(bitmap.BgraBytes, 0, locked.Address, bitmap.BgraBytes.Length);
        view.Source = wb;
        canvas.Width = bitmap.WidthPixels;
        canvas.Height = bitmap.HeightPixels;
    }

    private void RedrawBoxes()
    {
        var canvas = this.FindControl<Canvas>("BoxCanvas");
        if (canvas is null || _vm is null)
            return;
        canvas.Children.Clear();
        if (_boxPreview is not null)
            canvas.Children.Add(_boxPreview);
        foreach (var box in _vm.Boxes)
        {
            if (box.Page != _vm.CurrentPage)
                continue;
            var (left, top, width, height) = _vm.PointsToCanvasPixels(box);
            canvas.Children.Add(new Border
            {
                Width = width,
                Height = height,
                BorderBrush = box.IsSelected ? Brushes.Red : Brushes.DodgerBlue,
                BorderThickness = new Thickness(2),
                [Canvas.LeftProperty] = left,
                [Canvas.TopProperty] = top
            });
        }
        foreach (var field in _vm.FieldLayouts)
        {
            if (field.Page != _vm.CurrentPage)
                continue;
            var (left, top, width, height) = _vm.PointsToCanvasPixels(field.X, field.Y, field.Width, field.Height);
            var selected = string.Equals(field.Name, _vm.SelectedField, StringComparison.Ordinal);
            canvas.Children.Add(new Border
            {
                Width = width,
                Height = height,
                BorderBrush = selected ? Brushes.Red : Brushes.LimeGreen,
                BorderThickness = new Thickness(2),
                [Canvas.LeftProperty] = left,
                [Canvas.TopProperty] = top
            });
        }
    }

    private void OnBoxPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        Dbg($"box pressed placing={_vm?.IsPlacingBox} field={_vm?.SelectedField}");
        if (_vm is null || _vm.PageImage is null)
            return;
        var canvas = (Canvas)sender!;
        if (_vm.IsPlacingBox)
        {
            _boxStart = e.GetPosition(canvas);
            e.Pointer.Capture(canvas);
            _boxPreview = new Border
            {
                BorderBrush = Brushes.Red,
                BorderThickness = new Thickness(2),
                [Canvas.LeftProperty] = _boxStart.Value.X,
                [Canvas.TopProperty] = _boxStart.Value.Y,
                Width = 0,
                Height = 0
            };
            RedrawBoxes();
            e.Handled = true;
            return;
        }
        if (_vm.SelectedField is not null)
            return;
        var scroller = this.FindControl<ScrollViewer>("PreviewScroll");
        if (scroller is null)
            return;
        _panPointerStart = e.GetPosition(scroller);
        _panScrollStart = scroller.Offset;
        e.Pointer.Capture(canvas);
        e.Handled = true;
    }

    private void OnBoxPointerMoved(object? sender, PointerEventArgs e)
    {
        var canvas = (Canvas)sender!;
        if (_panPointerStart is not null)
        {
            var scroller = this.FindControl<ScrollViewer>("PreviewScroll");
            if (scroller is not null)
            {
                var viewPos = e.GetPosition(scroller);
                scroller.Offset = _panScrollStart - (viewPos - _panPointerStart.Value);
            }
            return;
        }
        if (_boxStart is null || _boxPreview is null)
            return;
        var boxPos = e.GetPosition(canvas);
        var x = Math.Min(_boxStart.Value.X, boxPos.X);
        var y = Math.Min(_boxStart.Value.Y, boxPos.Y);
        _boxPreview.SetValue(Canvas.LeftProperty, x);
        _boxPreview.SetValue(Canvas.TopProperty, y);
        _boxPreview.Width = Math.Abs(boxPos.X - _boxStart.Value.X);
        _boxPreview.Height = Math.Abs(boxPos.Y - _boxStart.Value.Y);
    }

    private void OnBoxPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_panPointerStart is not null)
        {
            _panPointerStart = null;
            e.Handled = true;
            return;
        }
        if (_vm is null || _boxStart is null)
            return;
        var canvas = (Canvas)sender!;
        var pos = e.GetPosition(canvas);
        var (pdfX, pdfTop) = _vm.CanvasPixelsToPoints(Math.Min(_boxStart.Value.X, pos.X), Math.Min(_boxStart.Value.Y, pos.Y));
        var (pdfX2, pdfBottom) = _vm.CanvasPixelsToPoints(Math.Max(_boxStart.Value.X, pos.X), Math.Max(_boxStart.Value.Y, pos.Y));
        _boxStart = null;
        _boxPreview = null;
        var width = Math.Max(0, pdfX2 - pdfX);
        var height = Math.Max(0, pdfTop - pdfBottom);
        if (width > 0 && height > 0)
            _vm.AddBox(pdfX, pdfBottom, width, height);
        _vm.IsPlacingBox = false;
        RedrawBoxes();
        e.Handled = true;
    }

}
