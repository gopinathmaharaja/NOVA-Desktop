using NovaDesktop.Core.Models;
using NovaDesktop.Core.Services;

namespace NovaDesktop.App.Widgets;

public sealed class WidgetHostManager : IDisposable
{
    private readonly SettingsService _settings;
    private readonly SystemMonitorService _monitor;
    private readonly QuickLaunchService _quickLaunch;
    private readonly DailyInspirationService _inspiration;

    private readonly Dictionary<string, WidgetWindowBase> _windows = new();

    public WidgetHostManager(
        SettingsService settings,
        SystemMonitorService monitor,
        QuickLaunchService quickLaunch,
        DailyInspirationService inspiration)
    {
        _settings = settings;
        _monitor = monitor;
        _quickLaunch = quickLaunch;
        _inspiration = inspiration;
    }

    public void Initialize()
    {
        _windows["clock"] = new ClockWidgetWindow(_settings);
        _windows["sysmon"] = new SystemMonitorWidgetWindow(_settings, _monitor);
        _windows["quicklaunch"] = new QuickLaunchWidgetWindow(_settings, _quickLaunch);
        _windows["inspiration"] = new DailyInspirationWidgetWindow(_settings, _inspiration);

        SyncAll();
    }

    public void SyncAll()
    {
        var current = _settings.Current;
        var anyVisible = false;

        foreach (var (id, win) in _windows)
        {
            var isWidgetVisible = current.WidgetsGloballyVisible
                                  && current.Widgets.TryGetValue(id, out var cfg)
                                  && cfg.IsVisible;

            win.ApplyConfig(current);

            if (isWidgetVisible)
            {
                if (!win.IsVisible) win.Show();
                anyVisible = true;
            }
            else
            {
                if (win.IsVisible) win.Hide();
            }
        }

        _monitor.SetPaused(!anyVisible);
    }

    public void ToggleGlobalVisibility()
    {
        _settings.Update(s => s.WidgetsGloballyVisible = !s.WidgetsGloballyVisible);
        SyncAll();
    }

    public void ApplyPresetLayout(string presetName)
    {
        _settings.Update(s =>
        {
            s.ActiveLayoutName = presetName;
            var screenWidth = SystemParameters.WorkArea.Width;
            var screenHeight = SystemParameters.WorkArea.Height;

            if (presetName == "Minimal")
            {
                s.Widgets["clock"].IsVisible = true;
                s.Widgets["clock"].Left = 48;
                s.Widgets["clock"].Top = 48;
                s.Widgets["sysmon"].IsVisible = false;
                s.Widgets["quicklaunch"].IsVisible = true;
                s.Widgets["quicklaunch"].Left = Math.Max(48, (screenWidth - 360) / 2);
                s.Widgets["quicklaunch"].Top = screenHeight - 132;
                s.Widgets["inspiration"].IsVisible = false;
            }
            else if (presetName == "Compact")
            {
                s.SystemMonitor.CompactMode = true;
                s.Widgets["clock"].IsVisible = true;
                s.Widgets["clock"].Left = 32;
                s.Widgets["clock"].Top = 32;
                s.Widgets["sysmon"].IsVisible = true;
                s.Widgets["sysmon"].Left = 32;
                s.Widgets["sysmon"].Top = 192;
                s.Widgets["quicklaunch"].IsVisible = true;
                s.Widgets["quicklaunch"].Left = 32;
                s.Widgets["quicklaunch"].Top = 360;
                s.Widgets["inspiration"].IsVisible = true;
                s.Widgets["inspiration"].Left = 32;
                s.Widgets["inspiration"].Top = 480;
            }
            else // "Developer"
            {
                s.SystemMonitor.CompactMode = false;
                var defaults = AppSettings.CreateDefaultWidgets();
                foreach (var kvp in defaults)
                {
                    s.Widgets[kvp.Key].IsVisible = true;
                    s.Widgets[kvp.Key].Left = kvp.Value.Left;
                    s.Widgets[kvp.Key].Top = kvp.Value.Top;
                }
            }
        });

        SyncAll();
    }

    public void Dispose()
    {
        foreach (var win in _windows.Values)
            win.Close();
        _windows.Clear();
    }
}
