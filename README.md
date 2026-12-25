<div align="center">
  <h1>NEON BREACH</h1>
  <p>A standalone C# (.NET 10) cyberpunk 2D rooftop action &amp; Quickhack desktop game powered by Raylib-cs, packaged as a portable single-file executable.</p>

  <p>
    <a href="https://github.com/HungTaWang/neon-breach/actions/workflows/ci.yml">
      <img src="https://github.com/HungTaWang/neon-breach/actions/workflows/ci.yml/badge.svg" alt="CI" />
    </a>
    <a href="LICENSE">
      <img src="https://img.shields.io/badge/license-MIT-blue.svg" alt="License: MIT" />
    </a>
  </p>

  <p>
    <a href="#quick-start">Quick Start</a>
    &middot;
    <a href="README.zh-TW.md">繁體中文</a>
  </p>
</div>

## Features

- **Native Standalone Desktop Window** — Runs directly via `Raylib-cs` (`WinExe`, 60fps VSync, `F11` / `Alt+Enter` borderless fullscreen) with zero browser runtime.
- **Zero-Install Portable Packaging** — Publishes a self-contained single-file `NeonBreach.exe` (and `.zip`) containing the .NET 10 runtime and native libraries so any Windows x64 PC can play immediately.
- **Katana Parry & Breach Time** — Dash with invulnerability frames, deflect incoming laser shots back into drones, or hold Breach Time (`0.20x` speed) to trigger `Short Circuit` and `Overload` neon-sign EMP hacks.
- **Clean Architecture & Testability** — Separates deterministic `Game.Core` simulation and `%LOCALAPPDATA%` versioned save persistence from rendering, covered by xUnit tests.

## Quick Start

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (for building from source; players downloading a release `.zip` need nothing installed)

### Run From Source

```powershell
git clone https://github.com/HungTaWang/neon-breach.git
cd neon-breach
dotnet run --project src/Game.Desktop
```

### Package for Other PCs

```powershell
.\scripts\publish-win.cmd
```

This creates a self-contained `publish/win-x64/NeonBreach.exe` and `publish/NeonBreach-win-x64.zip` that runs on any Windows 10/11 x64 computer without installing .NET.

## Controls

| Action | Keys |
|---|---|
| Move / Wall Slide | `A` / `D` or Arrow Keys |
| Jump / Double Jump / Wall Jump | `Space` / `W` |
| Neon Dash | `Shift` / `K` |
| Katana Slash & Laser Parry | `J` / Left Mouse Button |
| Breach Time (Slow Motion) | Hold `E` / Right Mouse Button |
| Quickhack: Short Circuit / Overload | `1` / `2` |
| Borderless Fullscreen | `F11` / `Alt+Enter` |
| Restart Run | `R` |

## Architecture

```mermaid
flowchart LR
    Desktop["src/Game.Desktop (Raylib-cs UI & PCM Audio)"] --> Core["src/Game.Core (Pure 60Hz Simulation & SaveStore)"]
    Tests["tests/Game.Core.Tests (xUnit)"] --> Core
```

```text
neon-breach/
├── NeonBreach.sln
├── Directory.Build.props        Shared .NET 10, nullable, and -warnaserror settings
├── src/
│   ├── Game.Core/               Pure simulation, physics, parry, Breach Time, Quickhacks
│   └── Game.Desktop/            Raylib-cs desktop window, parallax skyline, synth SFX
├── tests/
│   └── Game.Core.Tests/         xUnit test suite
├── scripts/
│   ├── check.ps1                Unified format check, build, and test runner
│   └── publish-win.ps1          Self-contained win-x64 single-file bundler
└── .github/workflows/           CI checks and Release win-x64 packaging
```

## Tech Stack

| Layer | Technology |
|---|---|
| Core & Runtime | C# 13, .NET 10 |
| Graphics & Windowing | Raylib-cs `8.1.0` |
| Testing & Quality | xUnit, `dotnet format`, `TreatWarningsAsErrors` |
| CI / CD | GitHub Actions (`ci.yml`, `release.yml`) |

## Development

All checks are unified under `scripts/check.ps1`:

| Command | Description |
|---|---|
| `dotnet format NeonBreach.sln` | Format C# source files |
| `dotnet format NeonBreach.sln --verify-no-changes` | Verify formatting without modifying files |
| `dotnet build NeonBreach.sln -c Release` | Build solution with warnings treated as errors |
| `dotnet test NeonBreach.sln -c Release` | Run xUnit test suite |
| `.\scripts\check.cmd` | Run format check, Release build, and tests |
| `.\scripts\publish-win.cmd` | Build and zip self-contained `win-x64` executable |

## Deployment

Tagging a release (`v*`) triggers `.github/workflows/release.yml` to build, test, and upload `NeonBreach-win-x64.zip` to GitHub Releases.

## License

Licensed under the [MIT License](LICENSE).
