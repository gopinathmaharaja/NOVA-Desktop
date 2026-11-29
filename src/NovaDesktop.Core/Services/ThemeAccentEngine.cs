using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using NovaDesktop.Core.Models;

namespace NovaDesktop.Core.Services;

public sealed class ThemeAccentEngine
{
    public string ExtractDominantAccentHex(string imagePath, string fallbackHex = "#38BDF8")
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            return fallbackHex;

        try
        {
            using var stream = File.OpenRead(imagePath);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
            if (decoder.Frames.Count == 0)
                return fallbackHex;

            var frame = decoder.Frames[0];
            const int targetSize = 48;
            var scaleX = targetSize / (double)Math.Max(1, frame.PixelWidth);
            var scaleY = targetSize / (double)Math.Max(1, frame.PixelHeight);
            var scaled = new TransformedBitmap(frame, new ScaleTransform(scaleX, scaleY));
            var converted = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);

            var width = converted.PixelWidth;
            var height = converted.PixelHeight;
            var stride = width * 4;
            var pixels = new byte[height * stride];
            converted.CopyPixels(pixels, stride, 0);

            return ExtractAccentFromBgra32(pixels, fallbackHex);
        }
        catch
        {
            return fallbackHex;
        }
    }

    public static string ExtractAccentFromBgra32(ReadOnlySpan<byte> bgraPixels, string fallbackHex = "#38BDF8")
    {
        if (bgraPixels.Length < 4)
            return fallbackHex;

        const int bucketCount = 18; // 20-degree hue buckets
        var bucketScores = new double[bucketCount];
        var bucketR = new double[bucketCount];
        var bucketG = new double[bucketCount];
        var bucketB = new double[bucketCount];

        for (var i = 0; i + 3 < bgraPixels.Length; i += 4)
        {
            var b = bgraPixels[i];
            var g = bgraPixels[i + 1];
            var r = bgraPixels[i + 2];
            var a = bgraPixels[i + 3];
            if (a < 128) continue;

            RgbToHsl(r, g, b, out var h, out var s, out var l);
            if (s < 0.22 || l < 0.14 || l > 0.86)
                continue;

            var weight = s * (1.0 - Math.Abs(l - 0.54));
            var bucket = Math.Clamp((int)(h / 20.0), 0, bucketCount - 1);
            bucketScores[bucket] += weight;
            bucketR[bucket] += r * weight;
            bucketG[bucket] += g * weight;
            bucketB[bucket] += b * weight;
        }

        var bestBucket = -1;
        var bestScore = 0.0;
        for (var i = 0; i < bucketCount; i++)
        {
            if (bucketScores[i] > bestScore)
            {
                bestScore = bucketScores[i];
                bestBucket = i;
            }
        }

        if (bestBucket < 0 || bestScore <= 0.001)
            return fallbackHex;

        var avgR = (byte)Math.Clamp(bucketR[bestBucket] / bestScore, 0, 255);
        var avgG = (byte)Math.Clamp(bucketG[bestBucket] / bestScore, 0, 255);
        var avgB = (byte)Math.Clamp(bucketB[bestBucket] / bestScore, 0, 255);

        // Normalize lightness so accent stays vivid and readable on dark/light surfaces
        RgbToHsl(avgR, avgG, avgB, out var bestH, out var bestS, out var bestL);
        var tunedS = Math.Clamp(bestS, 0.55, 0.92);
        var tunedL = Math.Clamp(bestL, 0.48, 0.66);
        HslToRgb(bestH, tunedS, tunedL, out var outR, out var outG, out var outB);

        return $"#{outR:X2}{outG:X2}{outB:X2}";
    }

    public ThemePalette BuildPalette(AppSettings settings)
    {
        var isDark = settings.ThemeMode switch
        {
            ThemeMode.Dark => true,
            ThemeMode.Light => false,
            ThemeMode.Auto => !IsWindowsLightThemeActive(),
            _ => true
        };

        var accentHex = settings.AccentMode switch
        {
            AccentMode.WallpaperAuto => NormalizeHex(settings.ActiveExtractedAccentHex, "#38BDF8"),
            AccentMode.WindowsSystem => GetWindowsSystemAccentHex("#38BDF8"),
            AccentMode.Fixed => NormalizeHex(settings.FixedAccentHex, "#38BDF8"),
            AccentMode.Custom => NormalizeHex(settings.CustomAccentHex, "#A855F7"),
            _ => "#38BDF8"
        };

        var (r, g, b) = ParseHex(accentHex);
        var accentForeground = GetReadableForegroundHex(r, g, b);

        return new ThemePalette
        {
            IsDark = isDark,
            AccentHex = accentHex,
            AccentSoftHex = $"#2B{r:X2}{g:X2}{b:X2}",
            AccentBorderHex = $"#77{r:X2}{g:X2}{b:X2}",
            AccentForegroundHex = accentForeground,
            SurfaceHex = isDark ? "#D40D1320" : "#E8F8FAFC",
            SurfaceElevatedHex = isDark ? "#E6141D2F" : "#F5FFFFFF",
            SurfaceBorderHex = isDark ? "#2EFFFFFF" : "#260F172A",
            TextPrimaryHex = isDark ? "#F8FAFC" : "#0F172A",
            TextSecondaryHex = isDark ? "#94A3B8" : "#475569",
            WindowBackgroundHex = isDark ? "#080D18" : "#EEF2F7"
        };
    }

    public static bool IsWindowsLightThemeActive()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int value)
                return value != 0;
        }
        catch
        {
            // Default to dark if inaccessible.
        }
        return false;
    }

    public static string GetWindowsSystemAccentHex(string fallback = "#38BDF8")
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            if (key?.GetValue("AccentColor") is int abgr)
            {
                var r = (byte)(abgr & 0xFF);
                var g = (byte)((abgr >> 8) & 0xFF);
                var b = (byte)((abgr >> 16) & 0xFF);
                return $"#{r:X2}{g:X2}{b:X2}";
            }
        }
        catch
        {
            // Ignore registry errors.
        }
        return fallback;
    }

    public static string GetReadableForegroundHex(byte r, byte g, byte b)
    {
        var luminance = GetRelativeLuminance(r, g, b);
        return luminance > 0.36 ? "#09101C" : "#F8FAFC";
    }

    public static double GetRelativeLuminance(byte r, byte g, byte b)
    {
        static double Linearize(byte c)
        {
            var s = c / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Linearize(r) + 0.7152 * Linearize(g) + 0.0722 * Linearize(b);
    }

    public static string NormalizeHex(string? hex, string fallback)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return fallback;

        var trimmed = hex.Trim();
        if (!trimmed.StartsWith('#'))
            trimmed = "#" + trimmed;

        if (trimmed.Length == 7 && int.TryParse(trimmed[1..], System.Globalization.NumberStyles.HexNumber, null, out _))
            return trimmed.ToUpperInvariant();

        return fallback;
    }

    public static (byte R, byte G, byte B) ParseHex(string hex)
    {
        var clean = NormalizeHex(hex, "#38BDF8");
        var r = Convert.ToByte(clean.Substring(1, 2), 16);
        var g = Convert.ToByte(clean.Substring(3, 2), 16);
        var b = Convert.ToByte(clean.Substring(5, 2), 16);
        return (r, g, b);
    }

    private static void RgbToHsl(byte rByte, byte gByte, byte bByte, out double h, out double s, out double l)
    {
        var r = rByte / 255.0;
        var g = gByte / 255.0;
        var b = bByte / 255.0;

        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        l = (max + min) / 2.0;

        if (Math.Abs(max - min) < 1e-6)
        {
            h = 0;
            s = 0;
            return;
        }

        var d = max - min;
        s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);

        if (Math.Abs(max - r) < 1e-6)
            h = (g - b) / d + (g < b ? 6 : 0);
        else if (Math.Abs(max - g) < 1e-6)
            h = (b - r) / d + 2;
        else
            h = (r - g) / d + 4;

        h *= 60.0;
    }

    private static void HslToRgb(double h, double s, double l, out byte r, out byte g, out byte b)
    {
        if (s <= 0)
        {
            r = g = b = (byte)Math.Round(l * 255);
            return;
        }

        static double HueToRgb(double p, double q, double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            if (t < 1.0 / 6.0) return p + (q - p) * 6.0 * t;
            if (t < 1.0 / 2.0) return q;
            if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6.0;
            return p;
        }

        var q = l < 0.5 ? l * (1 + s) : l + s - l * s;
        var p = 2 * l - q;
        var hk = h / 360.0;

        r = (byte)Math.Round(HueToRgb(p, q, hk + 1.0 / 3.0) * 255);
        g = (byte)Math.Round(HueToRgb(p, q, hk) * 255);
        b = (byte)Math.Round(HueToRgb(p, q, hk - 1.0 / 3.0) * 255);
    }
}
