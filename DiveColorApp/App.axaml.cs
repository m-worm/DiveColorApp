using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DiveColorApp.Services;
using DiveColorApp.ViewModels;
using DiveColorApp.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NLog;
using NLog.Extensions.Logging;

namespace DiveColorApp;

public partial class App : Application
{
    private IServiceProvider? _services;
    private ILogger<App>? _logger;

    public App()
    {
        if (!OperatingSystem.IsBrowser())
        {
            AppDomain.CurrentDomain.UnhandledException += OnDomainException;
            TaskScheduler.UnobservedTaskException      += OnUnobservedTaskException;
        }
    }

    public override void Initialize()
    {
        try { InitializeCore(); }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[APP INIT FAILED] " + ex.GetType().FullName + ": " + ex.Message);
            if (ex.InnerException != null)
                Console.Error.WriteLine("[INNER] " + ex.InnerException.GetType().FullName + ": " + ex.InnerException.Message);
            throw;
        }
    }

    private void InitializeCore()
    {
        if (OperatingSystem.IsBrowser())
        {
            var config = new NLog.Config.LoggingConfiguration();
            var con    = new NLog.Targets.ConsoleTarget("console")
            {
                Layout = "${time} [${level:uppercase=true:padding=-5}] ${logger:shortName=true} — ${message} ${exception:format=type,message}"
            };
            config.AddRule(NLog.LogLevel.Debug, NLog.LogLevel.Fatal, con);
            LogManager.Configuration = config;
        }
        else
            LogManager.Setup().LoadConfigurationFromFile("Assets/nlog.config");

        var sc = new ServiceCollection();
        ConfigureServices(sc, OperatingSystem.IsBrowser());
        _services = sc.BuildServiceProvider();
        _logger   = _services.GetRequiredService<ILogger<App>>();

        var version = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "1.0.0";
        _logger.LogInformation("Starting DiveColorApp | Version={Version} Platform={Platform}",
            version,
            OperatingSystem.IsBrowser() ? "Browser" : "Desktop");

        AvaloniaXamlLoader.Load(this);

        if (!OperatingSystem.IsBrowser())
        {
            var settings = _services.GetRequiredService<ISettingsService>();
            try { settings.LoadAsync().ConfigureAwait(false).GetAwaiter().GetResult(); }
            catch (Exception ex) { _logger?.LogWarning(ex, "Failed to load settings during init"); }
        }

        _services.GetRequiredService<IThemeService>().ApplyCurrentTheme();
        _services.GetRequiredService<IThemeService>().ApplyAccentColor();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var mainVm = _services!.GetRequiredService<MainViewModel>();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var windowStateService = _services!.GetRequiredService<IWindowStateService>();
            var window = new MainWindow { DataContext = mainVm };

            window.Opened  += async (_, _) => await windowStateService.RestoreAsync(window);
            window.Closing += async (_, _) => await windowStateService.SaveAsync(window);

            desktop.MainWindow = window;
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            singleView.MainView = new MainView { DataContext = mainVm };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ConfigureServices(IServiceCollection services, bool isBrowser)
    {
        services.AddLogging(b => { b.ClearProviders(); b.AddNLog(); });

        services.AddSingleton<IServiceProvider>(sp => sp);
        services.AddSingleton<ISettingsService,  SettingsService>();
        services.AddSingleton<IThemeService,      ThemeService>();
        services.AddSingleton<INavigationService, NavigationService>();
        if (!isBrowser)
            services.AddSingleton<IWindowStateService, WindowStateService>();

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<EditorViewModel>();
        services.AddSingleton<BatchViewModel>();
        services.AddSingleton<SettingsViewModel>();
    }

    private void OnDomainException(object sender, UnhandledExceptionEventArgs e)
    {
        var ex = e.ExceptionObject as Exception;
        if (_logger != null)
            _logger.LogCritical(ex, "Unhandled domain exception");
        else
            LogManager.GetCurrentClassLogger().Fatal(ex, "Unhandled domain exception (pre-DI)");
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _logger?.LogError(e.Exception, "Unobserved task exception");
        e.SetObserved();
    }
}
