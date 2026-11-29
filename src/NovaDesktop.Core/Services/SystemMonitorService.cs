using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using NovaDesktop.Core.Models;

namespace NovaDesktop.Core.Services;

public sealed class SystemMonitorService : IDisposable
{
    private readonly SettingsService _settings;
    private readonly object _sync = new();
    private CancellationTokenSource? _cts;
    private Task? _loopTask;
    private bool _isPaused;

    private ulong _prevIdle;
    private ulong _prevKernel;
    private ulong _prevUser;
    private bool _hasPrevCpu;

    private long _prevBytesReceived;
    private long _prevBytesSent;
    private DateTime _prevNetTime = DateTime.UtcNow;
    private bool _hasPrevNet;

    public SystemMetrics Latest { get; private set; } = new();
    public event EventHandler<SystemMetrics>? MetricsUpdated;

    public SystemMonitorService(SettingsService settings)
    {
        _settings = settings;
        SampleOnce();
    }

    public void Start()
    {
        if (_loopTask is not null) return;
        _cts = new CancellationTokenSource();
        _loopTask = Task.Run(() => MonitorLoopAsync(_cts.Token));
    }

    public void SetPaused(bool paused)
    {
        _isPaused = paused;
    }

    public SystemMetrics SampleOnce()
    {
        lock (_sync)
        {
            var metrics = new SystemMetrics
            {
                CpuUsagePercent = ReadCpuUsage(),
                CapturedAt = DateTime.Now
            };

            ReadMemory(metrics);
            ReadPower(metrics);
            ReadNetwork(metrics);

            Latest = metrics;
            return metrics;
        }
    }

    private async Task MonitorLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var intervalSec = GetEffectiveIntervalSeconds();
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(intervalSec), ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (_isPaused && _settings.Current.PauseUpdatesWhenHidden)
                continue;

            var snapshot = SampleOnce();
            MetricsUpdated?.Invoke(this, snapshot);
        }
    }

    private int GetEffectiveIntervalSeconds()
    {
        var baseSec = Math.Clamp(_settings.Current.MonitorIntervalSeconds, 1, 30);
        if (_settings.Current.BatterySaverEnabled)
            return Math.Max(baseSec, 10);

        if (_settings.Current.AutoBatterySaverOnBattery && Latest.IsOnBattery)
            return Math.Max(baseSec, 5);

        return baseSec;
    }

    private double ReadCpuUsage()
    {
        if (!GetSystemTimes(out var idleFt, out var kernelFt, out var userFt))
            return 0;

        var idle = ToUInt64(idleFt);
        var kernel = ToUInt64(kernelFt);
        var user = ToUInt64(userFt);

        if (!_hasPrevCpu)
        {
            _prevIdle = idle;
            _prevKernel = kernel;
            _prevUser = user;
            _hasPrevCpu = true;
            return 0;
        }

        var idleDiff = idle - _prevIdle;
        var kernelDiff = kernel - _prevKernel;
        var userDiff = user - _prevUser;

        _prevIdle = idle;
        _prevKernel = kernel;
        _prevUser = user;

        var total = kernelDiff + userDiff;
        if (total == 0) return 0;

        var busy = total > idleDiff ? total - idleDiff : 0;
        return Math.Clamp((busy * 100.0) / total, 0, 100);
    }

    private static void ReadMemory(SystemMetrics metrics)
    {
        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (!GlobalMemoryStatusEx(ref mem))
            return;

        const double bytesPerGb = 1024.0 * 1024.0 * 1024.0;
        metrics.RamTotalGb = mem.ullTotalPhys / bytesPerGb;
        metrics.RamAvailableGb = mem.ullAvailPhys / bytesPerGb;
        metrics.RamUsedGb = Math.Max(0, metrics.RamTotalGb - metrics.RamAvailableGb);
        metrics.RamUsagePercent = mem.dwMemoryLoad;
    }

    private static void ReadPower(SystemMetrics metrics)
    {
        if (!GetSystemPowerStatus(out var status))
            return;

        metrics.HasBattery = (status.BatteryFlag & 128) == 0;
        metrics.BatteryPercent = status.BatteryLifePercent <= 100 ? status.BatteryLifePercent : 100;
        metrics.IsCharging = status.ACLineStatus == 1 && (status.BatteryFlag & 8) != 0;
        metrics.IsOnBattery = metrics.HasBattery && status.ACLineStatus == 0;
    }

    private void ReadNetwork(SystemMetrics metrics)
    {
        try
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up
                            && n.NetworkInterfaceType != NetworkInterfaceType.Loopback
                            && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                .ToList();

            var wifi = interfaces.FirstOrDefault(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211);
            var primary = wifi ?? interfaces.FirstOrDefault();

            metrics.WifiConnected = wifi is not null;
            metrics.NetworkStatusText = primary is not null
                ? (wifi is not null ? $"Wi-Fi • {wifi.Name}" : $"Online • {primary.Name}")
                : "Offline";

            long totalRx = 0;
            long totalTx = 0;
            foreach (var ni in interfaces)
            {
                var stats = ni.GetIPv4Statistics();
                totalRx += stats.BytesReceived;
                totalTx += stats.BytesSent;
            }

            var now = DateTime.UtcNow;
            if (_hasPrevNet)
            {
                var elapsed = (now - _prevNetTime).TotalSeconds;
                if (elapsed > 0.1)
                {
                    var rxDelta = Math.Max(0, totalRx - _prevBytesReceived);
                    var txDelta = Math.Max(0, totalTx - _prevBytesSent);
                    metrics.DownloadMbps = (rxDelta * 8.0) / (elapsed * 1_000_000.0);
                    metrics.UploadMbps = (txDelta * 8.0) / (elapsed * 1_000_000.0);
                }
            }

            _prevBytesReceived = totalRx;
            _prevBytesSent = totalTx;
            _prevNetTime = now;
            _hasPrevNet = true;
        }
        catch
        {
            metrics.NetworkStatusText = "Unavailable";
        }
    }

    private static ulong ToUInt64(FILETIME ft) => ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime;

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public uint dwLowDateTime;
        public uint dwHighDateTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FILETIME lpIdleTime, out FILETIME lpKernelTime, out FILETIME lpUserTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);
}
