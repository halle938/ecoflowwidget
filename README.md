# EcoFlow Widget

EcoFlow Widget displays your power station’s battery level, input and output power, and estimated charging or discharging time in a compact panel above the Windows taskbar. Readings refresh every second.

## Features

- Taskbar panel and system tray controls
- Automatic startup with Windows, configurable in Settings
- EcoFlow cloud connection with EU and US region options
- Optional serial number and capacity settings
- Demo mode
- Multilingual interface
- Access and secret keys encrypted with Windows DPAPI for the current user

Telemetry availability varies by EcoFlow station model and the fields provided by its API.

## Build

On Windows with .NET Framework 4.x, run `Build.ps1` in PowerShell to build `EcoFlowWidget.exe`.
