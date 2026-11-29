using System.Drawing;
using System.Windows.Forms;

namespace NovaDesktop.App.Native;

public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _batterySaverItem;

    public event EventHandler? OpenDashboardRequested;
    public event EventHandler? ToggleWidgetsRequested;
    public event EventHandler? NextWallpaperRequested;
    public event EventHandler? ToggleBatterySaverRequested;
    public event EventHandler? ExitRequested;

    public TrayIconService()
    {
        Icon? icon = null;
        var exePath = Environment.ProcessPath;
        if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
            icon = Icon.ExtractAssociatedIcon(exePath);

        _notifyIcon = new NotifyIcon
        {
            Icon = icon ?? SystemIcons.Application,
            Text = "NOVA Desktop — Personal Desktop Companion",
            Visible = true
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open Dashboard", null, (_, _) => OpenDashboardRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add("Show / Hide Widgets (Ctrl+Alt+W)", null, (_, _) => ToggleWidgetsRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add("Next Daily Wallpaper", null, (_, _) => NextWallpaperRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add(new ToolStripSeparator());

        _batterySaverItem = new ToolStripMenuItem("Battery Saver Mode") { CheckOnClick = false };
        _batterySaverItem.Click += (_, _) => ToggleBatterySaverRequested?.Invoke(this, EventArgs.Empty);
        menu.Items.Add(_batterySaverItem);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit NOVA Desktop", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));

        _notifyIcon.ContextMenuStrip = menu;
        _notifyIcon.DoubleClick += (_, _) => OpenDashboardRequested?.Invoke(this, EventArgs.Empty);
    }

    public void UpdateBatterySaverState(bool enabled)
    {
        _batterySaverItem.Checked = enabled;
    }

    public void ShowNotification(string title, string message)
    {
        _notifyIcon.ShowBalloonTip(3000, title, message, ToolTipIcon.Info);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
