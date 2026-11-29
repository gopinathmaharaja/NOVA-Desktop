using NovaDesktop.Core.Models;

namespace NovaDesktop.Core.Services;

public sealed class DailyInspirationService
{
    private static readonly IReadOnlyList<DailyInspirationItem> Items = new List<DailyInspirationItem>
    {
        new() { Category = InspirationCategory.Quote, Text = "Simplicity is prerequisite for reliability.", Attribution = "Edsger W. Dijkstra" },
        new() { Category = InspirationCategory.CodingTip, Text = "Prefer returning early from functions to keep nesting shallow and error paths crystal clear.", Attribution = "Clean Code Tip" },
        new() { Category = InspirationCategory.Productivity, Text = "Batch notifications and check messages at set intervals — deep focus takes 20+ minutes to rebuild.", Attribution = "Developer Flow" },
        new() { Category = InspirationCategory.TechFact, Text = "ARM64 processors use fixed-width 32-bit instructions, enabling simpler decoding and high performance per watt.", Attribution = "Architecture Fact" },
        new() { Category = InspirationCategory.Quote, Text = "Make it work, make it right, make it fast.", Attribution = "Kent Beck" },
        new() { Category = InspirationCategory.CodingTip, Text = "Use Span<T> and ReadOnlySpan<T> in .NET to slice strings and buffers with zero heap allocations.", Attribution = ".NET Performance" },
        new() { Category = InspirationCategory.Productivity, Text = "Write down your next concrete 15-minute task before ending a coding session so tomorrow starts effortlessly.", Attribution = "Focus Habit" },
        new() { Category = InspirationCategory.TechFact, Text = "Modern SSDs perform internal garbage collection and wear leveling transparently via the controller's FTL.", Attribution = "Storage Fact" },
        new() { Category = InspirationCategory.Quote, Text = "Programs must be written for people to read, and only incidentally for machines to execute.", Attribution = "Harold Abelson" },
        new() { Category = InspirationCategory.CodingTip, Text = "Always dispose unmanaged handles or wrap them in SafeHandle to prevent subtle native memory leaks.", Attribution = "Win32 Interop Tip" },
        new() { Category = InspirationCategory.Productivity, Text = "Learn your terminal's Ctrl+R history search and directory jumper to save hundreds of keystrokes daily.", Attribution = "CLI Mastery" },
        new() { Category = InspirationCategory.TechFact, Text = "Windows Desktop Window Manager (DWM) composites every window into a Direct3D surface for tear-free glass effects.", Attribution = "Windows Internals" },
        new() { Category = InspirationCategory.Quote, Text = "Premature optimization is the root of all evil, yet we should not pass up our opportunities in that critical 3%.", Attribution = "Donald Knuth" },
        new() { Category = InspirationCategory.CodingTip, Text = "Keep async methods truly asynchronous end-to-end; avoid .Result or .Wait() on UI threads to prevent deadlocks.", Attribution = "Async Best Practice" },
        new() { Category = InspirationCategory.Productivity, Text = "Keep git commits atomic and descriptive — future you debugging with git bisect will be grateful.", Attribution = "Git Workflow" },
        new() { Category = InspirationCategory.TechFact, Text = "HTTP/3 runs over QUIC (UDP), eliminating TCP head-of-line blocking on lossy Wi-Fi connections.", Attribution = "Networking Fact" },
        new() { Category = InspirationCategory.Quote, Text = "First, solve the problem. Then, write the code.", Attribution = "John Johnson" },
        new() { Category = InspirationCategory.CodingTip, Text = "Use immutable records for DTOs and state snapshots so concurrent readers never observe half-mutated data.", Attribution = "C# Design Tip" },
        new() { Category = InspirationCategory.Productivity, Text = "Automate any setup or build step you perform more than twice.", Attribution = "Engineering Leverage" },
        new() { Category = InspirationCategory.TechFact, Text = "Color contrast of at least 4.5:1 between text and background ensures WCAG AA readability across displays.", Attribution = "UI/UX Fact" },
        new() { Category = InspirationCategory.Quote, Text = "The best error message is the one that never shows up.", Attribution = "Thomas Fuchs" },
        new() { Category = InspirationCategory.CodingTip, Text = "Validate external URLs and file paths at system boundaries before passing them to network or OS APIs.", Attribution = "Security Tip" },
        new() { Category = InspirationCategory.Productivity, Text = "Use Windows Terminal profiles with distinct color schemes for local, staging, and production shells.", Attribution = "Safety Habit" },
        new() { Category = InspirationCategory.TechFact, Text = "The first 1 GB hard drive (IBM 3380, 1980) weighed over 250 kg and cost tens of thousands of dollars.", Attribution = "Computing History" },
        new() { Category = InspirationCategory.Quote, Text = "Code is like humor. When you have to explain it, it's bad.", Attribution = "Cory House" },
        new() { Category = InspirationCategory.CodingTip, Text = "Avoid polling tight loops on battery-powered laptops; use event-driven timers and adapt intervals when idle.", Attribution = "Power Efficiency" },
        new() { Category = InspirationCategory.Productivity, Text = "Take a 20-second eye break every 20 minutes by looking at something 20 feet away.", Attribution = "Developer Health" },
        new() { Category = InspirationCategory.TechFact, Text = "PNG uses lossless DEFLATE compression, while JPEG uses DCT frequency quantization suited for photographs.", Attribution = "Graphics Fact" },
        new() { Category = InspirationCategory.Quote, Text = "Perfection is achieved not when there is nothing more to add, but when there is nothing left to take away.", Attribution = "Antoine de Saint-Exupery" },
        new() { Category = InspirationCategory.CodingTip, Text = "Write atomic file updates by writing to a temporary file first and then moving with overwrite.", Attribution = "Reliability Tip" }
    };

    public DailyInspirationItem GetForDate(DateTime date)
    {
        var dayIndex = (date.Year * 366 + date.DayOfYear) % Items.Count;
        return Items[Math.Abs(dayIndex)];
    }

    public DailyInspirationItem GetNext(DailyInspirationItem? current)
    {
        if (current is null)
            return GetForDate(DateTime.Now);

        for (var i = 0; i < Items.Count; i++)
        {
            if (Items[i].Text == current.Text)
            {
                return Items[(i + 1) % Items.Count];
            }
        }

        return Items[0];
    }

    public int TotalCount => Items.Count;
}
