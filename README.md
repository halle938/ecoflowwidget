# EcoFlow Widget

A lightweight Windows widget that displays an EcoFlow power station’s battery level, output power, and estimated time until fully charged or depleted in a compact panel above the taskbar.
## Features

- Refreshes station readings every second
- Compact taskbar panel with a system tray icon and controls
- Configurable EcoFlow cloud connection for EU or US accounts
- Optional serial number and battery capacity settings
- Hides the remaining-time indicator when no estimate is available
- Optional startup with Windows
- Demo mode and multilingual interface
- API keys encrypted with Windows DPAPI for the current Windows user

Telemetry availability varies by station model and the data provided by the EcoFlow API.

## Packages

Run `BuildRelease.ps1` in PowerShell on Windows to build:

- `release/EcoFlowWidget-Setup.exe` — installer with an install-folder picker and a startup option
- `release/EcoFlowWidget-Portable.exe` — single-file portable build; settings are stored in `%LOCALAPPDATA%\EcoFlowWidget`

The portable build can also enable startup from the widget settings. Windows stores its current executable path in the per-user startup registry entry.

## Build requirements

- Windows
- .NET Framework 4.x and its C# compiler

Run `BuildRelease.ps1` from this folder. The script compiles the widget and packages the installer.

## Source files

- `Widget.cs`, `TaskbarWidget.cs`, `LayeredSurface.cs`, `SettingsForm.cs`, `Theme.cs`, and `Strings.cs` — widget application
- `Setup.cs` — installer UI and installation logic
- `BuildRelease.ps1` — builds the portable executable and installer
- `README-ru.md` — Russian documentation
