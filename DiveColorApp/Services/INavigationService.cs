using DiveColorApp.ViewModels.Base;

namespace DiveColorApp.Services;

public interface INavigationService
{
    event Action<PageViewModelBase>? Navigated;
    void Navigate<TPage>() where TPage : PageViewModelBase;
}
