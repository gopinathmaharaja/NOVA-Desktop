using NovaDesktop.App.Native;
using NovaDesktop.App.Services;
using NovaDesktop.App.Widgets;
using NovaDesktop.Core.Services;

namespace NovaDesktop.App;

public partial class App : Application
{
    private Mutex? _singleInstanceMutex;
    private AppPaths? _paths;
    private SettingsService? _settings;
    private ThemeAccentEngine? _accentEngine;
    private ThemeResourceService? _themeResources;
    private SystemMonitorService? _monitor;
    private WallpaperService? _wallpapers;
    private QuickLaunchService? _quickLaunch;
    private DailyInspirationService? _inspiration;
    private StartupService? _startup;
    private WidgetHostManager? _widgets;
    private TrayIconService? _tray;
    private GlobalHotkeyService? _hotkey;
    private MainWindow? _dashboard;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "NovaDesktop_SingleInstance_Mutex", out var isNewInstance);
        if (!isNewInstance)
        {
            Shutdown();
            return;
        }

        _paths = new AppPaths();
        _settings = new SettingsService(_paths);
        _accentEngine = new ThemeAccentEngine();
        _themeResources = new ThemeResourceService(_accentEngine);
        _monitor = new SystemMonitorService(_settings);
        _wallpapers = new WallpaperService(_paths, _settings, _accentEngine);
        _quickLaunch = new QuickLaunchService(_settings);
        _inspiration = new DailyInspirationService();
        _startup = new StartupService();

        _themeResources.Apply(_settings.Current);

        _widgets = new WidgetHostManager(_settings, _monitor, _quickLaunch, _inspiration);
        _widgets.Initialize();

        _settings.SettingsChanged += (_, updated) =>
        {
            Dispatcher.BeginInvoke(() =>
            {
                _themeResources.Apply(updated);
                _widgets.SyncAll();
                _tray?.UpdateBatterySaverState(updated.BatterySaverEnabled);
            });
        };

        _wallpapers.WallpaperChanged += (_, item) =>
        {
            Dispatcher.BeginInvoke(() =>
            {
                _themeResources.Apply(_settings.Current);
                if (_settings.Current.ShowNotifications)
                    _tray?.ShowNotification("Wallpaper Updated", item.Title);
            });
        };

        _tray = new TrayIconService();
        _tray.UpdateBatterySaverState(_settings.Current.BatterySaverEnabled);
        _tray.OpenDashboardRequested += (_, _) => ShowDashboard();
        _tray.ToggleWidgetsRequested += (_, _) => _widgets.ToggleGlobalVisibility();
        _tray.NextWallpaperRequested += async (_, _) => await _wallpapers.RefreshDailyWallpaperAsync(forceDownload: true);
        _tray.ToggleBatterySaverRequested += (_, _) =>
        {
            _settings.Update(s => s.BatterySaverEnabled = !s.BatterySaverEnabled);
        };
        _tray.ExitRequested += (_, _) => ExitApplication();

        _hotkey = new GlobalHotkeyService();
        _hotkey.HotkeyPressed += (_, _) => _widgets.ToggleGlobalVisibility();
        _hotkey.Register(_settings.Current.GlobalHotkey);

        _monitor.Start();
        _wallpapers.StartScheduler();

        var startMinimized = e.Args.Contains("--minimized", StringComparer.OrdinalIgnoreCase)
                             || _settings.Current.StartMinimized;
        if (!startMinimized)
        {
            ShowDashboard();
        }

        if (_wallpapers.GetCurrentWallpaper() is null)
        {
            await _wallpapers.RefreshDailyWallpaperAsync(forceDownload: false);
        }
    }

    public void ShowDashboard()
    {
        if (_dashboard is null)
        {
            _dashboard = new MainWindow(
                _settings!,
                _themeResources!,
                _monitor!,
                _wallpapers!,
                _quickLaunch!,
                _startup!,
                _widgets!,
                ExitApplication);
        }

        if (!_dashboard.IsVisible)
            _dashboard.Show();

        if (_dashboard.WindowState == WindowState.Minimized)
            _dashboard.WindowState = WindowState.Normal;

        _dashboard.Activate();
    }

    public void ExitApplication()
    {
        _hotkey?.Dispose();
        _tray?.Dispose();
        _widgets?.Dispose();
        _wallpapers?.Dispose();
        _monitor?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        Shutdown();
    }
}
