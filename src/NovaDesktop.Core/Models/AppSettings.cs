namespace NovaDesktop.Core.Models;

public enum ThemeMode
{
    Dark,
    Light,
    Auto
}

public enum AccentMode
{
    WallpaperAuto,
    WindowsSystem,
    Fixed,
    Custom
}

public enum ClockAlignment
{
    Left,
    Center,
    Right
}

public sealed class WidgetInstanceConfig
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public bool IsVisible { get; set; } = true;
    public double Left { get; set; } = 48;
    public double Top { get; set; } = 48;
    public double Width { get; set; } = 340;
    public double Height { get; set; } = 160;
    public bool IsLocked { get; set; } = false;
    public bool ClickThrough { get; set; } = false;
    public bool AlwaysOnDesktop { get; set; } = true;
    public double? CustomOpacity { get; set; }
    public double? CustomScale { get; set; }
}

public sealed class WidgetLayoutProfile
{
    public string Name { get; set; } = "Custom";
    public Dictionary<string, WidgetInstanceConfig> Widgets { get; set; } = new();
}

public sealed class ClockWidgetSettings
{
    public bool Use24HourFormat { get; set; } = false;
    public bool ShowSeconds { get; set; } = false;
    public string FontFamily { get; set; } = "Segoe UI Variable Display";
    public double TimeFontSize { get; set; } = 54;
    public ClockAlignment Alignment { get; set; } = ClockAlignment.Left;
}

public sealed class SystemMonitorWidgetSettings
{
    public bool CompactMode { get; set; } = false;
    public bool ShowNetworkSpeed { get; set; } = true;
    public bool ShowBattery { get; set; } = true;
}

public sealed class QuickLaunchItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public string TargetPath { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
    public string? IconPath { get; set; }
    public string Glyph { get; set; } = "\uE756";
    public int Order { get; set; }
}

public sealed class AppSettings
{
    // General & Startup
    public bool LaunchOnStartup { get; set; } = false;
    public bool StartMinimized { get; set; } = false;
    public bool RunInBackgroundOnClose { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;
    public string GlobalHotkey { get; set; } = "Ctrl+Alt+W";
    public bool WidgetsGloballyVisible { get; set; } = true;

    // Appearance
    public ThemeMode ThemeMode { get; set; } = ThemeMode.Dark;
    public AccentMode AccentMode { get; set; } = AccentMode.WallpaperAuto;
    public string FixedAccentHex { get; set; } = "#38BDF8";
    public string CustomAccentHex { get; set; } = "#A855F7";
    public string ActiveExtractedAccentHex { get; set; } = "#38BDF8";
    public double WidgetOpacity { get; set; } = 0.84;
    public double WidgetScale { get; set; } = 1.0;
    public bool EnableAnimations { get; set; } = true;
    public bool GlassBlurEnabled { get; set; } = true;

    // Performance & Battery
    public bool BatterySaverEnabled { get; set; } = false;
    public bool AutoBatterySaverOnBattery { get; set; } = true;
    public bool PauseUpdatesWhenHidden { get; set; } = true;
    public int MonitorIntervalSeconds { get; set; } = 2;
    public bool SnapToGrid { get; set; } = true;
    public int GridSize { get; set; } = 16;

    // Wallpapers
    public bool AutoUpdateDaily { get; set; } = true;
    public string RefreshTime { get; set; } = "07:00";
    public DateTime? LastWallpaperUpdateLocal { get; set; }
    public bool EnableBingSource { get; set; } = true;
    public bool EnableSpotlightSource { get; set; } = true;
    public bool EnableCuratedOnlineSource { get; set; } = true;
    public List<string> LocalWallpaperFolders { get; set; } = new();
    public List<WallpaperCategory> PreferredCategories { get; set; } = new()
    {
        WallpaperCategory.Nature,
        WallpaperCategory.Mountains,
        WallpaperCategory.Space,
        WallpaperCategory.Minimal,
        WallpaperCategory.Technology
    };
    public WallpaperFitMode WallpaperFitMode { get; set; } = WallpaperFitMode.Fill;
    public string? CurrentWallpaperId { get; set; }

    // Widgets & Layouts
    public string ActiveLayoutName { get; set; } = "Developer";
    public Dictionary<string, WidgetInstanceConfig> Widgets { get; set; } = CreateDefaultWidgets();
    public List<WidgetLayoutProfile> SavedLayouts { get; set; } = new();
    public ClockWidgetSettings Clock { get; set; } = new();
    public SystemMonitorWidgetSettings SystemMonitor { get; set; } = new();

    // Quick Launch
    public List<QuickLaunchItem> Shortcuts { get; set; } = CreateDefaultShortcuts();

    public static Dictionary<string, WidgetInstanceConfig> CreateDefaultWidgets() => new()
    {
        ["clock"] = new WidgetInstanceConfig
        {
            Id = "clock",
            Title = "Digital Clock",
            IsVisible = true,
            Left = 48,
            Top = 48,
            Width = 360,
            Height = 148
        },
        ["sysmon"] = new WidgetInstanceConfig
        {
            Id = "sysmon",
            Title = "System Monitor",
            IsVisible = true,
            Left = 48,
            Top = 212,
            Width = 360,
            Height = 236
        },
        ["quicklaunch"] = new WidgetInstanceConfig
        {
            Id = "quicklaunch",
            Title = "Quick Launch",
            IsVisible = true,
            Left = 48,
            Top = 464,
            Width = 360,
            Height = 104
        },
        ["inspiration"] = new WidgetInstanceConfig
        {
            Id = "inspiration",
            Title = "Daily Inspiration",
            IsVisible = true,
            Left = 48,
            Top = 584,
            Width = 360,
            Height = 136
        }
    };

    public static List<QuickLaunchItem> CreateDefaultShortcuts()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var vsCodePath = Path.Combine(localAppData, "Programs", "Microsoft VS Code", "Code.exe");
        var chromePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google", "Chrome", "Application", "chrome.exe");

        return new List<QuickLaunchItem>
        {
            new() { Title = "VS Code", TargetPath = File.Exists(vsCodePath) ? vsCodePath : "code", Glyph = "\uE943", Order = 0 },
            new() { Title = "Terminal", TargetPath = "wt.exe", Glyph = "\uE756", Order = 1 },
            new() { Title = "Chrome", TargetPath = File.Exists(chromePath) ? chromePath : "https://www.google.com", Glyph = "\uE774", Order = 2 },
            new() { Title = "Explorer", TargetPath = "explorer.exe", Glyph = "\uEC50", Order = 3 },
            new() { Title = "Settings", TargetPath = "ms-settings:", Glyph = "\uE713", Order = 4 }
        };
    }
}
