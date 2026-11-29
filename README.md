# NOVA Desktop — Personal Desktop Companion

A lightweight, native Windows 10/11 desktop customization application built in **C# / WPF on .NET 8 (ARM64-native & x64)** with glassmorphic desktop widgets, automatic daily wallpapers, dynamic wallpaper-matching accent colors, low-overhead system telemetry, and a developer quick-launch dock.

## Key Features

- **4 Independent Glassmorphic Desktop Widgets**
  - **Digital Clock**: Large minimal time, date, day of week, optional seconds, 12/24h format, configurable font size & alignment.
  - **System Monitor**: Real-time CPU load, RAM usage & free memory, Battery % & charging status, Wi-Fi/network status & upload/download Mbps (with Compact & Expanded modes).
  - **Quick Launch Dock**: Default developer shortcuts (VS Code, Windows Terminal, Chrome, File Explorer, Settings) plus custom apps, folders, and HTTPS URLs.
  - **Daily Inspiration**: Offline-first curated developer quotes, coding tips, productivity tips, and tech facts.
- **Daily Wallpaper Engine**
  - Supports **Bing Daily Wallpaper**, **Windows Spotlight** assets, **Local Folders**, and **Curated Online (HTTPS)** collections.
  - Default daily refresh at **07:00 AM** local time (customizable), local caching & SHA-256 deduplication, history navigation (Prev/Next), and Favorites.
  - Supports Fill, Fit, Stretch, Tile, Center, and Span display modes.
- **Dynamic Accent Color Engine**
  - Extracts dominant vibrant colors from the active wallpaper and generates a WCAG-contrast-checked Dark or Light glass palette.
  - Supports Wallpaper Auto, Windows System Accent, Fixed, and Custom Hex modes.
- **Snapdragon X Plus (ARM64) & Battery Optimization**
  - Native Win32 P/Invoke (`GetSystemTimes`, `GlobalMemoryStatusEx`, `GetSystemPowerStatus`) with zero WMI or browser engine overhead.
  - Adaptive polling (2s AC, 5s on battery, 10s in Battery Saver) and automatic pause when widgets are hidden.
- **Windows Integration**
  - System tray icon, minimize-to-tray background operation, global hotkey (`Ctrl+Alt+W`), and per-user Windows Startup (`HKCU\...\Run`).

## Project Structure

```text
NOVA-Desktop/
├── NovaDesktop.sln
├── src/
│   ├── NovaDesktop.Core/        # Models, Settings, Wallpaper, Accent, Monitor, QuickLaunch, Inspiration
│   └── NovaDesktop.App/         # WPF Dashboard, Widget Engine, Win32 Interop, Tray & Hotkeys
├── tests/
│   └── NovaDesktop.Tests/       # xUnit automated tests
├── installer/
│   └── NovaDesktop.iss          # Inno Setup 6 per-user installer script (ARM64 / x64)
└── docs/
    └── ARCHITECTURE.md          # Detailed system & security architecture
```

## Build Instructions

Prerequisites: **.NET 8.0 SDK** (`net8.0-windows`) and optionally **Inno Setup 6** for building the `.exe` installer.

```powershell
# Restore, build, and run unit tests
dotnet test NovaDesktop.sln

# Publish self-contained ARM64 release (native Snapdragon X Plus)
dotnet publish src/NovaDesktop.App/NovaDesktop.App.csproj -c Release -r win-arm64 --self-contained true -o publish/win-arm64

# Publish self-contained x64 release
dotnet publish src/NovaDesktop.App/NovaDesktop.App.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64

# Build Windows Installer (requires Inno Setup 6)
& "$env:LocalAppData\Programs\Inno Setup 6\ISCC.exe" /DArch=arm64 installer/NovaDesktop.iss
```

## Installation

Run `dist/NOVA-Desktop-Setup-1.0.0-arm64.exe` (no administrator privileges required). The installer places NOVA Desktop in `%LocalAppData%\Programs\NOVA Desktop`, creates a Start Menu shortcut, an optional Desktop shortcut, and registers a clean Windows uninstaller.

## Configuration

All settings and cached wallpapers are stored locally in `%LocalAppData%\NovaDesktop\`:
- `settings.json` — General, Appearance, Performance, Wallpaper schedule, Widget positions/layouts, and Quick Launch shortcuts.
- `wallpapers.json` — Cached wallpaper history and favorites metadata.
- `Wallpapers/` — Locally cached wallpaper images.
