using Avalonia;
using Avalonia.Controls;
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
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DiveColorApp.ViewModels;

public partial class BatchViewModel : PageViewModelBase
{
    private readonly ILogger<BatchViewModel> _logger;
    private CancellationTokenSource? _cts;

    // ── Observable Properties ─────────────────────────────────────────────

    [ObservableProperty] private bool   _isProcessing     = false;
    [ObservableProperty] private double _overallProgress  = 0;
    [ObservableProperty] private string _statusText       = "Add files and configure options, then click Process";
    [ObservableProperty] private string _outputFolder     = string.Empty;
    [ObservableProperty] private string _filePrefix       = string.Empty;
    [ObservableProperty] private string _fileSuffix       = "_processed";
    [ObservableProperty] private string _outputFormat     = "JPEG";
    [ObservableProperty] private int    _jpegQuality      = 92;
    [ObservableProperty] private string _loadedPresetName = string.Empty;
    [ObservableProperty] private int    _maxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1);

    private ProcessingParameters? _presetProcessing;
    private float                 _presetDiveStrength = 100f;
    private bool                  _presetDiveEnabled  = true;
    private IStorageFolder?       _outputStorageFolder;

    public ObservableCollection<BatchFileItem> Files { get; } = [];
    public string[] OutputFormats { get; } = ["JPEG", "PNG", "BMP"];

    public bool CanProcess => Files.Count > 0 && !IsProcessing;
    public bool CanStop    => IsProcessing;
    public bool HasFiles   => Files.Count > 0;

    public BatchViewModel(ILogger<BatchViewModel> logger)
    {
        _logger = logger;
        Title   = "Batch Process";
    }

    // ── File management commands ──────────────────────────────────────────

    [RelayCommand]
    private async Task AddFilesAsync()
    {
        var provider = GetStorageProvider();
        if (provider == null) return;

        var picked = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title          = "Add Images",
            AllowMultiple  = true,
            FileTypeFilter =
            [
                new("Images") { Patterns = ["*.jpg","*.jpeg","*.png","*.bmp","*.tiff","*.tif","*.webp"] },
                new("All Files") { Patterns = ["*.*"] },
            ],
        });

        foreach (var f in picked)
        {
            if (Files.Any(x => x.FileName.Equals(f.Name, StringComparison.OrdinalIgnoreCase)))
                continue;
            Files.Add(new BatchFileItem { StorageFile = f, FilePath = f.Path.LocalPath });
        }

        UpdateCanExecute();
    }

    [RelayCommand]
    private void RemoveSelected(BatchFileItem? item)
    {
        if (item != null) Files.Remove(item);
        UpdateCanExecute();
    }

    [RelayCommand]
    private void ClearFiles()
    {
        Files.Clear();
        OverallProgress = 0;
        StatusText = "Files cleared";
        UpdateCanExecute();
    }

    [RelayCommand]
    private async Task BrowseOutputFolderAsync()
    {
        var provider = GetStorageProvider();
        if (provider == null) return;

        var folders = await provider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title         = "Select Output Folder",
            AllowMultiple = false,
        });

        if (folders.Count > 0)
        {
            _outputStorageFolder = folders[0];
            OutputFolder = folders[0].Path.LocalPath is { Length: > 0 } p ? p : folders[0].Name;
        }
    }

    [RelayCommand]
    private async Task LoadPresetAsync()
    {
        var provider = GetStorageProvider();
        if (provider == null) return;

        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title         = "Load Preset",
            AllowMultiple = false,
            FileTypeFilter = [new("Preset Files") { Patterns = ["*.dcpreset"] }, new("All Files") { Patterns = ["*.*"] }],
        });

        if (files.Count == 0) return;

        try
        {
            await using var stream = await files[0].OpenReadAsync();
            var preset = await PresetSerializer.LoadAsync(stream);

            _presetProcessing = new ProcessingParameters();
            PresetSerializer.ApplyToParameters(preset, _presetProcessing,
                out _presetDiveStrength, out _presetDiveEnabled);

            LoadedPresetName = preset.Name;
            StatusText = $"Preset loaded: {preset.Name}";
        }
        catch (Exception ex)
        {
            StatusText = $"Failed to load preset: {ex.Message}";
            _logger.LogWarning(ex, "Batch preset load failed");
        }
    }

    // ── Processing commands ───────────────────────────────────────────────

    [RelayCommand(CanExecute = nameof(CanProcess))]
    private async Task ProcessAsync()
    {
        if (Files.Count == 0) return;

        // Resolve output destination:
        //   - Desktop: use typed path or source-file directory
        //   - WASM: use picked IStorageFolder, or fall back to per-file SaveFilePicker
        string? outFolderPath = null;
        var outStorageFolder  = _outputStorageFolder;

        if (outStorageFolder == null)
        {
            var candidate = string.IsNullOrWhiteSpace(OutputFolder)
                ? Path.GetDirectoryName(Files[0].FilePath) ?? string.Empty
                : OutputFolder;

            if (!string.IsNullOrEmpty(candidate))
            {
                try
                {
                    if (!Directory.Exists(candidate)) Directory.CreateDirectory(candidate);
                    outFolderPath = candidate;
                }
                catch (Exception ex)
                {
                    StatusText = $"Cannot create output folder: {ex.Message}";
                    return;
                }
            }
        }

        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        foreach (var f in Files)
        {
            f.Status    = BatchFileStatus.Queued;
            f.Message   = string.Empty;
            f.ElapsedMs = 0;
        }

        IsProcessing    = true;
        OverallProgress = 0;
        UpdateCanExecute();
        StatusText = $"Processing {Files.Count} file(s)…";

        var snapshot = SnapshotPreset();
        var items    = Files.ToList();
        int done     = 0;
        int total    = items.Count;

        var parallelOpts = new ParallelOptions
        {
            MaxDegreeOfParallelism = MaxDegreeOfParallelism,
            CancellationToken      = token,
        };

        try
        {
            await Parallel.ForEachAsync(items, parallelOpts, async (item, ct) =>
            {
                item.Status = BatchFileStatus.Processing;
                var sw = Stopwatch.StartNew();
                try
                {
                    await ProcessSingleAsync(item, outFolderPath, outStorageFolder, GetStorageProvider(), snapshot, ct);
                    sw.Stop();
                    item.ElapsedMs = sw.ElapsedMilliseconds;
                    item.Status    = BatchFileStatus.Done;
                }
                catch (OperationCanceledException)
                {
                    item.Status  = BatchFileStatus.Skipped;
                    item.Message = "Cancelled";
                }
                catch (Exception ex)
                {
                    item.Status  = BatchFileStatus.Error;
                    item.Message = ex.Message;
                    _logger.LogWarning(ex, "Batch processing failed for {File}", item.FilePath);
                }

                int completed = Interlocked.Increment(ref done);
                OverallProgress = completed * 100.0 / total;
                StatusText      = $"Completed {completed} / {total}";
            });

            int success = items.Count(i => i.Status == BatchFileStatus.Done);
            int errors  = items.Count(i => i.Status == BatchFileStatus.Error);
            StatusText  = $"Finished — {success} succeeded, {errors} failed";
        }
        catch (OperationCanceledException)
        {
            StatusText = "Batch processing stopped";
        }
        finally
        {
            IsProcessing = false;
            UpdateCanExecute();
        }
    }

    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop()
    {
        _cts?.Cancel();
        StatusText = "Stopping…";
    }

    // ── Single-file processing ────────────────────────────────────────────

    private static async Task ProcessSingleAsync(
        BatchFileItem item,
        string? outFolderPath,
        IStorageFolder? outStorageFolder,
        IStorageProvider? storageProvider,
        BatchPresetSnapshot snap,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        // ── Read source ───────────────────────────────────────────────────
        byte[] srcData;
        if (item.StorageFile != null)
        {
            await using var inputStream = await item.StorageFile.OpenReadAsync();
            using var ms = new MemoryStream();
            await inputStream.CopyToAsync(ms, ct);
            srcData = ms.ToArray();
        }
        else
        {
            srcData = await File.ReadAllBytesAsync(item.FilePath, ct);
        }

        var src = SKBitmap.Decode(srcData) ?? throw new InvalidOperationException("Cannot decode image.");
        try
        {
            SKBitmap working = src;
            bool ownWorking  = false;

            if (snap.DiveColorEnabled)
            {
                ct.ThrowIfCancellationRequested();
                var dc = await Task.Run(() => DiveColorProcessor.Process(working, snap.DiveColorStrength), ct);
                if (ownWorking) working.Dispose();
                working    = dc;
                ownWorking = true;
            }

            ct.ThrowIfCancellationRequested();
            using var processed = await Task.Run(() => ImageProcessor.Process(working, snap.Processing), ct);
            if (ownWorking) working.Dispose();

            var ext      = snap.Format switch { "PNG" => ".png", "BMP" => ".bmp", _ => ".jpg" };
            var baseName = Path.GetFileNameWithoutExtension(item.FileName);
            var outName  = snap.Prefix + baseName + snap.Suffix + ext;
            var fmt      = snap.Format switch
            {
                "PNG" => SKEncodedImageFormat.Png,
                "BMP" => SKEncodedImageFormat.Bmp,
                _     => SKEncodedImageFormat.Jpeg,
            };

            // Encode to byte array on background thread
            var encoded = await Task.Run(() =>
            {
                using var ms = new MemoryStream();
                processed.Encode(ms, fmt, snap.JpegQuality);
                return ms.ToArray();
            }, ct);

            // ── Write output ──────────────────────────────────────────────
            if (outStorageFolder != null)
            {
                // WASM folder (File System Access API) or desktop IStorageFolder
                var outFile = await outStorageFolder.CreateFileAsync(outName);
                if (outFile != null)
                {
                    await using var outStream = await outFile.OpenWriteAsync();
                    await outStream.WriteAsync(encoded, ct);
                }
            }
            else if (!string.IsNullOrEmpty(outFolderPath))
            {
                // Desktop: path-based
                var outPath = Path.Combine(outFolderPath, outName);
                await File.WriteAllBytesAsync(outPath, encoded, ct);
            }
            else if (storageProvider != null)
            {
                // WASM fallback: one SaveFilePicker per file (must be on UI thread)
                var outFile = await Dispatcher.UIThread.InvokeAsync(() =>
                    storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                    {
                        Title             = $"Save {outName}",
                        SuggestedFileName = outName,
                        FileTypeChoices   =
                        [
                            new(snap.Format) { Patterns = [$"*{ext}"] },
                        ],
                    }));

                if (outFile != null)
                {
                    await using var outStream = await outFile.OpenWriteAsync();
                    await outStream.WriteAsync(encoded, ct);
                }
            }
        }
        finally { src.Dispose(); }
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private BatchPresetSnapshot SnapshotPreset()
    {
        var proc = _presetProcessing?.Clone() ?? new ProcessingParameters();
        return new BatchPresetSnapshot
        {
            Processing        = proc,
            DiveColorStrength = _presetDiveStrength,
            DiveColorEnabled  = _presetDiveEnabled,
            Format            = OutputFormat,
            JpegQuality       = JpegQuality,
            Prefix            = FilePrefix,
            Suffix            = FileSuffix,
        };
    }

    private void UpdateCanExecute()
    {
        OnPropertyChanged(nameof(CanProcess));
        OnPropertyChanged(nameof(CanStop));
        OnPropertyChanged(nameof(HasFiles));
        ProcessCommand.NotifyCanExecuteChanged();
        StopCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsProcessingChanged(bool v)   => UpdateCanExecute();
    partial void OnOutputFolderChanged(string v) { }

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

    // ── Preset snapshot (immutable capture for thread safety) ─────────────

    private sealed class BatchPresetSnapshot
    {
        public required ProcessingParameters Processing        { get; init; }
        public required float                DiveColorStrength { get; init; }
        public required bool                 DiveColorEnabled  { get; init; }
        public required string               Format            { get; init; }
        public required int                  JpegQuality       { get; init; }
        public required string               Prefix            { get; init; }
        public required string               Suffix            { get; init; }
    }
}
