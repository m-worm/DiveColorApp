using System.IO.IsolatedStorage;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using DiveColorApp.Models;
using Microsoft.Extensions.Logging;

namespace DiveColorApp.Services;

public class WindowStateService : IWindowStateService
{
    private const string FileName = "divecolorapp_windowstate.json";
    private readonly ILogger<WindowStateService> _logger;

    public WindowStateService(ILogger<WindowStateService> logger) => _logger = logger;

    public async Task RestoreAsync(Window window)
    {
        if (OperatingSystem.IsBrowser()) return;
        try
        {
            using var store = IsolatedStorageFile.GetUserStoreForApplication();
            if (!store.FileExists(FileName)) return;

            await using var stream = store.OpenFile(FileName, System.IO.FileMode.Open, System.IO.FileAccess.Read);
            var state = await JsonSerializer.DeserializeAsync<SavedWindowState>(stream);
            if (state == null) return;

            window.Width  = state.Width  > 0 ? state.Width  : 1280;
            window.Height = state.Height > 0 ? state.Height : 800;

            if (state.IsMaximized)
            {
                window.WindowState = WindowState.Maximized;
            }
            else if (!double.IsNaN(state.X) && !double.IsNaN(state.Y))
            {
                var pos    = new PixelPoint((int)state.X, (int)state.Y);
                var center = new PixelPoint(pos.X + (int)(window.Width / 2),
                                            pos.Y + (int)(window.Height / 2));
                if (window.Screens.All.Any(s => s.Bounds.Contains(center)))
                    window.Position = pos;
                else
                    window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            window.Activate();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to restore window state");
        }
    }

    public async Task SaveAsync(Window window)
    {
        if (OperatingSystem.IsBrowser()) return;
        try
        {
            bool maximized = window.WindowState == WindowState.Maximized;
            var  state = new SavedWindowState
            {
                Width       = window.Width,
                Height      = window.Height,
                IsMaximized = maximized,
                X           = maximized ? double.NaN : window.Position.X,
                Y           = maximized ? double.NaN : window.Position.Y,
            };

            using var store  = IsolatedStorageFile.GetUserStoreForApplication();
            await using var stream = store.OpenFile(FileName, System.IO.FileMode.Create, System.IO.FileAccess.Write);
            await JsonSerializer.SerializeAsync(stream, state).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save window state");
        }
    }
}
