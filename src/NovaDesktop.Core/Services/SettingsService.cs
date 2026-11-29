using System.Text.Json;
using System.Text.Json.Serialization;
using NovaDesktop.Core.Models;

namespace NovaDesktop.Core.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppPaths _paths;
    private readonly object _sync = new();

    public AppSettings Current { get; private set; }

    public event EventHandler<AppSettings>? SettingsChanged;

    public SettingsService(AppPaths paths)
    {
        _paths = paths;
        Current = LoadInternal();
    }

    public void Save()
    {
        lock (_sync)
        {
            var json = JsonSerializer.Serialize(Current, JsonOptions);
            var tempPath = _paths.SettingsFilePath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _paths.SettingsFilePath, overwrite: true);
        }

        SettingsChanged?.Invoke(this, Current);
    }

    public void Update(Action<AppSettings> mutator)
    {
        lock (_sync)
        {
            mutator(Current);
            var json = JsonSerializer.Serialize(Current, JsonOptions);
            var tempPath = _paths.SettingsFilePath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _paths.SettingsFilePath, overwrite: true);
        }

        SettingsChanged?.Invoke(this, Current);
    }

    public void ResetToDefaults()
    {
        lock (_sync)
        {
            Current = new AppSettings();
            var json = JsonSerializer.Serialize(Current, JsonOptions);
            File.WriteAllText(_paths.SettingsFilePath, json);
        }

        SettingsChanged?.Invoke(this, Current);
    }

    public void ExportTo(string destinationPath)
    {
        lock (_sync)
        {
            var json = JsonSerializer.Serialize(Current, JsonOptions);
            File.WriteAllText(destinationPath, json);
        }
    }

    public bool ImportFrom(string sourcePath)
    {
        if (!File.Exists(sourcePath))
            return false;

        try
        {
            var json = File.ReadAllText(sourcePath);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (loaded is null)
                return false;

            EnsureDefaults(loaded);
            lock (_sync)
            {
                Current = loaded;
                File.WriteAllText(_paths.SettingsFilePath, JsonSerializer.Serialize(Current, JsonOptions));
            }

            SettingsChanged?.Invoke(this, Current);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private AppSettings LoadInternal()
    {
        try
        {
            if (File.Exists(_paths.SettingsFilePath))
            {
                var json = File.ReadAllText(_paths.SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    EnsureDefaults(loaded);
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to defaults if settings file is corrupted.
        }

        var defaults = new AppSettings();
        File.WriteAllText(_paths.SettingsFilePath, JsonSerializer.Serialize(defaults, JsonOptions));
        return defaults;
    }

    private static void EnsureDefaults(AppSettings settings)
    {
        if (settings.Widgets is null || settings.Widgets.Count == 0)
            settings.Widgets = AppSettings.CreateDefaultWidgets();
        else
        {
            foreach (var kvp in AppSettings.CreateDefaultWidgets())
            {
                settings.Widgets.TryAdd(kvp.Key, kvp.Value);
            }
        }

        settings.Clock ??= new ClockWidgetSettings();
        settings.SystemMonitor ??= new SystemMonitorWidgetSettings();
        settings.Shortcuts ??= AppSettings.CreateDefaultShortcuts();
        settings.LocalWallpaperFolders ??= new List<string>();
        settings.PreferredCategories ??= new List<WallpaperCategory> { WallpaperCategory.Nature, WallpaperCategory.Space };
        settings.SavedLayouts ??= new List<WidgetLayoutProfile>();
        settings.WidgetOpacity = Math.Clamp(settings.WidgetOpacity, 0.25, 1.0);
        settings.WidgetScale = Math.Clamp(settings.WidgetScale, 0.75, 1.5);
        settings.MonitorIntervalSeconds = Math.Clamp(settings.MonitorIntervalSeconds, 1, 30);
    }
}
