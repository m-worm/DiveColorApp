using Avalonia.Data.Converters;
using Avalonia.Media;
using System;
using System.Globalization;

namespace DiveColorApp.ViewModels;

/// <summary>Maps BatchFileStatus to a unicode status icon.</summary>
public class BatchStatusIconConverter : IValueConverter
{
    public static readonly BatchStatusIconConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is BatchFileStatus s ? s switch
        {
            BatchFileStatus.Queued     => "○",
            BatchFileStatus.Processing => "●",
            BatchFileStatus.Done       => "✓",
            BatchFileStatus.Error      => "✗",
            BatchFileStatus.Skipped    => "–",
            _                          => " ",
        } : " ";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Maps BatchFileStatus to a foreground brush for the status text.</summary>
public class BatchStatusColorConverter : IValueConverter
{
    public static readonly BatchStatusColorConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is BatchFileStatus s ? s switch
        {
            BatchFileStatus.Done  => new SolidColorBrush(Color.FromRgb(0, 190, 100)),
            BatchFileStatus.Error => new SolidColorBrush(Color.FromRgb(220, 60, 60)),
            BatchFileStatus.Processing => new SolidColorBrush(Color.FromRgb(0, 150, 255)),
            _                    => null,
        } : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Returns true when the output format is JPEG (to show quality slider).</summary>
public class BatchJpegQualityVisConverter : IValueConverter
{
    public static readonly BatchJpegQualityVisConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string s && s.Equals("JPEG", StringComparison.OrdinalIgnoreCase);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
