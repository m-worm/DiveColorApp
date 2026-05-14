using DiveColorApp.Models;

namespace DiveColorApp.Services;

public interface ISettingsService
{
    AppSettings Current { get; }
    Task LoadAsync();
    Task SaveAsync();
}
