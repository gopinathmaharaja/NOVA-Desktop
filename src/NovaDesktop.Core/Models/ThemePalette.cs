namespace NovaDesktop.Core.Models;

public sealed class ThemePalette
{
    public bool IsDark { get; set; } = true;
    public string AccentHex { get; set; } = "#38BDF8";
    public string AccentSoftHex { get; set; } = "#2638BDF8";
    public string AccentBorderHex { get; set; } = "#6638BDF8";
    public string AccentForegroundHex { get; set; } = "#081018";
    public string SurfaceHex { get; set; } = "#D60E1420";
    public string SurfaceElevatedHex { get; set; } = "#E6141C2C";
    public string SurfaceBorderHex { get; set; } = "#2EFFFFFF";
    public string TextPrimaryHex { get; set; } = "#F8FAFC";
    public string TextSecondaryHex { get; set; } = "#94A3B8";
    public string WindowBackgroundHex { get; set; } = "#0B101B";
}
