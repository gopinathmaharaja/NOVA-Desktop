using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using NovaDesktop.Core.Models;

namespace NovaDesktop.Core.Services;

public sealed class WallpaperService : IDisposable
{
    private static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".webp" };

    private readonly AppPaths _paths;
    private readonly SettingsService _settings;
    private readonly ThemeAccentEngine _accentEngine;
    private readonly HttpClient _http;
    private readonly object _sync = new();

    private List<WallpaperItem> _history = new();
    private CancellationTokenSource? _schedulerCts;

    public event EventHandler<WallpaperItem>? WallpaperChanged;
    public event EventHandler? HistoryUpdated;

    public WallpaperService(AppPaths paths, SettingsService settings, ThemeAccentEngine accentEngine, HttpClient? httpClient = null)
    {
        _paths = paths;
        _settings = settings;
        _accentEngine = accentEngine;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("NovaDesktop/1.0");
        LoadHistory();
    }

    public IReadOnlyList<WallpaperItem> GetHistory()
    {
        lock (_sync)
            return _history.OrderByDescending(w => w.AddedAt).ToList();
    }

    public WallpaperItem? GetCurrentWallpaper()
    {
        lock (_sync)
        {
            var id = _settings.Current.CurrentWallpaperId;
            return _history.FirstOrDefault(w => w.Id == id) ?? _history.OrderByDescending(w => w.AddedAt).FirstOrDefault();
        }
    }

    public void StartScheduler()
    {
        if (_schedulerCts is not null) return;
        _schedulerCts = new CancellationTokenSource();
        _ = Task.Run(() => SchedulerLoopAsync(_schedulerCts.Token));
    }

    public DateTime GetNextScheduledUpdateLocal()
    {
        var targetTime = ParseRefreshTime(_settings.Current.RefreshTime);
        var todayTarget = DateTime.Today.Add(targetTime);
        if (_settings.Current.LastWallpaperUpdateLocal?.Date == DateTime.Today || DateTime.Now >= todayTarget)
        {
            if (_settings.Current.LastWallpaperUpdateLocal?.Date == DateTime.Today)
                return todayTarget.AddDays(1);
        }
        return DateTime.Now < todayTarget ? todayTarget : DateTime.Now.AddMinutes(1);
    }

    public async Task<WallpaperItem?> RefreshDailyWallpaperAsync(bool forceDownload = false, CancellationToken ct = default)
    {
        if (!forceDownload && _settings.Current.BatterySaverEnabled)
            return GetCurrentWallpaper();

        WallpaperItem? next = null;

        if (_settings.Current.EnableBingSource)
            next = await TryFetchBingWallpaperAsync(ct);

        if (next is null && _settings.Current.EnableSpotlightSource)
            next = TryImportWindowsSpotlight();

        if (next is null && _settings.Current.LocalWallpaperFolders.Count > 0)
            next = TryPickLocalFolderWallpaper();

        if (next is null && _settings.Current.EnableCuratedOnlineSource)
            next = await TryFetchCuratedOnlineAsync(ct);

        if (next is null)
            next = CreateBuiltInFallbackWallpaper();

        if (next is not null)
        {
            ApplyWallpaper(next);
            _settings.Update(s => s.LastWallpaperUpdateLocal = DateTime.Now);
        }

        return next;
    }

    public bool ApplyWallpaper(WallpaperItem item)
    {
        if (string.IsNullOrWhiteSpace(item.LocalPath) || !File.Exists(item.LocalPath))
            return false;

        var accent = _accentEngine.ExtractDominantAccentHex(item.LocalPath, _settings.Current.ActiveExtractedAccentHex);
        item.DominantAccentHex = accent;

        SetNativeDesktopWallpaper(item.LocalPath, _settings.Current.WallpaperFitMode);

        lock (_sync)
        {
            var existing = _history.FirstOrDefault(w => w.Id == item.Id || (!string.IsNullOrEmpty(item.ContentHash) && w.ContentHash == item.ContentHash));
            if (existing is null)
            {
                _history.Add(item);
            }
            else
            {
                existing.DominantAccentHex = accent;
                item = existing;
            }
            SaveHistory();
        }

        _settings.Update(s =>
        {
            s.CurrentWallpaperId = item.Id;
            s.ActiveExtractedAccentHex = accent;
        });

        WallpaperChanged?.Invoke(this, item);
        HistoryUpdated?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public WallpaperItem? NavigateHistory(int offset)
    {
        List<WallpaperItem> ordered;
        int currentIndex;
        lock (_sync)
        {
            ordered = _history.Where(w => File.Exists(w.LocalPath)).OrderByDescending(w => w.AddedAt).ToList();
            if (ordered.Count == 0) return null;
            var currentId = _settings.Current.CurrentWallpaperId;
            currentIndex = ordered.FindIndex(w => w.Id == currentId);
            if (currentIndex < 0) currentIndex = 0;
        }

        var nextIndex = (currentIndex + offset + ordered.Count) % ordered.Count;
        var target = ordered[nextIndex];
        ApplyWallpaper(target);
        return target;
    }

    public void ToggleFavorite(string wallpaperId)
    {
        lock (_sync)
        {
            var item = _history.FirstOrDefault(w => w.Id == wallpaperId);
            if (item is null) return;
            item.IsFavorite = !item.IsFavorite;
            SaveHistory();
        }
        HistoryUpdated?.Invoke(this, EventArgs.Empty);
    }

    public int ScanLocalFolders()
    {
        var added = 0;
        foreach (var folder in _settings.Current.LocalWallpaperFolders.Where(Directory.Exists))
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*.*", SearchOption.TopDirectoryOnly)
                         .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                         .Take(40))
            {
                var hash = ComputeFileHash(file);
                lock (_sync)
                {
                    if (_history.Any(h => h.ContentHash == hash || string.Equals(h.LocalPath, file, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    _history.Add(new WallpaperItem
                    {
                        Title = Path.GetFileNameWithoutExtension(file),
                        Category = WallpaperCategory.Minimal,
                        Source = WallpaperSource.LocalFolder,
                        LocalPath = file,
                        ContentHash = hash,
                        DominantAccentHex = _accentEngine.ExtractDominantAccentHex(file)
                    });
                    added++;
                }
            }
        }

        if (added > 0)
        {
            lock (_sync) SaveHistory();
            HistoryUpdated?.Invoke(this, EventArgs.Empty);
        }

        return added;
    }

    public static bool IsValidHttpsUrl(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
               && uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase);
    }

    private async Task SchedulerLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (_settings.Current.AutoUpdateDaily && !_settings.Current.BatterySaverEnabled)
                {
                    var refreshAt = ParseRefreshTime(_settings.Current.RefreshTime);
                    var now = DateTime.Now;
                    var lastDate = _settings.Current.LastWallpaperUpdateLocal?.Date;

                    if (now.TimeOfDay >= refreshAt && lastDate != now.Date)
                    {
                        await RefreshDailyWallpaperAsync(forceDownload: false, ct);
                    }
                }

                await Task.Delay(TimeSpan.FromSeconds(60), ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                await Task.Delay(TimeSpan.FromMinutes(2), ct);
            }
        }
    }

    private async Task<WallpaperItem?> TryFetchBingWallpaperAsync(CancellationToken ct)
    {
        try
        {
            const string apiUrl = "https://www.bing.com/HPImageArchive.aspx?format=js&idx=0&n=8&mkt=en-US";
            var json = await _http.GetStringAsync(apiUrl, ct);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("images", out var images))
                return null;

            foreach (var img in images.EnumerateArray())
            {
                var urlPath = img.TryGetProperty("urlbase", out var ub) ? ub.GetString() : null;
                if (string.IsNullOrWhiteSpace(urlPath)) continue;

                var fullUrl = $"https://www.bing.com{urlPath}_UHD.jpg";
                if (!IsValidHttpsUrl(fullUrl)) continue;

                lock (_sync)
                {
                    if (_history.Any(h => h.RemoteUrl == fullUrl && File.Exists(h.LocalPath)))
                        continue;
                }

                var title = img.TryGetProperty("title", out var t) ? t.GetString() ?? "Bing Daily" : "Bing Daily";
                var copyright = img.TryGetProperty("copyright", out var c) ? c.GetString() ?? string.Empty : string.Empty;
                var fileName = $"bing_{DateTime.Now:yyyyMMdd}_{Math.Abs(fullUrl.GetHashCode()):X}.jpg";
                var localPath = Path.Combine(_paths.WallpaperDirectory, fileName);

                var bytes = await _http.GetByteArrayAsync(fullUrl, ct);
                await File.WriteAllBytesAsync(localPath, bytes, ct);

                var hash = ComputeBytesHash(bytes);
                lock (_sync)
                {
                    var dup = _history.FirstOrDefault(h => h.ContentHash == hash && File.Exists(h.LocalPath));
                    if (dup is not null)
                    {
                        File.Delete(localPath);
                        return dup;
                    }
                }

                return new WallpaperItem
                {
                    Title = title,
                    Copyright = copyright,
                    Category = WallpaperCategory.Nature,
                    Source = WallpaperSource.BingDaily,
                    RemoteUrl = fullUrl,
                    LocalPath = localPath,
                    ContentHash = hash
                };
            }
        }
        catch
        {
            // Offline or Bing unreachable; fall through to next source.
        }
        return null;
    }

    private WallpaperItem? TryImportWindowsSpotlight()
    {
        try
        {
            var assetsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Packages",
                "Microsoft.Windows.ContentDeliveryManager_cw5n1h2txyewy",
                "LocalState",
                "Assets");

            if (!Directory.Exists(assetsDir))
                return null;

            foreach (var file in Directory.EnumerateFiles(assetsDir).OrderByDescending(File.GetLastWriteTime))
            {
                var info = new FileInfo(file);
                if (info.Length < 150_000) continue;

                var (w, h) = ReadImageDimensions(file);
                if (w < 1920 || w <= h) continue; // Landscape HD+ only

                var hash = ComputeFileHash(file);
                lock (_sync)
                {
                    if (_history.Any(x => x.ContentHash == hash && File.Exists(x.LocalPath)))
                        continue;
                }

                var dest = Path.Combine(_paths.WallpaperDirectory, $"spotlight_{hash[..10]}.jpg");
                File.Copy(file, dest, overwrite: true);

                return new WallpaperItem
                {
                    Title = "Windows Spotlight",
                    Category = WallpaperCategory.Nature,
                    Source = WallpaperSource.WindowsSpotlight,
                    LocalPath = dest,
                    ContentHash = hash,
                    Width = w,
                    Height = h
                };
            }
        }
        catch
        {
            // Spotlight folder inaccessible or empty.
        }
        return null;
    }

    private WallpaperItem? TryPickLocalFolderWallpaper()
    {
        ScanLocalFolders();
        lock (_sync)
        {
            var locals = _history.Where(w => w.Source == WallpaperSource.LocalFolder && File.Exists(w.LocalPath)).ToList();
            if (locals.Count == 0) return null;
            var currentId = _settings.Current.CurrentWallpaperId;
            return locals.FirstOrDefault(w => w.Id != currentId) ?? locals[0];
        }
    }

    private async Task<WallpaperItem?> TryFetchCuratedOnlineAsync(CancellationToken ct)
    {
        var curated = new (WallpaperCategory Category, string Title, string Url)[]
        {
            (WallpaperCategory.Space, "Deep Nebula", "https://images.unsplash.com/photo-1462331940025-496dfbfc7564?w=2560&q=85"),
            (WallpaperCategory.Mountains, "Alpine Twilight", "https://images.unsplash.com/photo-1506905925346-21bda4d32df4?w=2560&q=85"),
            (WallpaperCategory.Cyberpunk, "Neon Rain District", "https://images.unsplash.com/photo-1519608487953-e999c86e7455?w=2560&q=85"),
            (WallpaperCategory.Architecture, "Glass Monolith", "https://images.unsplash.com/photo-1486406146926-c627a92ad1ab?w=2560&q=85"),
            (WallpaperCategory.Abstract, "Dark Wave Mesh", "https://images.unsplash.com/photo-1618005182384-a83a8bd57fbe?w=2560&q=85"),
            (WallpaperCategory.Minimal, "Obsidian Horizon", "https://images.unsplash.com/photo-1507525428034-b723cf961d3e?w=2560&q=85"),
            (WallpaperCategory.Technology, "Silicon Circuitry", "https://images.unsplash.com/photo-1518770660439-4636190af475?w=2560&q=85")
        };

        var preferred = _settings.Current.PreferredCategories;
        var candidates = curated
            .Where(c => preferred.Count == 0 || preferred.Contains(WallpaperCategory.All) || preferred.Contains(c.Category))
            .ToList();

        foreach (var item in candidates)
        {
            if (!IsValidHttpsUrl(item.Url)) continue;
            lock (_sync)
            {
                if (_history.Any(h => h.RemoteUrl == item.Url && File.Exists(h.LocalPath)))
                    continue;
            }

            try
            {
                var bytes = await _http.GetByteArrayAsync(item.Url, ct);
                var hash = ComputeBytesHash(bytes);
                var localPath = Path.Combine(_paths.WallpaperDirectory, $"curated_{hash[..10]}.jpg");
                await File.WriteAllBytesAsync(localPath, bytes, ct);

                return new WallpaperItem
                {
                    Title = item.Title,
                    Category = item.Category,
                    Source = WallpaperSource.CuratedOnline,
                    RemoteUrl = item.Url,
                    LocalPath = localPath,
                    ContentHash = hash
                };
            }
            catch
            {
                // Try next curated item.
            }
        }
        return null;
    }

    private WallpaperItem? CreateBuiltInFallbackWallpaper()
    {
        try
        {
            var localPath = Path.Combine(_paths.WallpaperDirectory, "nova_default_dark.png");
            if (!File.Exists(localPath))
            {
                var width = 1920;
                var height = 1080;
                var visual = new DrawingVisual();
                using (var dc = visual.RenderOpen())
                {
                    var bg = new LinearGradientBrush(
                        Color.FromRgb(8, 13, 24),
                        Color.FromRgb(18, 32, 58),
                        new Point(0, 0),
                        new Point(1, 1));
                    dc.DrawRectangle(bg, null, new Rect(0, 0, width, height));

                    var glow1 = new RadialGradientBrush(Color.FromArgb(90, 56, 189, 248), Colors.Transparent);
                    dc.DrawEllipse(glow1, null, new Point(width * 0.72, height * 0.32), 540, 540);

                    var glow2 = new RadialGradientBrush(Color.FromArgb(70, 168, 85, 247), Colors.Transparent);
                    dc.DrawEllipse(glow2, null, new Point(width * 0.28, height * 0.68), 480, 480);
                }

                var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                rtb.Render(visual);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(rtb));
                using var fs = File.Create(localPath);
                encoder.Save(fs);
            }

            return new WallpaperItem
            {
                Title = "NOVA Obsidian Glow",
                Category = WallpaperCategory.Minimal,
                Source = WallpaperSource.LocalFolder,
                LocalPath = localPath,
                ContentHash = ComputeFileHash(localPath),
                Width = 1920,
                Height = 1080
            };
        }
        catch
        {
            return null;
        }
    }

    private static void SetNativeDesktopWallpaper(string localPath, WallpaperFitMode fitMode)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", writable: true);
            if (key is not null)
            {
                var (style, tile) = fitMode switch
                {
                    WallpaperFitMode.Fill => ("10", "0"),
                    WallpaperFitMode.Fit => ("6", "0"),
                    WallpaperFitMode.Stretch => ("2", "0"),
                    WallpaperFitMode.Tile => ("0", "1"),
                    WallpaperFitMode.Center => ("0", "0"),
                    WallpaperFitMode.Span => ("22", "0"),
                    _ => ("10", "0")
                };
                key.SetValue("WallpaperStyle", style);
                key.SetValue("TileWallpaper", tile);
            }
        }
        catch
        {
            // Continue with SystemParametersInfo.
        }

        const uint SPI_SETDESKWALLPAPER = 0x0014;
        const uint SPIF_UPDATEINIFILE = 0x01;
        const uint SPIF_SENDCHANGE = 0x02;
        SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, localPath, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
    }

    private void LoadHistory()
    {
        try
        {
            if (File.Exists(_paths.WallpaperHistoryPath))
            {
                var json = File.ReadAllText(_paths.WallpaperHistoryPath);
                var items = JsonSerializer.Deserialize<List<WallpaperItem>>(json);
                if (items is not null)
                    _history = items;
            }
        }
        catch
        {
            _history = new List<WallpaperItem>();
        }
    }

    private void SaveHistory()
    {
        var json = JsonSerializer.Serialize(_history, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_paths.WallpaperHistoryPath, json);
    }

    private static TimeSpan ParseRefreshTime(string value)
    {
        return TimeSpan.TryParse(value, out var ts) ? ts : new TimeSpan(7, 0, 0);
    }

    private static (int Width, int Height) ReadImageDimensions(string path)
    {
        try
        {
            using var fs = File.OpenRead(path);
            var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            if (decoder.Frames.Count > 0)
                return (decoder.Frames[0].PixelWidth, decoder.Frames[0].PixelHeight);
        }
        catch
        {
            // Ignore non-image files.
        }
        return (0, 0);
    }

    private static string ComputeFileHash(string path)
    {
        using var fs = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(fs));
    }

    private static string ComputeBytesHash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    public void Dispose()
    {
        _schedulerCts?.Cancel();
        _schedulerCts?.Dispose();
        _http.Dispose();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, string pvParam, uint fWinIni);
}
