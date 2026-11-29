namespace NovaDesktop.Core.Models;

public enum InspirationCategory
{
    Quote,
    CodingTip,
    Productivity,
    TechFact
}

public sealed class DailyInspirationItem
{
    public string Text { get; set; } = string.Empty;
    public string Attribution { get; set; } = string.Empty;
    public InspirationCategory Category { get; set; }
}
