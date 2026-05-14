using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DiveColorApp.ViewModels;

public enum BatchFileStatus { Queued, Processing, Done, Error, Skipped }

public partial class BatchFileItem : ObservableObject
{
    [ObservableProperty] private string          _filePath   = string.Empty;
    [ObservableProperty] private BatchFileStatus _status     = BatchFileStatus.Queued;
    [ObservableProperty] private string          _message    = string.Empty;
    [ObservableProperty] private long            _elapsedMs  = 0;

    public IStorageFile? StorageFile { get; set; }

    public string FileName => StorageFile?.Name ?? System.IO.Path.GetFileName(FilePath);

    public string StatusText => Status switch
    {
        BatchFileStatus.Queued     => "Queued",
        BatchFileStatus.Processing => "Processing…",
        BatchFileStatus.Done       => $"Done  {ElapsedMs} ms",
        BatchFileStatus.Error      => $"Error: {Message}",
        BatchFileStatus.Skipped    => "Skipped",
        _                          => string.Empty,
    };

    partial void OnStatusChanged(BatchFileStatus v)   => OnPropertyChanged(nameof(StatusText));
    partial void OnElapsedMsChanged(long v)           => OnPropertyChanged(nameof(StatusText));
    partial void OnMessageChanged(string v)           => OnPropertyChanged(nameof(StatusText));
}
