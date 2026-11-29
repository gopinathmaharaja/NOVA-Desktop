using System.Windows.Input;
using System.Windows.Media;
using NovaDesktop.App.Native;
using NovaDesktop.Core.Models;
using NovaDesktop.Core.Services;

namespace NovaDesktop.App.Widgets;

public class WidgetWindowBase : Window
{
    private readonly SettingsService _settings;
    private readonly string _widgetId;
    private bool _isDragging;

    protected WidgetWindowBase(SettingsService settings, string widgetId)
    {
        _settings = settings;
        _widgetId = widgetId;

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        Topmost = false;

        SourceInitialized += (_, _) => ApplyWindowBehavior();
        MouseLeftButtonDown += OnWidgetMouseLeftButtonDown;
    }

    public virtual void ApplyConfig(AppSettings appSettings)
    {
        if (!appSettings.Widgets.TryGetValue(_widgetId, out var cfg))
            return;

        if (!_isDragging)
        {
            Left = cfg.Left;
            Top = cfg.Top;
        }

        Width = cfg.Width;
        Height = cfg.Height;

        var opacity = cfg.CustomOpacity ?? appSettings.WidgetOpacity;
        Opacity = Math.Clamp(opacity, 0.25, 1.0);

        var scale = cfg.CustomScale ?? appSettings.WidgetScale;
        if (Content is FrameworkElement root)
        {
            root.LayoutTransform = Math.Abs(scale - 1.0) < 0.01
                ? Transform.Identity
                : new ScaleTransform(scale, scale);
        }

        ApplyWindowBehavior();
    }

    private void ApplyWindowBehavior()
    {
        if (_settings.Current.Widgets.TryGetValue(_widgetId, out var cfg))
        {
            DesktopWidgetInterop.ConfigureWidgetWindow(this, cfg.ClickThrough, cfg.AlwaysOnDesktop);
        }
    }

    private void OnWidgetMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_settings.Current.Widgets.TryGetValue(_widgetId, out var cfg))
            return;

        if (cfg.IsLocked || cfg.ClickThrough || e.ButtonState != MouseButtonState.Pressed)
            return;

        // Allow buttons inside widgets (like Quick Launch or Next Tip) to handle clicks first.
        if (e.OriginalSource is DependencyObject dep && HasButtonAncestor(dep))
            return;

        _isDragging = true;
        try
        {
            DragMove();

            var newLeft = Left;
            var newTop = Top;
            if (_settings.Current.SnapToGrid && _settings.Current.GridSize > 1)
            {
                var g = _settings.Current.GridSize;
                newLeft = Math.Round(newLeft / g) * g;
                newTop = Math.Round(newTop / g) * g;
                Left = newLeft;
                Top = newTop;
            }

            _settings.Update(s =>
            {
                if (s.Widgets.TryGetValue(_widgetId, out var target))
                {
                    target.Left = newLeft;
                    target.Top = newTop;
                }
            });
        }
        finally
        {
            _isDragging = false;
            if (cfg.AlwaysOnDesktop)
                DesktopWidgetInterop.SendToDesktopBottom(this);
        }
    }

    private static bool HasButtonAncestor(DependencyObject obj)
    {
        while (obj is not null)
        {
            if (obj is System.Windows.Controls.Primitives.ButtonBase)
                return true;
            obj = VisualTreeHelper.GetParent(obj);
        }
        return false;
    }
}
