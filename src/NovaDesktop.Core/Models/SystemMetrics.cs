namespace NovaDesktop.Core.Models;

public sealed class SystemMetrics
{
    public double CpuUsagePercent { get; set; }
    public double RamUsagePercent { get; set; }
    public double RamUsedGb { get; set; }
    public double RamTotalGb { get; set; }
    public double RamAvailableGb { get; set; }
    public int BatteryPercent { get; set; } = 100;
    public bool HasBattery { get; set; } = true;
    public bool IsCharging { get; set; }
    public bool IsOnBattery { get; set; }
    public bool WifiConnected { get; set; }
    public string NetworkStatusText { get; set; } = "Disconnected";
    public double DownloadMbps { get; set; }
    public double UploadMbps { get; set; }
    public DateTime CapturedAt { get; set; } = DateTime.Now;
}
