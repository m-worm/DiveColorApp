using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using DiveColorApp.Models;
using DiveColorApp.Services;
using DiveColorApp.ViewModels.Base;
using Microsoft.Extensions.Logging;

namespace DiveColorApp.ViewModels;

public partial class SettingsViewModel : PageViewModelBase
{
    private readonly IThemeService _theme;
    private readonly ILogger<SettingsViewModel> _logger;

    [ObservableProperty] private bool _isLightTheme;
    [ObservableProperty] private bool _isDarkTheme;
    [ObservableProperty] private bool _isAutoTheme = true;
    [ObservableProperty] private bool _useSystemAccentColor = true;
    [ObservableProperty] private Color _customAccentColor = Color.FromRgb(0, 120, 215);

    public bool IsCustomAccentEnabled => !UseSystemAccentColor;

    public string AppName    { get; } = "DiveColorApp";
    public string AppVersion { get; } =
        System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "1.0.0";

    public SettingsViewModel(IThemeService theme, ILogger<SettingsViewModel> logger)
    {
        _theme  = theme;
        _logger = logger;
        Title   = "Settings";

        switch (theme.CurrentTheme)
        {
            case AppTheme.Light: IsLightTheme = true; break;
            case AppTheme.Dark:  IsDarkTheme  = true; break;
            default:             IsAutoTheme  = true;  break;
        }

        UseSystemAccentColor = theme.CurrentAccentMode == AccentColorMode.System;
        if (theme.CurrentCustomAccentColor.HasValue)
            CustomAccentColor = theme.CurrentCustomAccentColor.Value;
    }

    partial void OnIsLightThemeChanged(bool v) { if (v) _theme.SetTheme(AppTheme.Light); }
    partial void OnIsDarkThemeChanged(bool v)  { if (v) _theme.SetTheme(AppTheme.Dark);  }
    partial void OnIsAutoThemeChanged(bool v)  { if (v) _theme.SetTheme(AppTheme.Auto);  }

    partial void OnUseSystemAccentColorChanged(bool v)
    {
        OnPropertyChanged(nameof(IsCustomAccentEnabled));
        _theme.SetAccentColor(v ? AccentColorMode.System : AccentColorMode.Custom,
                              v ? null : CustomAccentColor);
    }

    partial void OnCustomAccentColorChanged(Color v)
    {
        if (!UseSystemAccentColor)
            _theme.SetAccentColor(AccentColorMode.Custom, v);
    }
}
