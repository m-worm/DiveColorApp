using CommunityToolkit.Mvvm.ComponentModel;
using DiveColorApp.Services;
using DiveColorApp.ViewModels.Base;
using Microsoft.Extensions.Logging;

namespace DiveColorApp.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly INavigationService _nav;
    private readonly ILogger<MainViewModel> _logger;

    [ObservableProperty]
    private PageViewModelBase? _currentPage;

    [ObservableProperty]
    private bool _isPaneOpen = true;

    public MainViewModel(INavigationService nav, ILogger<MainViewModel> logger)
    {
        _nav    = nav;
        _logger = logger;
        nav.Navigated += vm => CurrentPage = vm;
        nav.Navigate<EditorViewModel>();
    }

    public void NavigateTo(string? tag)
    {
        switch (tag)
        {
            case "Editor":   _nav.Navigate<EditorViewModel>();   break;
            case "Batch":    _nav.Navigate<BatchViewModel>();    break;
            case "Settings": _nav.Navigate<SettingsViewModel>(); break;
            default:
                _logger.LogWarning("Unknown navigation tag: {Tag}", tag);
                break;
        }
    }
}
