# EcoFlow Widget

A lightweight Windows desktop widget for monitoring an EcoFlow power station. It displays battery level, input and output power, and the estimated time remaining directly above the taskbar.

<img width="555" height="100" alt="{7F636BF0-CC91-4910-AC0D-057460BB1592}" src="https://github.com/user-attachments/assets/6c989d98-a4c6-4430-97b2-e8614589c1ff" />


## Features

- Configurable refresh interval from 0.5 to 60 seconds
- Hides the “Refresh now” command when polling more often than once every five seconds
- Compact taskbar panel with a system tray icon and controls
- Configurable EcoFlow cloud connection for EU or US accounts
- Optional serial number and battery capacity settings
- Hides the remaining-time indicator when no estimate is available
- Optional startup with Windows
- Demo mode and multilingual interface
- API keys encrypted with Windows DPAPI for the current Windows user

Telemetry availability varies by station model and the data provided by the EcoFlow API.

## Packages

- `release/EcoFlowWidget-Setup.exe` — installer with an install-folder picker and a startup option
- `release/EcoFlowWidget-Portable.exe` — single-file portable build; settings are stored in `%LOCALAPPDATA%\EcoFlowWidget`

The portable build can also enable startup from the widget settings. Windows stores its current executable path in the per-user startup registry entry.

## Runtime requirements

- Windows with .NET Framework 4.x
- Internet access and EcoFlow API keys for live station data; not required for demo mode

## Source files

- `Widget.cs`, `TaskbarWidget.cs`, `LayeredSurface.cs`, `SettingsForm.cs`, `Theme.cs`, and `Strings.cs` — widget application
- `Setup.cs` — installer UI and installation logic
