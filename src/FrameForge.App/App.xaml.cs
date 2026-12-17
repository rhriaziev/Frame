using System.Windows;
using System.Windows.Threading;
using FrameForge.App.Services;
using FrameForge.App.ViewModels;
using FrameForge.App.Views;
using FrameForge.Core.Games;
using FrameForge.Core.Hardware;
using FrameForge.Core.Optimization;
using FrameForge.Core.Optimization.Adapters;
using FrameForge.Core.Telemetry;
using FrameForge.Infrastructure.Discovery;
using FrameForge.Infrastructure.Hardware;
using FrameForge.Infrastructure.Storage;
using FrameForge.Infrastructure.Telemetry;
using Microsoft.Extensions.DependencyInjection;

namespace FrameForge.App;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;
    private HudOverlayWindow? _hudWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        var settingsStore = _serviceProvider.GetRequiredService<IHudSettingsStore>();
        var strings = _serviceProvider.GetRequiredService<AppStrings>();
        strings.SetLanguage(settingsStore.Load().Language);

        var splash = new SplashWindow();
        splash.SetProgress(0.08, strings.IsRussian ? "Запуск..." : "Starting...");
        splash.Show();

        InitializeAndShowMainAsync(splash);
    }

    private async void InitializeAndShowMainAsync(SplashWindow splash)
    {
        try
        {
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Loaded);

            if (_serviceProvider is null)
            {
                return;
            }

            var telemetryVm = _serviceProvider.GetRequiredService<TelemetryViewModel>();
            telemetryVm.HudVisibilityChanged += isVisible =>
            {
                if (isVisible)
                {
                    _hudWindow ??= CreateHudWindow(telemetryVm);
                    _hudWindow.Show();
                    WindowAppearance.SetClickThrough(_hudWindow, telemetryVm.IsHudClickThrough);
                }
                else
                {
                    _hudWindow?.Hide();
                }
            };
            telemetryVm.HudClickThroughChanged += enabled =>
            {
                if (_hudWindow is not null)
                {
                    WindowAppearance.SetClickThrough(_hudWindow, enabled);
                }
            };
            telemetryVm.HudAnchorChanged += anchor => _hudWindow?.ApplyAnchor(anchor);

            var mainVm = _serviceProvider.GetRequiredService<MainViewModel>();
            await mainVm.InitializeAsync((progress, status) => splash.SetProgress(progress, status));

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.Closed += (_, _) => _hudWindow?.Close();
            MainWindow = mainWindow;

            await splash.WaitUntilProgressVisualCompleteAsync();

            mainWindow.Show();
            mainWindow.Activate();
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            splash.Close();
        }
        catch
        {
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            splash.Close();
            throw;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hudWindow?.Close();
        _serviceProvider?.GetService<TelemetryViewModel>()?.Dispose();
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private static HudOverlayWindow CreateHudWindow(TelemetryViewModel telemetryVm)
    {
        var window = new HudOverlayWindow
        {
            DataContext = telemetryVm,
            Left = telemetryVm.HudWindowLeft,
            Top = telemetryVm.HudWindowTop
        };
        window.ApplyAnchor(telemetryVm.HudAnchor);
        window.SourceInitialized += (_, _) => WindowAppearance.SetClickThrough(window, telemetryVm.IsHudClickThrough);
        window.LocationChanged += (_, _) =>
        {
            if (window.IsLoaded && window.IsVisible)
            {
                telemetryVm.UpdateHudPosition(window.Left, window.Top, switchToFree: !window.IsApplyingAnchor);
            }
        };
        window.IsVisibleChanged += (_, _) =>
        {
            if (!window.IsVisible)
            {
                telemetryVm.NotifyHudClosed();
            }
        };
        return window;
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IHardwareDetector, WindowsHardwareDetector>();
        services.AddSingleton<IHardwareScorer, HardwareScorer>();
        services.AddSingleton<ITelemetryService, WindowsTelemetryService>();
        services.AddSingleton<IProcessMonitor, WindowsProcessMonitor>();
        services.AddSingleton<IHudSettingsStore>(_ => new JsonHudSettingsStore());

        services.AddSingleton<IGameProfileRepository>(_ => new JsonGameProfileRepository());
        services.AddSingleton<IGameDiscoveryService, WindowsGameDiscoveryService>();
        services.AddSingleton<IBackupService>(_ => new FileBackupService());

        services.AddSingleton<IConfigAdapter, IniConfigAdapter>();
        services.AddSingleton<IConfigAdapter, XmlConfigAdapter>();
        services.AddSingleton<IConfigAdapter, JsonConfigAdapter>();
        services.AddSingleton<IConfigAdapter, CfgConfigAdapter>();
        services.AddSingleton<IConfigAdapter, ValveKeyValuesAdapter>();
        services.AddSingleton<IConfigAdapterFactory, ConfigAdapterFactory>();

        services.AddSingleton<IOptimizationEngine, OptimizationEngine>();
        services.AddSingleton<IOptimizationApplier, OptimizationApplier>();

        services.AddSingleton<IDialogService, WpfDialogService>();
        services.AddSingleton<IShellService, WindowsShellService>();

        services.AddSingleton<AppStrings>();
        services.AddSingleton<TelemetryViewModel>();
        services.AddSingleton(sp => new MainViewModel(
            sp.GetRequiredService<IHardwareDetector>(),
            sp.GetRequiredService<IHardwareScorer>(),
            sp.GetRequiredService<IGameProfileRepository>(),
            sp.GetRequiredService<IGameDiscoveryService>(),
            sp.GetRequiredService<IOptimizationEngine>(),
            sp.GetRequiredService<IOptimizationApplier>(),
            sp.GetRequiredService<IBackupService>(),
            sp.GetRequiredService<IDialogService>(),
            sp.GetRequiredService<IShellService>(),
            sp.GetRequiredService<TelemetryViewModel>(),
            sp.GetService<IProcessMonitor>(),
            deferInitialScan: true));
        services.AddSingleton<MainWindow>();
    }
}
