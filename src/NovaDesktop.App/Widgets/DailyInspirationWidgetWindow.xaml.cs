using NovaDesktop.Core.Models;
using NovaDesktop.Core.Services;

namespace NovaDesktop.App.Widgets;

public partial class DailyInspirationWidgetWindow : WidgetWindowBase
{
    private readonly DailyInspirationService _service;
    private DailyInspirationItem _currentItem;
    private DateTime _loadedDate = DateTime.Today;

    public DailyInspirationWidgetWindow(SettingsService settings, DailyInspirationService service)
        : base(settings, "inspiration")
    {
        _service = service;
        InitializeComponent();
        _currentItem = _service.GetForDate(DateTime.Today);
        RenderItem(_currentItem);

        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible && _loadedDate != DateTime.Today)
            {
                _loadedDate = DateTime.Today;
                _currentItem = _service.GetForDate(DateTime.Today);
                RenderItem(_currentItem);
            }
        };
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        _currentItem = _service.GetNext(_currentItem);
        RenderItem(_currentItem);
    }

    private void RenderItem(DailyInspirationItem item)
    {
        CategoryBadge.Text = item.Category switch
        {
            InspirationCategory.Quote => "DAILY QUOTE",
            InspirationCategory.CodingTip => "CODING TIP",
            InspirationCategory.Productivity => "PRODUCTIVITY",
            InspirationCategory.TechFact => "TECH FACT",
            _ => "DAILY SPARK"
        };
        QuoteText.Text = item.Text;
        AttributionText.Text = $"— {item.Attribution}";
    }
}
