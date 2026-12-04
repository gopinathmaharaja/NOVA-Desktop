using System.IO;
using NovaDesktop.Core.Models;
using NovaDesktop.Core.Services;

namespace NovaDesktop.Tests;

public sealed class CoreServicesTests : IDisposable
{
    private readonly string _tempDir;
    private readonly AppPaths _paths;

    public CoreServicesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "NovaDesktopTests_" + Guid.NewGuid().ToString("N"));
        _paths = new AppPaths(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }
        catch
        {
            // Ignore cleanup lock in temp.
        }
    }

    [Fact]
    public void SettingsService_PersistsAndResetsCorrectly()
    {
        var svc = new SettingsService(_paths);
        svc.Update(s =>
        {
            s.BatterySaverEnabled = true;
            s.WidgetOpacity = 0.72;
            s.WidgetScale = 1.25;
            s.Clock.TimeFontSize = 62;
            s.RefreshTime = "08:30";
        });

        var reloaded = new SettingsService(_paths);
        Assert.True(reloaded.Current.BatterySaverEnabled);
        Assert.Equal(0.72, reloaded.Current.WidgetOpacity, 2);
        Assert.Equal(1.25, reloaded.Current.WidgetScale, 2);
        Assert.Equal(62, reloaded.Current.Clock.TimeFontSize, 2);
        Assert.Equal("08:30", reloaded.Current.RefreshTime);

        var exportPath = Path.Combine(_tempDir, "backup.json");
        reloaded.ExportTo(exportPath);

        reloaded.ResetToDefaults();
        Assert.False(reloaded.Current.BatterySaverEnabled);
        Assert.Equal("07:00", reloaded.Current.RefreshTime);

        Assert.True(reloaded.ImportFrom(exportPath));
        Assert.True(reloaded.Current.BatterySaverEnabled);
    }

    [Fact]
    public void ThemeAccentEngine_ExtractsVibrantColorAndEnsuresContrast()
    {
        // BGRA pixels: vibrant cyan (#00B4F0 -> B=240, G=180, R=0, A=255)
        var pixels = new byte[16 * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = 240;     // B
            pixels[i + 1] = 180; // G
            pixels[i + 2] = 0;   // R
            pixels[i + 3] = 255; // A
        }

        var hex = ThemeAccentEngine.ExtractAccentFromBgra32(pixels);
        Assert.StartsWith("#", hex);
        Assert.Equal(7, hex.Length);

        var darkFg = ThemeAccentEngine.GetReadableForegroundHex(240, 240, 240);
        Assert.Equal("#09101C", darkFg);

        var lightFg = ThemeAccentEngine.GetReadableForegroundHex(20, 25, 40);
        Assert.Equal("#F8FAFC", lightFg);

        var engine = new ThemeAccentEngine();
        var palette = engine.BuildPalette(new AppSettings
        {
            ThemeMode = ThemeMode.Dark,
            AccentMode = AccentMode.Custom,
            CustomAccentHex = "#A855F7"
        });
        Assert.True(palette.IsDark);
        Assert.Equal("#A855F7", palette.AccentHex);
    }

    [Fact]
    public void DailyInspirationService_IsDeterministicPerDateAndCycles()
    {
        var svc = new DailyInspirationService();
        Assert.True(svc.TotalCount >= 25);

        var d1 = new DateTime(2026, 11, 30);
        var item1 = svc.GetForDate(d1);
        var item1Again = svc.GetForDate(d1);
        Assert.Equal(item1.Text, item1Again.Text);

        var next = svc.GetNext(item1);
        Assert.NotEqual(item1.Text, next.Text);
    }

    [Fact]
    public void QuickLaunchService_ManagesShortcutsAndBlocksUnsafeSchemes()
    {
        var settings = new SettingsService(_paths);
        var ql = new QuickLaunchService(settings);

        Assert.True(ql.GetShortcuts().Count >= 5);

        ql.AddShortcut("Docs", "https://learn.microsoft.com");
        var added = ql.GetShortcuts().First(x => x.Title == "Docs");
        ql.MoveShortcut(added.Id, -1);
        ql.RemoveShortcut(added.Id);
        Assert.DoesNotContain(ql.GetShortcuts(), x => x.Title == "Docs");

        var unsafeItem = new QuickLaunchItem { Title = "Bad", TargetPath = "javascript:alert(1)" };
        Assert.False(ql.Launch(unsafeItem, out var err));
        Assert.NotNull(err);
    }

    [Fact]
    public void WallpaperService_ValidatesHttpsUrls()
    {
        Assert.True(WallpaperService.IsValidHttpsUrl("https://www.bing.com/th?id=OHR.Test.jpg"));
        Assert.False(WallpaperService.IsValidHttpsUrl("http://example.com/img.jpg"));
        Assert.False(WallpaperService.IsValidHttpsUrl("file:///C:/Windows/win.ini"));
        Assert.False(WallpaperService.IsValidHttpsUrl("not-a-url"));
    }

    [Fact]
    public void SystemMonitorService_ReadsValidHardwareSnapshot()
    {
        var settings = new SettingsService(_paths);
        using var monitor = new SystemMonitorService(settings);
        var m = monitor.SampleOnce();

        Assert.InRange(m.CpuUsagePercent, 0, 100);
        Assert.True(m.RamTotalGb > 0);
        Assert.InRange(m.RamUsagePercent, 0, 100);
        Assert.InRange(m.BatteryPercent, 0, 100);
    }
}
