using System.Windows.Threading;
using NovaDesktop.Core.Models;
using NovaDesktop.Core.Services;
using FontFamily = System.Windows.Media.FontFamily;
using HorizontalAlignment = System.Windows.HorizontalAlignment;

namespace NovaDesktop.App.Widgets;

public partial class ClockWidgetWindow : WidgetWindowBase
{
    private readonly SettingsService _settings;
    private readonly DispatcherTimer _timer;

    public ClockWidgetWindow(SettingsService settings) : base(settings, "clock")
    {
        _settings = settings;
        InitializeComponent();

        _timer = new DispatcherTimer(DispatcherPriority.Background);
        _timer.Tick += (_, _) => UpdateClock();

        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                UpdateClock();
                _timer.Start();
            }
            else
            {
                _timer.Stop();
            }
        };
    }

    public override void ApplyConfig(AppSettings appSettings)
    {
        base.ApplyConfig(appSettings);

        var clock = appSettings.Clock;
        TimeText.FontFamily = new FontFamily(clock.FontFamily);
        TimeText.FontSize = Math.Clamp(clock.TimeFontSize, 32, 72);

        var align = clock.Alignment switch
        {
            ClockAlignment.Center => HorizontalAlignment.Center,
            ClockAlignment.Right => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Left
        };
        HeaderRow.HorizontalAlignment = align;
        TimePanel.HorizontalAlignment = align;
        DateText.HorizontalAlignment = align;

        _timer.Interval = clock.ShowSeconds
            ? TimeSpan.FromSeconds(1)
            : TimeSpan.FromSeconds(5);

        UpdateClock();
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        var clock = _settings.Current.Clock;

        if (clock.Use24HourFormat)
        {
            TimeText.Text = clock.ShowSeconds ? now.ToString("HH:mm:ss") : now.ToString("HH:mm");
            AmPmText.Visibility = Visibility.Collapsed;
        }
        else
        {
            TimeText.Text = clock.ShowSeconds ? now.ToString("hh:mm:ss") : now.ToString("hh:mm");
            AmPmText.Text = now.ToString("tt").ToUpperInvariant();
            AmPmText.Visibility = Visibility.Visible;
        }

        DayText.Text = now.ToString("dddd").ToUpperInvariant();
        DateText.Text = now.ToString("MMMM d, yyyy");
    }
}
