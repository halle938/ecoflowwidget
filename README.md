# EcoFlow Widget

A lightweight Windows desktop widget for monitoring an EcoFlow power station. It displays battery level, input and output power, and the estimated time remaining directly above the taskbar.

## Features

- Adjustable refresh interval slider from 0.5 to 60 seconds
- Hides the “Refresh now” command when polling more often than once every five seconds
- Compact taskbar panel with a system tray icon and controls
- Optional setting to show the widget on all detected taskbars; disabled by default
- Configurable EcoFlow cloud connection for EU or US accounts
- Optional serial number and battery capacity settings
- Optional input-power display alongside output power while charging
- Automatically shows power readings of 1,000 W or more in kW with two decimal places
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
