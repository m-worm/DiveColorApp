using Avalonia.Media;
using DiveColorApp.Models;

namespace DiveColorApp.Services;

public interface IThemeService
{
    AppTheme       CurrentTheme       { get; }
    AccentColorMode CurrentAccentMode { get; }
    Color?          CurrentCustomAccentColor { get; }
    void ApplyCurrentTheme();
    void ApplyAccentColor();
    void SetTheme(AppTheme theme);
    void SetAccentColor(AccentColorMode mode, Color? customColor = null);
}
