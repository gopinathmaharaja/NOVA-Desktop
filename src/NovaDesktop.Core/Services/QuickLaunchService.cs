using System.Diagnostics;
using NovaDesktop.Core.Models;

namespace NovaDesktop.Core.Services;

public sealed class QuickLaunchService
{
    private readonly SettingsService _settings;

    public QuickLaunchService(SettingsService settings)
    {
        _settings = settings;
    }

    public IReadOnlyList<QuickLaunchItem> GetShortcuts() =>
        _settings.Current.Shortcuts.OrderBy(s => s.Order).ToList();

    public void AddShortcut(string title, string targetPath, string arguments = "", string glyph = "\uE756", string? iconPath = null)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(targetPath))
            return;

        _settings.Update(s =>
        {
            var nextOrder = s.Shortcuts.Count == 0 ? 0 : s.Shortcuts.Max(x => x.Order) + 1;
            s.Shortcuts.Add(new QuickLaunchItem
            {
                Title = title.Trim(),
                TargetPath = targetPath.Trim(),
                Arguments = arguments.Trim(),
                Glyph = string.IsNullOrWhiteSpace(glyph) ? "\uE756" : glyph,
                IconPath = string.IsNullOrWhiteSpace(iconPath) ? null : iconPath.Trim(),
                Order = nextOrder
            });
        });
    }

    public void RemoveShortcut(string id)
    {
        _settings.Update(s =>
        {
            s.Shortcuts.RemoveAll(x => x.Id == id);
            NormalizeOrder(s.Shortcuts);
        });
    }

    public void MoveShortcut(string id, int delta)
    {
        _settings.Update(s =>
        {
            var ordered = s.Shortcuts.OrderBy(x => x.Order).ToList();
            var idx = ordered.FindIndex(x => x.Id == id);
            if (idx < 0) return;
            var newIdx = Math.Clamp(idx + delta, 0, ordered.Count - 1);
            if (newIdx == idx) return;

            var item = ordered[idx];
            ordered.RemoveAt(idx);
            ordered.Insert(newIdx, item);
            NormalizeOrder(ordered);
            s.Shortcuts = ordered;
        });
    }

    public void ResetDefaults()
    {
        _settings.Update(s => s.Shortcuts = AppSettings.CreateDefaultShortcuts());
    }

    public bool Launch(QuickLaunchItem item, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(item.TargetPath))
        {
            error = "Shortcut target is empty.";
            return false;
        }

        try
        {
            var target = Environment.ExpandEnvironmentVariables(item.TargetPath.Trim());
            if (Uri.TryCreate(target, UriKind.Absolute, out var uri))
            {
                var scheme = uri.Scheme.ToLowerInvariant();
                if (scheme is not ("http" or "https" or "ms-settings" or "file"))
                {
                    error = $"Unsupported URI scheme: {uri.Scheme}";
                    return false;
                }
            }

            var psi = new ProcessStartInfo
            {
                FileName = target,
                Arguments = item.Arguments ?? string.Empty,
                UseShellExecute = true
            };
            Process.Start(psi);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static void NormalizeOrder(List<QuickLaunchItem> list)
    {
        for (var i = 0; i < list.Count; i++)
            list[i].Order = i;
    }
}
