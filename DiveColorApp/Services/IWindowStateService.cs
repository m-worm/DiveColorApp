using Avalonia.Controls;

namespace DiveColorApp.Services;

public interface IWindowStateService
{
    Task RestoreAsync(Window window);
    Task SaveAsync(Window window);
}
