using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace NovaDesktop.App.Native;

public sealed class GlobalHotkeyService : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;
    private const uint MOD_NOREPEAT = 0x4000;
    private const int HOTKEY_ID = 0x4E4F; // "NO"

    private HwndSource? _source;
    private bool _registered;

    public event EventHandler? HotkeyPressed;

    public bool Register(string shortcut = "Ctrl+Alt+W")
    {
        Unregister();

        var parameters = new HwndSourceParameters("NovaHotkeySink")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);

        var (modifiers, vk) = ParseShortcut(shortcut);
        _registered = RegisterHotKey(_source.Handle, HOTKEY_ID, modifiers | MOD_NOREPEAT, vk);
        return _registered;
    }

    public void Unregister()
    {
        if (_source is not null)
        {
            if (_registered)
                UnregisterHotKey(_source.Handle, HOTKEY_ID);
            _source.RemoveHook(WndProc);
            _source.Dispose();
            _source = null;
        }
        _registered = false;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }
        return IntPtr.Zero;
    }

    private static (uint Modifiers, uint Vk) ParseShortcut(string shortcut)
    {
        uint mods = 0;
        uint vk = 0x57; // 'W'
        foreach (var part in shortcut.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (part.ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    mods |= MOD_CONTROL;
                    break;
                case "ALT":
                    mods |= MOD_ALT;
                    break;
                case "SHIFT":
                    mods |= MOD_SHIFT;
                    break;
                case "WIN":
                    mods |= MOD_WIN;
                    break;
                default:
                    if (part.Length == 1 && char.IsLetterOrDigit(part[0]))
                        vk = char.ToUpperInvariant(part[0]);
                    break;
            }
        }
        if (mods == 0) mods = MOD_CONTROL | MOD_ALT;
        return (mods, vk);
    }

    public void Dispose() => Unregister();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
