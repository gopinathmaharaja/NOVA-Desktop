using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using NovaDesktop.App.Native;
using NovaDesktop.App.Services;
using NovaDesktop.App.Widgets;
using NovaDesktop.Core.Models;
using NovaDesktop.Core.Services;
using Button = System.Windows.Controls.Button;
using MessageBox = System.Windows.MessageBox;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using RadioButton = System.Windows.Controls.RadioButton;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace NovaDesktop.App;

public partial class MainWindow : Window
{
    private readonly SettingsService _settings;
    private readonly ThemeResourceService _themeResources;
    private readonly SystemMonitorService _monitor;
    private readonly WallpaperService _wallpapers;
    private readonly QuickLaunchService _quickLaunch;
    private readonly StartupService _startup;
    private readonly WidgetHostManager _widgets;
    private readonly Action _exitAction;
    private bool _isLoadingUi = true;

    public MainWindow(
        SettingsService settings,
        ThemeResourceService themeResources,
        SystemMonitorService monitor,
        WallpaperService wallpapers,
        QuickLaunchService quickLaunch,
        StartupService startup,
        WidgetHostManager widgets,
        Action exitAction)
    {
        _settings = settings;
        _themeResources = themeResources;
        _monitor = monitor;
        _wallpapers = wallpapers;
        _quickLaunch = quickLaunch;
        _startup = startup;
        _widgets = widgets;
        _exitAction = exitAction;

        // Guard against WPF control initialization events (e.g. Slider.Minimum clamping) mutating settings before LoadUiFromSettings runs.
        _isLoadingUi = true;
        InitializeComponent();

        SidebarArchText.Text = $"{RuntimeInformation.ProcessArchitecture} Native • Low Power";

        SourceInitialized += (_, _) => DesktopWidgetInterop.ConfigureDashboardWindow(this, _themeResources.CurrentPalette.IsDark);
        _themeResources.ThemeApplied += (_, palette) => DesktopWidgetInterop.ConfigureDashboardWindow(this, palette.IsDark);
        _monitor.MetricsUpdated += (_, m) => Dispatcher.BeginInvoke(() => UpdateHomeMetrics(m));
        _wallpapers.WallpaperChanged += (_, _) => Dispatcher.BeginInvoke(RefreshHomeAndGallery);
        _wallpapers.HistoryUpdated += (_, _) => Dispatcher.BeginInvoke(RefreshWallpaperGallery);
        _settings.SettingsChanged += (_, _) => Dispatcher.BeginInvoke(LoadUiFromSettings);

        LoadUiFromSettings();
        RefreshHomeAndGallery();
        UpdateHomeMetrics(_monitor.Latest);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_settings.Current.RunInBackgroundOnClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnClosing(e);
        _exitAction();
    }

    private void OnNavChecked(object sender, RoutedEventArgs e)
    {
        if (PageHome is null) return;
        if (sender is not RadioButton { Tag: string page }) return;

        PageHome.Visibility = page == "Home" ? Visibility.Visible : Visibility.Collapsed;
        PageWidgets.Visibility = page == "Widgets" ? Visibility.Visible : Visibility.Collapsed;
        PageWallpapers.Visibility = page == "Wallpapers" ? Visibility.Visible : Visibility.Collapsed;
        PageAppearance.Visibility = page == "Appearance" ? Visibility.Visible : Visibility.Collapsed;
        PageQuickLaunch.Visibility = page == "QuickLaunch" ? Visibility.Visible : Visibility.Collapsed;
        PageSettings.Visibility = page == "Settings" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void LoadUiFromSettings()
    {
        _isLoadingUi = true;
        try
        {
            var s = _settings.Current;
            SidebarHotkeyText.Text = $"Shortcut: {s.GlobalHotkey}";

            HomeWidgetsToggle.IsChecked = s.WidgetsGloballyVisible;
            HomeBatterySaverToggle.IsChecked = s.BatterySaverEnabled;
            HomeThemeSummary.Text = $"{s.ThemeMode} • {s.AccentMode}";
            HomeAccentHex.Text = _themeResources.CurrentPalette.AccentHex;

            ChkClockVisible.IsChecked = s.Widgets.GetValueOrDefault("clock")?.IsVisible ?? true;
            ChkSysMonVisible.IsChecked = s.Widgets.GetValueOrDefault("sysmon")?.IsVisible ?? true;
            ChkQuickLaunchVisible.IsChecked = s.Widgets.GetValueOrDefault("quicklaunch")?.IsVisible ?? true;
            ChkInspirationVisible.IsChecked = s.Widgets.GetValueOrDefault("inspiration")?.IsVisible ?? true;

            var firstWidget = s.Widgets.Values.FirstOrDefault();
            ChkLockPositions.IsChecked = firstWidget?.IsLocked ?? false;
            ChkClickThrough.IsChecked = firstWidget?.ClickThrough ?? false;
            ChkAlwaysOnDesktop.IsChecked = firstWidget?.AlwaysOnDesktop ?? true;
            ChkSnapToGrid.IsChecked = s.SnapToGrid;

            SliderOpacity.Value = s.WidgetOpacity;
            OpacityLabel.Text = $"Widget Opacity: {s.WidgetOpacity * 100:F0}%";
            SliderScale.Value = s.WidgetScale;
            ScaleLabel.Text = $"Widget Scale: {s.WidgetScale * 100:F0}%";

            Chk24Hour.IsChecked = s.Clock.Use24HourFormat;
            ChkShowSeconds.IsChecked = s.Clock.ShowSeconds;
            ChkMonitorCompact.IsChecked = s.SystemMonitor.CompactMode;
            ComboClockAlign.SelectedIndex = (int)s.Clock.Alignment;
            SliderClockSize.Value = s.Clock.TimeFontSize;

            ChkAutoDaily.IsChecked = s.AutoUpdateDaily;
            ChkSourceBing.IsChecked = s.EnableBingSource;
            ChkSourceSpotlight.IsChecked = s.EnableSpotlightSource;
            ChkSourceCurated.IsChecked = s.EnableCuratedOnlineSource;
            TxtRefreshTime.Text = s.RefreshTime;
            ComboFitMode.SelectedIndex = (int)s.WallpaperFitMode;

            RadThemeDark.IsChecked = s.ThemeMode == ThemeMode.Dark;
            RadThemeLight.IsChecked = s.ThemeMode == ThemeMode.Light;
            RadThemeAuto.IsChecked = s.ThemeMode == ThemeMode.Auto;

            RadAccentWallpaper.IsChecked = s.AccentMode == AccentMode.WallpaperAuto;
            RadAccentSystem.IsChecked = s.AccentMode == AccentMode.WindowsSystem;
            RadAccentFixed.IsChecked = s.AccentMode == AccentMode.Fixed;
            RadAccentCustom.IsChecked = s.AccentMode == AccentMode.Custom;
            TxtCustomAccentHex.Text = s.CustomAccentHex;
            ChkAnimations.IsChecked = s.EnableAnimations;

            ChkLaunchStartup.IsChecked = s.LaunchOnStartup;
            ChkStartMinimized.IsChecked = s.StartMinimized;
            ChkRunBackground.IsChecked = s.RunInBackgroundOnClose;
            ChkNotifications.IsChecked = s.ShowNotifications;

            ChkBatterySaver.IsChecked = s.BatterySaverEnabled;
            ChkAutoBattery.IsChecked = s.AutoBatterySaverOnBattery;
            ChkPauseHidden.IsChecked = s.PauseUpdatesWhenHidden;

            ShortcutsManagerList.ItemsSource = _quickLaunch.GetShortcuts();
        }
        finally
        {
            _isLoadingUi = false;
        }
    }

    private void RefreshHomeAndGallery()
    {
        var current = _wallpapers.GetCurrentWallpaper();
        if (current is not null && File.Exists(current.LocalPath))
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = 640;
                bmp.UriSource = new Uri(current.LocalPath);
                bmp.EndInit();
                bmp.Freeze();
                HomeWallpaperPreview.Source = bmp;
                HomeWallpaperTitle.Text = current.Title;
            }
            catch
            {
                HomeWallpaperTitle.Text = current.Title;
            }
        }
        else
        {
            HomeWallpaperTitle.Text = "No wallpaper cached yet";
        }

        var nextAt = _wallpapers.GetNextScheduledUpdateLocal();
        HomeNextUpdateText.Text = $"Next daily update: {nextAt:ddd h:mm tt}";
        HomeAccentHex.Text = _themeResources.CurrentPalette.AccentHex;
        RefreshWallpaperGallery();
    }

    private void RefreshWallpaperGallery()
    {
        var items = _wallpapers.GetHistory();
        if (ChkFavoritesOnly.IsChecked == true)
            items = items.Where(w => w.IsFavorite).ToList();
        WallpaperGalleryList.ItemsSource = items;
    }

    private void UpdateHomeMetrics(SystemMetrics m)
    {
        var bat = m.HasBattery ? $"{m.BatteryPercent}%{(m.IsCharging ? " (Charging)" : "")}" : "AC";
        HomeMetricsSummary.Text = $"CPU {m.CpuUsagePercent:F0}%  •  RAM {m.RamUsedGb:F1}/{m.RamTotalGb:F1} GB  •  Battery {bat}";
    }

    private void OnHomeWidgetsToggleClick(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _settings.Update(s => s.WidgetsGloballyVisible = HomeWidgetsToggle.IsChecked == true);
    }

    private void OnHomeBatterySaverClick(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _settings.Update(s => s.BatterySaverEnabled = HomeBatterySaverToggle.IsChecked == true);
    }

    private void OnPrevWallpaperClick(object sender, RoutedEventArgs e) => _wallpapers.NavigateHistory(1);
    private void OnNextWallpaperClick(object sender, RoutedEventArgs e) => _wallpapers.NavigateHistory(-1);

    private async void OnRefreshWallpaperClick(object sender, RoutedEventArgs e)
    {
        await _wallpapers.RefreshDailyWallpaperAsync(forceDownload: true);
        RefreshHomeAndGallery();
    }

    private void OnPresetDeveloperClick(object sender, RoutedEventArgs e) => _widgets.ApplyPresetLayout("Developer");
    private void OnPresetMinimalClick(object sender, RoutedEventArgs e) => _widgets.ApplyPresetLayout("Minimal");
    private void OnPresetCompactClick(object sender, RoutedEventArgs e) => _widgets.ApplyPresetLayout("Compact");

    private void OnWidgetVisibilityChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _settings.Update(s =>
        {
            s.Widgets["clock"].IsVisible = ChkClockVisible.IsChecked == true;
            s.Widgets["sysmon"].IsVisible = ChkSysMonVisible.IsChecked == true;
            s.Widgets["quicklaunch"].IsVisible = ChkQuickLaunchVisible.IsChecked == true;
            s.Widgets["inspiration"].IsVisible = ChkInspirationVisible.IsChecked == true;
        });
    }

    private void OnWidgetBehaviorChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _settings.Update(s =>
        {
            s.SnapToGrid = ChkSnapToGrid.IsChecked == true;
            foreach (var w in s.Widgets.Values)
            {
                w.IsLocked = ChkLockPositions.IsChecked == true;
                w.ClickThrough = ChkClickThrough.IsChecked == true;
                w.AlwaysOnDesktop = ChkAlwaysOnDesktop.IsChecked == true;
            }
        });
    }

    private void OnOpacityScaleChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoadingUi || OpacityLabel is null || ScaleLabel is null) return;
        OpacityLabel.Text = $"Widget Opacity: {SliderOpacity.Value * 100:F0}%";
        ScaleLabel.Text = $"Widget Scale: {SliderScale.Value * 100:F0}%";
        _settings.Update(s =>
        {
            s.WidgetOpacity = SliderOpacity.Value;
            s.WidgetScale = SliderScale.Value;
        });
    }

    private void OnClockOptionsChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _settings.Update(s =>
        {
            s.Clock.Use24HourFormat = Chk24Hour.IsChecked == true;
            s.Clock.ShowSeconds = ChkShowSeconds.IsChecked == true;
            s.SystemMonitor.CompactMode = ChkMonitorCompact.IsChecked == true;
        });
    }

    private void OnClockAlignChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || ComboClockAlign.SelectedIndex < 0) return;
        _settings.Update(s => s.Clock.Alignment = (ClockAlignment)ComboClockAlign.SelectedIndex);
    }

    private void OnClockSizeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoadingUi) return;
        _settings.Update(s => s.Clock.TimeFontSize = SliderClockSize.Value);
    }

    private void OnWallpaperSettingsChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _settings.Update(s =>
        {
            s.AutoUpdateDaily = ChkAutoDaily.IsChecked == true;
            s.EnableBingSource = ChkSourceBing.IsChecked == true;
            s.EnableSpotlightSource = ChkSourceSpotlight.IsChecked == true;
            s.EnableCuratedOnlineSource = ChkSourceCurated.IsChecked == true;
        });
    }

    private void OnSaveRefreshTimeClick(object sender, RoutedEventArgs e)
    {
        if (!TimeSpan.TryParse(TxtRefreshTime.Text.Trim(), out var ts))
        {
            MessageBox.Show("Please enter a valid 24-hour time such as 07:00 or 18:30.", "NOVA Desktop");
            return;
        }
        _settings.Update(s => s.RefreshTime = $"{ts.Hours:D2}:{ts.Minutes:D2}");
        RefreshHomeAndGallery();
    }

    private void OnFitModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || ComboFitMode.SelectedIndex < 0) return;
        _settings.Update(s => s.WallpaperFitMode = (WallpaperFitMode)ComboFitMode.SelectedIndex);
        var current = _wallpapers.GetCurrentWallpaper();
        if (current is not null) _wallpapers.ApplyWallpaper(current);
    }

    private void OnWallpaperFilterChanged(object sender, RoutedEventArgs e) => RefreshWallpaperGallery();

    private void OnAddLocalFolderClick(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select a local folder containing wallpaper images"
        };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            _settings.Update(s =>
            {
                if (!s.LocalWallpaperFolders.Contains(dialog.SelectedPath, StringComparer.OrdinalIgnoreCase))
                    s.LocalWallpaperFolders.Add(dialog.SelectedPath);
            });
            var count = _wallpapers.ScanLocalFolders();
            MessageBox.Show($"Scanned folder and imported {count} new wallpapers.", "NOVA Desktop");
        }
    }

    private void OnApplyGalleryWallpaperClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: WallpaperItem item })
            _wallpapers.ApplyWallpaper(item);
    }

    private void OnToggleFavoriteWallpaperClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: WallpaperItem item })
            _wallpapers.ToggleFavorite(item.Id);
    }

    private void OnThemeModeChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        var mode = RadThemeLight.IsChecked == true ? ThemeMode.Light
            : RadThemeAuto.IsChecked == true ? ThemeMode.Auto
            : ThemeMode.Dark;
        _settings.Update(s => s.ThemeMode = mode);
    }

    private void OnAccentModeChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        var mode = RadAccentSystem.IsChecked == true ? AccentMode.WindowsSystem
            : RadAccentFixed.IsChecked == true ? AccentMode.Fixed
            : RadAccentCustom.IsChecked == true ? AccentMode.Custom
            : AccentMode.WallpaperAuto;
        _settings.Update(s => s.AccentMode = mode);
    }

    private void OnApplyCustomHexClick(object sender, RoutedEventArgs e)
    {
        var hex = ThemeAccentEngine.NormalizeHex(TxtCustomAccentHex.Text, "#A855F7");
        TxtCustomAccentHex.Text = hex;
        _settings.Update(s =>
        {
            s.CustomAccentHex = hex;
            s.AccentMode = AccentMode.Custom;
        });
    }

    private void OnAnimationsChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _settings.Update(s => s.EnableAnimations = ChkAnimations.IsChecked == true);
    }

    private void OnBrowseShortcutClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Title = "Select Application", Filter = "Executables (*.exe)|*.exe|All Files (*.*)|*.*" };
        if (dlg.ShowDialog() == true)
        {
            TxtShortcutTarget.Text = dlg.FileName;
            if (string.IsNullOrWhiteSpace(TxtShortcutTitle.Text))
                TxtShortcutTitle.Text = Path.GetFileNameWithoutExtension(dlg.FileName);
        }
    }

    private void OnAddShortcutClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtShortcutTitle.Text) || string.IsNullOrWhiteSpace(TxtShortcutTarget.Text))
        {
            MessageBox.Show("Enter both a title and a target path or URL.", "NOVA Desktop");
            return;
        }
        _quickLaunch.AddShortcut(TxtShortcutTitle.Text, TxtShortcutTarget.Text);
        TxtShortcutTitle.Clear();
        TxtShortcutTarget.Clear();
    }

    private void OnMoveShortcutUpClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id }) _quickLaunch.MoveShortcut(id, -1);
    }

    private void OnMoveShortcutDownClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id }) _quickLaunch.MoveShortcut(id, 1);
    }

    private void OnRemoveShortcutClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id }) _quickLaunch.RemoveShortcut(id);
    }

    private void OnResetShortcutsClick(object sender, RoutedEventArgs e) => _quickLaunch.ResetDefaults();

    private void OnGeneralSettingsChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        var startupEnabled = ChkLaunchStartup.IsChecked == true;
        var startMinimized = ChkStartMinimized.IsChecked == true;

        _startup.SetStartupEnabled(startupEnabled, startMinimized);
        _settings.Update(s =>
        {
            s.LaunchOnStartup = startupEnabled;
            s.StartMinimized = startMinimized;
            s.RunInBackgroundOnClose = ChkRunBackground.IsChecked == true;
            s.ShowNotifications = ChkNotifications.IsChecked == true;
        });
    }

    private void OnPerformanceSettingsChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _settings.Update(s =>
        {
            s.BatterySaverEnabled = ChkBatterySaver.IsChecked == true;
            s.AutoBatterySaverOnBattery = ChkAutoBattery.IsChecked == true;
            s.PauseUpdatesWhenHidden = ChkPauseHidden.IsChecked == true;
        });
    }

    private void OnExportSettingsClick(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "JSON Files (*.json)|*.json", FileName = "nova-desktop-settings.json" };
        if (dlg.ShowDialog() == true)
        {
            _settings.ExportTo(dlg.FileName);
            MessageBox.Show("Settings exported successfully.", "NOVA Desktop");
        }
    }

    private void OnImportSettingsClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "JSON Files (*.json)|*.json" };
        if (dlg.ShowDialog() == true && _settings.ImportFrom(dlg.FileName))
            MessageBox.Show("Settings imported successfully.", "NOVA Desktop");
    }

    private void OnResetSettingsClick(object sender, RoutedEventArgs e)
    {
        _settings.ResetToDefaults();
        _startup.SetStartupEnabled(false, false);
        MessageBox.Show("All settings reset to defaults.", "NOVA Desktop");
    }

    private void OnExitClick(object sender, RoutedEventArgs e) => _exitAction();
}
