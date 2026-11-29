namespace NovaDesktop.Core.Models;

public enum WallpaperCategory
{
    All,
    Nature,
    Mountains,
    Space,
    Abstract,
    Architecture,
    Cyberpunk,
    Minimal,
    Technology
}

public enum WallpaperSource
{
    BingDaily,
    WindowsSpotlight,
    LocalFolder,
    CuratedOnline
}

public enum WallpaperFitMode
{
    Fill,
    Fit,
    Stretch,
    Tile,
    Center,
    Span
}

public sealed class WallpaperItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public string Copyright { get; set; } = string.Empty;
    public WallpaperCategory Category { get; set; } = WallpaperCategory.Minimal;
    public WallpaperSource Source { get; set; } = WallpaperSource.BingDaily;
    public string? RemoteUrl { get; set; }
    public string LocalPath { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public DateTime AddedAt { get; set; } = DateTime.Now;
    public bool IsFavorite { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string DominantAccentHex { get; set; } = "#38BDF8";
}
