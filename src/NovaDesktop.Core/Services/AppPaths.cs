namespace NovaDesktop.Core.Services;

public sealed class AppPaths
{
    public string BaseDirectory { get; }
    public string SettingsFilePath => Path.Combine(BaseDirectory, "settings.json");
    public string WallpaperDirectory => Path.Combine(BaseDirectory, "Wallpapers");
    public string WallpaperHistoryPath => Path.Combine(BaseDirectory, "wallpapers.json");
    public string LogsDirectory => Path.Combine(BaseDirectory, "Logs");

    public AppPaths(string? customBaseDirectory = null)
    {
        BaseDirectory = string.IsNullOrWhiteSpace(customBaseDirectory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NovaDesktop")
            : customBaseDirectory;

        Directory.CreateDirectory(BaseDirectory);
        Directory.CreateDirectory(WallpaperDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }
}
