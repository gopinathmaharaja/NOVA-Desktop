using System.Drawing;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovaDesktop.Core.Models;
using NovaDesktop.Core.Services;
using Button = System.Windows.Controls.Button;

namespace NovaDesktop.App.Widgets;

public partial class QuickLaunchWidgetWindow : WidgetWindowBase
{
    private readonly QuickLaunchService _quickLaunch;

    public sealed class ShortcutViewItem
    {
        public required QuickLaunchItem Item { get; init; }
        public ImageSource? AppIcon { get; init; }
        public bool HasIcon => AppIcon is not null;
        public bool UseGlyph => AppIcon is null;
    }

    public QuickLaunchWidgetWindow(SettingsService settings, QuickLaunchService quickLaunch)
        : base(settings, "quicklaunch")
    {
        _quickLaunch = quickLaunch;
        Resources["BoolToVis"] = new System.Windows.Controls.BooleanToVisibilityConverter();
        InitializeComponent();
        RefreshShortcuts();
    }

    public override void ApplyConfig(AppSettings appSettings)
    {
        base.ApplyConfig(appSettings);
        RefreshShortcuts();
    }

    public void RefreshShortcuts()
    {
        var items = _quickLaunch.GetShortcuts().Take(6).Select(item => new ShortcutViewItem
        {
            Item = item,
            AppIcon = TryLoadIcon(item)
        }).ToList();

        ShortcutsItems.ItemsSource = items;
    }

    private void OnShortcutClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: QuickLaunchItem item })
        {
            _quickLaunch.Launch(item, out _);
        }
    }

    private static ImageSource? TryLoadIcon(QuickLaunchItem item)
    {
        try
        {
            var path = !string.IsNullOrWhiteSpace(item.IconPath) ? item.IconPath : item.TargetPath;
            if (string.IsNullOrWhiteSpace(path)) return null;
            path = Environment.ExpandEnvironmentVariables(path);
            if (!File.Exists(path)) return null;

            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon is null) return null;

            var src = Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        catch
        {
            return null;
        }
    }
}
