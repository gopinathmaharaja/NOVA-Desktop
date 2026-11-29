using NovaDesktop.Core.Models;
using NovaDesktop.Core.Services;

namespace NovaDesktop.App.Widgets;

public partial class SystemMonitorWidgetWindow : WidgetWindowBase
{
    private readonly SettingsService _settings;
    private readonly SystemMonitorService _monitor;

    public SystemMonitorWidgetWindow(SettingsService settings, SystemMonitorService monitor)
        : base(settings, "sysmon")
    {
        _settings = settings;
        _monitor = monitor;
        InitializeComponent();

        _monitor.MetricsUpdated += (_, m) => Dispatcher.BeginInvoke(() => RenderMetrics(m));
        RenderMetrics(_monitor.Latest);
    }

    public override void ApplyConfig(AppSettings appSettings)
    {
        var compact = appSettings.SystemMonitor.CompactMode;
        if (appSettings.Widgets.TryGetValue("sysmon", out var cfg))
        {
            cfg.Height = compact ? 148 : 236;
        }

        BatteryRow.Visibility = !compact && appSettings.SystemMonitor.ShowBattery ? Visibility.Visible : Visibility.Collapsed;
        NetworkRow.Visibility = !compact && appSettings.SystemMonitor.ShowNetworkSpeed ? Visibility.Visible : Visibility.Collapsed;

        base.ApplyConfig(appSettings);
        RenderMetrics(_monitor.Latest);
    }

    private void RenderMetrics(SystemMetrics m)
    {
        CpuValueText.Text = $"{m.CpuUsagePercent:F0}%";
        CpuBar.Value = m.CpuUsagePercent;

        RamLabelText.Text = $"Memory ({m.RamAvailableGb:F1} GB free)";
        RamValueText.Text = $"{m.RamUsedGb:F1} / {m.RamTotalGb:F1} GB";
        RamBar.Value = m.RamUsagePercent;

        if (m.HasBattery)
        {
            var chargeLabel = m.IsCharging ? " • Charging" : (m.IsOnBattery ? " • Battery" : " • Plugged In");
            BatteryValueText.Text = $"{m.BatteryPercent}%{chargeLabel}";
            BatteryBar.Value = m.BatteryPercent;
            PowerBadge.Text = m.IsCharging ? "CHARGING" : (m.IsOnBattery ? $"{m.BatteryPercent}% BAT" : "AC");
        }
        else
        {
            BatteryValueText.Text = "AC Desktop";
            BatteryBar.Value = 100;
            PowerBadge.Text = "AC";
        }

        NetworkStatusText.Text = m.NetworkStatusText;
        NetworkSpeedText.Text = $"↓ {m.DownloadMbps:F1}  ↑ {m.UploadMbps:F1} Mbps";
    }
}
