using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiveColorApp.Processing.Models;
using DiveColorApp.Processing.Services;
using DiveColorApp.ViewModels.Base;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace DiveColorApp.ViewModels;

public partial class EditorViewModel : PageViewModelBase
{
    // ── Fields ───────────────────────────────────────────────────────────

    private readonly ILogger<EditorViewModel> _logger;
    private readonly DispatcherTimer _debounceTimer;

    private SKBitmap? _sourceSk;
    private SKBitmap? _previewSk;
    private SKBitmap? _diveColorPreviewSk;

    private CancellationTokenSource? _cts;

    // ── Observable Properties ────────────────────────────────────────────

    [ObservableProperty] private Bitmap? _beforeImage;
    [ObservableProperty] private Bitmap? _afterImage;
    [ObservableProperty] private bool    _hasImage           = false;
    [ObservableProperty] private bool    _isAutoMode         = true;
    [ObservableProperty] private bool    _isProcessing       = false;
    [ObservableProperty] private bool    _isDiveColorApplied = false;
    [ObservableProperty] private float   _diveColorStrength  = 100f;
    [ObservableProperty] private string  _statusText         = "Open an underwater photo to begin";
    [ObservableProperty] private string  _imageName          = string.Empty;
    [ObservableProperty] private string  _processingTime     = string.Empty;
    [ObservableProperty] private string  _currentPresetName  = string.Empty;
    [ObservableProperty] private string  _activePanel        = "Enhance";

    public bool SlidersEnabled   => HasImage && !IsAutoMode && !IsProcessing;
    public bool IsEnhancePanel   => ActivePanel == "Enhance";
    public bool IsAlgorithmPanel => ActivePanel == "Algorithms";

    public ProcessingParameters Parameters { get; } = new();

    // ── Constructor ──────────────────────────────────────────────────────

    public EditorViewModel(ILogger<EditorViewModel> logger)
    {
        _logger = logger;
        Title   = "Color Editor";

        _debounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _debounceTimer.Tick += (_, _) =>
        {
            _debounceTimer.Stop();
            if (!IsAutoMode && HasImage)
                _ = ProcessPreviewAsync();
        };

        Parameters.PropertyChanged += (_, _) =>
        {
            if (!IsAutoMode && HasImage)
            {
                _debounceTimer.Stop();
                _debounceTimer.Start();
            }
        };
    }

    // ── File Commands ────────────────────────────────────────────────────

    [RelayCommand]
    private async Task OpenImageAsync()
    {
        var provider = GetStorageProvider();
        if (provider == null) return;

        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title          = "Open Underwater Photo",
            AllowMultiple  = false,
            FileTypeFilter =
            [
                new("Images") { Patterns = ["*.jpg","*.jpeg","*.png","*.bmp","*.tiff","*.tif","*.webp"] },
                new("All Files") { Patterns = ["*.*"] },
            ],
        });

        if (files.Count == 0) return;
        await using var stream = await files[0].OpenReadAsync();
        await LoadImageFromStreamAsync(stream, files[0].Name);
    }

    [RelayCommand(CanExecute = nameof(HasImage))]
    private async Task SaveImageAsync()
    {
        if (_sourceSk == null) return;
        var provider = GetStorageProvider();
        if (provider == null) return;

        var suggestedName = string.IsNullOrEmpty(ImageName)
            ? "processed"
            : Path.GetFileNameWithoutExtension(ImageName) + "_processed";

        var file = await provider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title             = "Save Processed Photo",
            SuggestedFileName = suggestedName,
            FileTypeChoices   =
            [
                new("JPEG Image") { Patterns = ["*.jpg","*.jpeg"] },
                new("PNG Image")  { Patterns = ["*.png"] },
                new("BMP Image")  { Patterns = ["*.bmp"] },
            ],
        });

        if (file == null) return;

        var sw          = Stopwatch.StartNew();
        StatusText      = "Saving full-resolution image…";
        var procSnap    = Parameters.Clone();
        bool applyDive  = IsDiveColorApplied;
        float diveStr   = DiveColorStrength;
        var fmt         = Path.GetExtension(file.Name).ToLowerInvariant() switch
        {
            ".png" => SKEncodedImageFormat.Png,
            ".bmp" => SKEncodedImageFormat.Bmp,
            _      => SKEncodedImageFormat.Jpeg,
        };

        var encoded = await Task.Run(() =>
        {
            SKBitmap working = _sourceSk!.Copy();

            if (applyDive)
            {
                var dc = DiveColorProcessor.Process(working, diveStr);
                working.Dispose();
                working = dc;
            }

            using var processed = ImageProcessor.Process(working, procSnap);
            working.Dispose();

            using var ms = new MemoryStream();
            processed.Encode(ms, fmt, 95);
            return ms.ToArray();
        });

        await using var outStream = await file.OpenWriteAsync();
        await outStream.WriteAsync(encoded);

        sw.Stop();
        StatusText = $"Saved → {file.Name}  ({sw.Elapsed.TotalSeconds:F1}s)";
    }

    // ── Preset Commands ──────────────────────────────────────────────────

    [RelayCommand]
    private async Task LoadPresetAsync()
    {
        var provider = GetStorageProvider();
        if (provider == null) return;

        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title          = "Load Preset",
            AllowMultiple  = false,
            FileTypeFilter = [new("Preset Files") { Patterns = ["*.dcpreset"] }, new("All Files") { Patterns = ["*.*"] }],
        });

        if (files.Count == 0) return;

        try
        {
            await using var stream = await files[0].OpenReadAsync();
            var preset = await PresetSerializer.LoadAsync(stream);
            PresetSerializer.ApplyToParameters(preset, Parameters,
                out var diveStr, out var diveEnabled);

            DiveColorStrength = diveStr;
            CurrentPresetName = preset.Name;
            StatusText = $"Preset loaded: {preset.Name}";

            if (HasImage) await ProcessPreviewAsync();
        }
        catch (Exception ex)
        {
            StatusText = $"Failed to load preset: {ex.Message}";
            _logger.LogWarning(ex, "Preset load failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasImage))]
    private async Task SavePresetAsync()
    {
        var provider = GetStorageProvider();
        if (provider == null) return;

        var name = string.IsNullOrEmpty(CurrentPresetName) ? "My Preset" : CurrentPresetName;
        var file = await provider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title             = "Save Preset",
            SuggestedFileName = name,
            FileTypeChoices   = [new("Preset Files") { Patterns = ["*.dcpreset"] }],
        });

        if (file == null) return;

        var preset = PresetSerializer.BuildFromParameters(
            Parameters, DiveColorStrength, IsDiveColorApplied, name);

        await using var outStream = await file.OpenWriteAsync();
        await PresetSerializer.SaveAsync(preset, outStream);
        CurrentPresetName = name;
        StatusText = $"Preset saved: {name}";
    }

    // ── Process Commands ─────────────────────────────────────────────────

    [RelayCommand(CanExecute = nameof(HasImage))]
    private async Task ApplyAutoAsync()
    {
        if (_previewSk == null) return;
        StatusText = "Analysing image…";
        var suggested = await Task.Run(() => ImageProcessor.AutoAnalyze(_previewSk));
        Parameters.CopyFrom(suggested);
        await ProcessPreviewAsync();
    }

    [RelayCommand(CanExecute = nameof(HasImage))]
    private async Task ResetAsync()
    {
        Parameters.Reset();
        await ProcessPreviewAsync();
    }

    [RelayCommand(CanExecute = nameof(HasImage))]
    private async Task ApplyDiveColorAsync()
    {
        var baseImg = _previewSk;
        if (baseImg == null) return;
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        try
        {
            IsProcessing = true;
            StatusText   = "Running Dive Color Correction…";
            var sw       = Stopwatch.StartNew();
            float str    = DiveColorStrength;

            var dcResult = await Task.Run(() => DiveColorProcessor.Process(baseImg, str), token);
            if (token.IsCancellationRequested) { dcResult.Dispose(); return; }

            _diveColorPreviewSk?.Dispose();
            _diveColorPreviewSk = dcResult;
            IsDiveColorApplied  = true;

            sw.Stop();
            StatusText = $"Dive Color applied  ({sw.ElapsedMilliseconds} ms)";
        }
        catch (OperationCanceledException) { return; }
        finally { if (!token.IsCancellationRequested) IsProcessing = false; }
        await ProcessPreviewAsync();
    }

    [RelayCommand(CanExecute = nameof(IsDiveColorApplied))]
    private async Task ClearDiveColorAsync()
    {
        _diveColorPreviewSk?.Dispose(); _diveColorPreviewSk = null; IsDiveColorApplied = false;
        StatusText = "Dive Color cleared";
        await ProcessPreviewAsync();
    }

    [RelayCommand]
    private void SetActivePanel(string panel) => ActivePanel = panel;

    // ── Property-change hooks ────────────────────────────────────────────

    partial void OnHasImageChanged(bool v)
    {
        OnPropertyChanged(nameof(SlidersEnabled));
        SaveImageCommand.NotifyCanExecuteChanged();
        SavePresetCommand.NotifyCanExecuteChanged();
        ApplyAutoCommand.NotifyCanExecuteChanged();
        ResetCommand.NotifyCanExecuteChanged();
        ApplyDiveColorCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsProcessingChanged(bool v)   => OnPropertyChanged(nameof(SlidersEnabled));
    partial void OnIsDiveColorAppliedChanged(bool v) => ClearDiveColorCommand.NotifyCanExecuteChanged();
    partial void OnActivePanelChanged(string v)
    {
        OnPropertyChanged(nameof(IsEnhancePanel));
        OnPropertyChanged(nameof(IsAlgorithmPanel));
    }

    partial void OnIsAutoModeChanged(bool v)
    {
        OnPropertyChanged(nameof(SlidersEnabled));
        if (v && _previewSk != null)       _ = ApplyAutoAsync();
        else if (!v && _previewSk != null) _ = ProcessPreviewAsync();
    }

    // ── Image loading ────────────────────────────────────────────────────

    public async Task LoadImageFromStreamAsync(Stream inputStream, string fileName)
    {
        StatusText = "Loading…";
        HasImage   = false;

        _sourceSk?.Dispose(); _previewSk?.Dispose(); _diveColorPreviewSk?.Dispose();
        _sourceSk = _previewSk = _diveColorPreviewSk = null;
        IsDiveColorApplied = false;

        try
        {
            using var ms = new MemoryStream();
            await inputStream.CopyToAsync(ms);
            ms.Position = 0;
            var data = ms.ToArray();

            var (source, preview, beforeBitmap) = await Task.Run(() =>
            {
                var src  = SKBitmap.Decode(data) ?? throw new InvalidOperationException("Cannot decode image.");
                var prev = ImageProcessor.CreatePreview(src, 1920);
                var bmp  = SkToAvalonia(prev);
                return (src, prev, bmp);
            });

            _sourceSk   = source;
            _previewSk  = preview;
            BeforeImage = beforeBitmap;
            ImageName   = fileName;
            HasImage    = true;

            StatusText = $"{ImageName}  ·  {_sourceSk.Width} × {_sourceSk.Height}" +
                         (_previewSk.Width != _sourceSk.Width
                             ? $"  (preview {_previewSk.Width}×{_previewSk.Height})"
                             : string.Empty);

            if (IsAutoMode) await ApplyAutoAsync();
            else            await ProcessPreviewAsync();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
            _logger.LogError(ex, "Failed to load image {Name}", fileName);
        }
    }

    public async Task LoadImageFromPathAsync(string path)
    {
        StatusText = "Loading…";
        HasImage   = false;

        _sourceSk?.Dispose(); _previewSk?.Dispose(); _diveColorPreviewSk?.Dispose();
        _sourceSk = _previewSk = _diveColorPreviewSk = null;
        IsDiveColorApplied = false;

        try
        {
            var (source, preview, beforeBitmap) = await Task.Run(() =>
            {
                var src  = SKBitmap.Decode(path) ?? throw new InvalidOperationException("Cannot decode image.");
                var prev = ImageProcessor.CreatePreview(src, 1920);
                var bmp  = SkToAvalonia(prev);
                return (src, prev, bmp);
            });

            _sourceSk   = source;
            _previewSk  = preview;
            BeforeImage = beforeBitmap;
            ImageName   = Path.GetFileName(path);
            HasImage    = true;

            StatusText = $"{ImageName}  ·  {_sourceSk.Width} × {_sourceSk.Height}" +
                         (_previewSk.Width != _sourceSk.Width
                             ? $"  (preview {_previewSk.Width}×{_previewSk.Height})"
                             : string.Empty);

            if (IsAutoMode) await ApplyAutoAsync();
            else            await ProcessPreviewAsync();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
            _logger.LogError(ex, "Failed to load image {Path}", path);
        }
    }

    // ── Preview pipeline ─────────────────────────────────────────────────

    internal async Task ProcessPreviewAsync()
    {
        if (_previewSk == null) return;

        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        try
        {
            IsProcessing = true;
            await Task.Delay(25, token);

            var snapshot = Parameters.Clone();
            var baseImg  = _diveColorPreviewSk ?? _previewSk;

            var sw = Stopwatch.StartNew();
            var afterBitmap = await Task.Run(() =>
            {
                using var processed = ImageProcessor.Process(baseImg, snapshot);
                return SkToAvalonia(processed);
            }, token);
            sw.Stop();

            if (!token.IsCancellationRequested)
            {
                AfterImage     = afterBitmap;
                ProcessingTime = $"{sw.ElapsedMilliseconds} ms";
            }
        }
        catch (OperationCanceledException) { }
        finally { if (!token.IsCancellationRequested) IsProcessing = false; }
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    private static IStorageProvider? GetStorageProvider()
    {
        if (Application.Current?.ApplicationLifetime is
            Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
            return desktop.MainWindow is null ? null
                : TopLevel.GetTopLevel(desktop.MainWindow)?.StorageProvider;

        if (Application.Current?.ApplicationLifetime is
            Avalonia.Controls.ApplicationLifetimes.ISingleViewApplicationLifetime singleView)
            return singleView.MainView is null ? null
                : TopLevel.GetTopLevel(singleView.MainView)?.StorageProvider;

        return null;
    }

    internal static unsafe Bitmap SkToAvalonia(SKBitmap skBitmap)
    {
        int w = skBitmap.Width, h = skBitmap.Height;

        SKBitmap src;
        bool ownSrc;
        var targetInfo = new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul);

        if (skBitmap.ColorType == SKColorType.Bgra8888)
        {
            src    = skBitmap;
            ownSrc = false;
        }
        else
        {
            src    = new SKBitmap(targetInfo);
            skBitmap.CopyTo(src, SKColorType.Bgra8888);
            ownSrc = true;
        }

        try
        {
            var wb = new WriteableBitmap(
                new PixelSize(w, h),
                new Vector(96, 96),
                PixelFormat.Bgra8888,
                AlphaFormat.Premul);

            using var locked = wb.Lock();
            var srcPtr = (byte*)src.GetPixels().ToPointer();
            var dstPtr = (byte*)locked.Address.ToPointer();
            long srcRow = src.RowBytes;
            long dstRow = locked.RowBytes;
            long cpyRow = Math.Min(srcRow, dstRow);
            for (int y = 0; y < h; y++)
                Buffer.MemoryCopy(srcPtr + y * srcRow, dstPtr + y * dstRow, dstRow, cpyRow);

            return wb;
        }
        finally { if (ownSrc) src.Dispose(); }
    }
}
