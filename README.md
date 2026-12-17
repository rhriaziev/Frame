# Frame

Windows desktop utility written in C# (.NET 8 / WPF) for hardware-aware game graphics tuning and frametime monitoring.
It scans local GPU/CPU/display hardware, matches presets per game, edits config files with timestamped backups, and runs a configurable telemetry overlay.

![Games view](docs/games.png)

![Monitor and HUD overlay](docs/monitor.png)

## Download

Standalone Windows x64 installer (`Frame-Setup.exe`) is available on the [Releases](../../releases) page. No separate .NET runtime installation is required.

## Features

- **Hardware detection**: reads dedicated VRAM via DXGI (`IDXGIAdapter1`) to avoid 32-bit WMI 4 GB limits, plus display resolution and refresh rate via Win32 `EnumDisplaySettingsW`.
- **Config-file tuning**: reads and updates `.xml`, `.ini`, `.cfg`, `.json` (including array path selectors), and Valve KeyValues configs (`FPS`, `Balanced`, `Quality`, or `Auto`), saving timestamped backups with one-click restore.
- **Process-based live tuning**: watches running game processes in read-only mode (no DLL injection or memory writes), analyzes rolling FPS/frametime/VRAM/thermal samples, and queues preset adjustments to apply safely on exit or immediately.
- **Telemetry & HUD overlay**: samples NVML GPU load/temp/clocks, CPU/RAM metrics, and optional ETW kernel frame pacing (`Present` latency, `1% Low`, stutter spikes), with a lockable, resizable borderless overlay.
- **RU / EN UI**: runtime language toggle persisted in user settings.

## Supported games

Bundled JSON profiles live in `src/FrameForge.Infrastructure/Profiles/`:

- Red Dead Redemption 2 (`Xml`)
- Counter-Strike 2 (`ValveKeyValues`)
- Cyberpunk 2077 (`Json`)
- Grand Theft Auto V (`Xml`)
- Rust (`Cfg`)
- The Witcher 3: Wild Hunt (`Ini`)
- Project Zomboid (`Ini`)

## Structure

- `src/FrameForge.Core` — hardware scoring, rule engine, config adapters, session analyzer
- `src/FrameForge.Infrastructure` — DXGI/NVML/ETW native interop, Steam VDF/ACF discovery, JSON storage
- `src/FrameForge.App` — WPF client (`Frame`), ViewModels, telemetry controls, overlay HUD
- `installer/SetupApp.cs` — standalone .NET Framework 4.8 installer/uninstaller source
- `tests/FrameForge.Tests` — xUnit unit and smoke tests

## Build

Requires Windows 10/11 and the .NET 8 SDK.

```powershell
dotnet build FrameForge.sln --configuration Release
dotnet test FrameForge.sln --configuration Release
.\build-release.ps1
.\build-installer.ps1
```

## License

[MIT](LICENSE)
