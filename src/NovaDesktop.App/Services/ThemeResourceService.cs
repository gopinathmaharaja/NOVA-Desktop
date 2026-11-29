using System.Windows.Media;
using NovaDesktop.Core.Models;
using NovaDesktop.Core.Services;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace NovaDesktop.App.Services;

public sealed class ThemeResourceService
{
    private readonly ThemeAccentEngine _engine;

    public ThemePalette CurrentPalette { get; private set; } = new();

    public event EventHandler<ThemePalette>? ThemeApplied;

    public ThemeResourceService(ThemeAccentEngine engine)
    {
        _engine = engine;
    }

    public ThemePalette Apply(AppSettings settings)
    {
        var palette = _engine.BuildPalette(settings);
        CurrentPalette = palette;

        var res = Application.Current.Resources;
        SetBrush(res, "NovaBgBrush", palette.WindowBackgroundHex);
        SetBrush(res, "NovaSurfaceBrush", palette.SurfaceHex);
        SetBrush(res, "NovaElevatedBrush", palette.SurfaceElevatedHex);
        SetBrush(res, "NovaBorderBrush", palette.SurfaceBorderHex);
        SetBrush(res, "NovaTextPrimaryBrush", palette.TextPrimaryHex);
        SetBrush(res, "NovaTextSecondaryBrush", palette.TextSecondaryHex);
        SetBrush(res, "NovaAccentBrush", palette.AccentHex);
        SetBrush(res, "NovaAccentSoftBrush", palette.AccentSoftHex);
        SetBrush(res, "NovaAccentBorderBrush", palette.AccentBorderHex);
        SetBrush(res, "NovaAccentForegroundBrush", palette.AccentForegroundHex);

        ThemeApplied?.Invoke(this, palette);
        return palette;
    }

    private static void SetBrush(ResourceDictionary res, string key, string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        res[key] = brush;
    }
}
