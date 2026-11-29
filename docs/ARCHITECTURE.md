# NOVA Desktop Architecture

## 1. Technology Choice

NOVA Desktop uses **C# / WPF on .NET 8 (`net8.0-windows`)** targeting native `win-arm64` and `win-x64`:
- **No browser engine / no Electron**: Pure DirectX-composited WPF + Win32 P/Invoke keeps idle RAM low and avoids background GPU/CPU drain.
- **True per-pixel transparency**: WPF `AllowsTransparency="True"` + `WS_EX_TOOLWINDOW` + `WS_EX_NOACTIVATE` + `WS_EX_TRANSPARENT` (for click-through) + `HWND_BOTTOM` Z-order provides reliable desktop-level widgets.

## 2. Modular Components

### `NovaDesktop.Core`
- **`SettingsService`**: Atomic JSON persistence (`settings.json.tmp` → `File.Move(..., overwrite: true)`), schema normalization, export/import, and reset.
- **`WallpaperService`**: Multi-source pipeline (Bing Daily → Windows Spotlight → Local Folders → Curated HTTPS → Built-in dark obsidian fallback). Uses SHA-256 content hashing to prevent duplicate downloads and `SystemParametersInfo(SPI_SETDESKWALLPAPER)` for native wallpaper application.
- **`ThemeAccentEngine`**: Downsamples the active wallpaper to 48×48 `Bgra32` in memory, buckets hues weighted by saturation and mid-tone luminance, tunes saturation/lightness, and computes WCAG relative luminance for readable foreground text.
- **`SystemMonitorService`**: Uses `GetSystemTimes`, `GlobalMemoryStatusEx`, `GetSystemPowerStatus`, and `NetworkInterface.GetAllNetworkInterfaces()` deltas. Automatically throttles on battery and pauses when widgets are hidden.
- **`QuickLaunchService`**: Validates URI schemes (`http`, `https`, `ms-settings`, `file`) and launches targets via `ProcessStartInfo { UseShellExecute = true }` without shell command execution.
- **`DailyInspirationService`**: Deterministic offline-first rotation across curated quotes, coding tips, productivity habits, and tech facts.
- **`StartupService`**: Manages per-user `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` without elevation.

### `NovaDesktop.App`
- **`DesktopWidgetInterop`**: Win32 `GetWindowLongPtr` / `SetWindowLongPtr`, `SetWindowPos`, and DWM `DwmSetWindowAttribute` (rounded corners & dark mode).
- **`WidgetHostManager`**: Synchronizes visibility, opacity, scale, 16px snap-to-grid, lock/click-through states, and layout presets (`Developer`, `Minimal`, `Compact`).
- **`GlobalHotkeyService`**: Registers `Ctrl+Alt+W` via Win32 `RegisterHotKey`.
- **`TrayIconService`**: System tray icon, context menu, and optional notifications.
- **`MainWindow`**: 6-section dashboard (Home, Widgets, Wallpapers, Appearance, Quick Launch, Settings).

## 3. Security & Privacy

- Zero telemetry, zero user accounts, and 100% local configuration.
- All remote wallpaper URLs are strictly validated to require `https://`.
- No administrator permissions are required for runtime operation, startup registration, or installation.
