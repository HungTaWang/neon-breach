<div align="center">
  <h1>NEON BREACH</h1>
  <p>A standalone C# (.NET 10) cyberpunk 2D rooftop action &amp; Quickhack desktop game powered by Raylib-cs, engineered with decoupled 60 Hz simulation, custom GLSL 330 shaders, in-memory PCM synthesis, and zero-install single-file distribution.</p>

  <p>
    <a href="https://github.com/HungTaWang/neon-breach/actions/workflows/ci.yml">
      <img src="https://github.com/HungTaWang/neon-breach/actions/workflows/ci.yml/badge.svg" alt="CI" />
    </a>
    <a href="https://github.com/HungTaWang/neon-breach/releases/latest">
      <img src="https://img.shields.io/github/v/release/HungTaWang/neon-breach" alt="Latest Release" />
    </a>
    <a href="LICENSE">
      <img src="https://img.shields.io/badge/license-MIT-blue.svg" alt="License: MIT" />
    </a>
  </p>

  <p>
    <a href="#installation--quick-start">Installation</a>
    &middot;
    <a href="#engineering-highlights">Engineering Highlights</a>
    &middot;
    <a href="https://github.com/HungTaWang/neon-breach/releases/latest">Download v0.1.0</a>
    &middot;
    <a href="README.zh-TW.md">繁體中文</a>
  </p>
</div>

![NEON BREACH Title Screen](docs/screenshot-title.png)


![NEON BREACH Gameplay](docs/screenshot-gameplay.png)


## Features & Engineering Highlights

### Gameplay Experience
- **Fast-Paced Katana Combat & Deflection** — Run on a 3-tier Z-shaped vertical sector against ranged Corporate Troopers, aerial Gunships, and melee Blader enforcers; parry bullets or clash enemy strikes with katana slashes, spend `2 RAM` for an invulnerable Iaijutsu dash cut, or sustain Breach Time at `0 RAM` to trigger high-risk `Neural Heat` overdrive.
- **Breach Time Tactical Overlay** — Hold `L` or Right Mouse Button to dilate world time to `0.20x`, leave chromatic Sandevistan afterimages, highlight nearby hostile units and unreflected enemy projectiles within `340 px`, and deploy `Short Circuit` (`[1]`) or `Overload` (`[2]`) quickhacks.

### Engineering Highlights

1. **Strict Headless Simulation vs. Presentation Separation (`Game.Core` / `Game.Desktop`)**
   - `Game.Core` contains zero references to `Raylib-cs` or OS windowing APIs. Physics, AABB collision, coyote time (`0.10 s`), jump buffering (`0.12 s`), hit-stop (`0.055 s`), enemy AI, and animation state machines run deterministically on a fixed `60 Hz` step (`GameConfig.FixedDeltaTime = 1f / 60f`).
   - Because gameplay state is pure C#, all **18 xUnit unit tests** (`tests/Game.Core.Tests`) execute headlessly in CI without opening a GPU context.

2. **Event-Driven Domain-to-FX Decoupling**
   - `GameWorld.Step()` records typed `GameEventType` events (`Slash`, `Parry`, `IaijutsuDash`, `NeuralHeatSurge`, `EnemyFired`, `QuickhackOverload`, etc.) per tick; `VfxRenderer` and `SynthAudio` reactively consume those events without coupling simulation invariants to shaders or audio state.

3. **Offscreen HDR Compositing & Custom GLSL 330 Shaders**
   - Each frame renders into an offscreen `RenderTexture2D` across ordered parallax/depth layers (megacity skyline, varied curtain-wall towers, rooftop props, clipped vertically flipped wet reflections, afterimages, entities, and world-to-screen tinted rain) before running a post-process pass:
     - `bloom.fs`: dual-ring thresholded bloom, edge-weighted chromatic aberration, Breach Time scanlines, and Neural Heat pixel-jitter/blur distortion.
     - `afterimage.fs`: time-sliced Sandevistan ghost shader.
     - `slash.fs`: UV-parameterized asymmetric crescent blade ribbon with digital edge dissolve.

4. **Zero-File Procedural PCM Audio (`SynthAudio`)**
   - Rather than shipping external `.wav` or `.ogg` assets, `SynthAudio` synthesizes a 44.1 kHz looping darksynth soundtrack and 14 multi-layered electronic sound effects directly into pinned memory buffers (`GCHandle` + `Raylib.LoadMusicStreamFromMemory`), dynamically modulating pitch and volume during Breach Time and Neural Heat.

5. **Single-File Embedded Asset Bundling & OS Integration**
   - All 14 sprite/architecture PNGs and 3 `.fs` shaders are compiled into the desktop binary via `<EmbeddedResource>` and loaded from `Assembly.GetManifestResourceStream`, enabling single-file `win-x64` self-contained builds (`NeonBreach.exe`) with zero external asset folder dependencies.
   - `WindowsInputGuard` calls Win32 `imm32.dll` (`ImmDisableIME`, `ImmAssociateContext`) and `user32.dll` (`ActivateKeyboardLayout`) on startup so CJK/Bopomofo IMEs never intercept movement or combat keystrokes.
   - `SaveStore` writes schema-versioned JSON to `%LOCALAPPDATA%\NeonBreach\save.json` with `JsonException`/`IOException` recovery so the executable directory stays read-only friendly.

6. **Automated Quality Gates & Release Pipeline**
   - `Directory.Build.props` enforces .NET 10, `Nullable=enable`, `AnalysisLevel=latest`, and `TreatWarningsAsErrors=true`.
   - Standalone `.editorconfig` and `.gitattributes` guarantee identical formatting across local Windows machines and GitHub Actions `windows-latest` runners.

## Installation & Quick Start

### Option 1: Portable Release for Windows Players (No .NET Required)

Recommended for anyone who just wants to play on Windows 10 / 11 (64-bit):

1. Open the [Latest GitHub Release (`v0.1.0`)](https://github.com/HungTaWang/neon-breach/releases/latest) and download **`NeonBreach-win-x64.zip`**.
2. Extract the entire `.zip` archive to any folder (for example, `C:\Games\NeonBreach\`).
3. Double-click **`NeonBreach.exe`** to launch.
4. **If Windows Defender SmartScreen shows a warning ("Windows protected your PC")**:
   - Because this indie release is not signed with a paid commercial code-signing certificate, Windows may show a prompt on first launch.
   - Click **More info** -> **Run anyway**.
5. **Save data & uninstallation**:
   - Progress is stored separately in `%LOCALAPPDATA%\NeonBreach\save.json`.
   - To uninstall, delete the extracted game folder (and optionally `%LOCALAPPDATA%\NeonBreach\`).

### Option 2: Build & Run From Source (Developers)

#### Prerequisites

- [Git](https://git-scm.com/)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

#### Run Locally

```powershell
git clone https://github.com/HungTaWang/neon-breach.git
cd neon-breach
dotnet run --project src/Game.Desktop
```

#### Build a Portable Package Yourself

```powershell
.\scripts\publish-win.cmd
```

This runs `scripts/check.ps1`, publishes a self-contained single-file executable to `publish/win-x64/NeonBreach.exe`, and archives `publish/NeonBreach-win-x64.zip` for distribution to other Windows x64 PCs.

## Controls

| Action | Keys |
|---|---|
| Move / Wall Slide | `A` / `D` or Arrow Keys |
| Jump / Double Jump / Wall Jump | `Space` / `W` / `Up` |
| Neon Dash (`2 RAM`: Iaijutsu Cut) | `Shift` / `K` |
| Katana Slash & Bullet/Melee Parry | `J` / Left Mouse Button |
| Breach Time (`0.20x` Slow-Mo, `0 RAM`: Neural Heat) | Hold `L` / Right Mouse Button |
| Quickhack: Short Circuit (`2 RAM`) / Overload EMP (`3 RAM`) | `1` / `2` |
| Borderless Fullscreen | `F11` / `Alt+Enter` |
| Pause / Restart Sector Run | `P` / `R` |

## Architecture

```mermaid
flowchart LR
    Desktop["src/Game.Desktop\n(Raylib-cs, GLSL Shaders, SynthAudio, Win32 IME Guard)"] -->|"Fixed 60Hz Step(dt, InputState)\nReads State + GameEventType"| Core["src/Game.Core\n(GameWorld, Physics, AI, SaveStore)"]
    Tests["tests/Game.Core.Tests\n(18 xUnit Tests)"] -->|"Headless Verification"| Core
```

```text
neon-breach/
├── NeonBreach.sln
├── Directory.Build.props        Shared .NET 10, Version (0.1.0), nullable, and -warnaserror
├── .editorconfig                Standalone formatting rules shared with CI
├── docs/                        README gameplay and title-screen screenshots
├── src/
│   ├── Game.Core/               Pure simulation: physics, parry, Breach Time, Quickhacks, SaveStore
│   └── Game.Desktop/            Raylib-cs window, layered renderers, GLSL 330 shaders, SynthAudio
├── tests/
│   └── Game.Core.Tests/         Headless xUnit simulation and SaveStore tests
├── scripts/
│   ├── check.ps1 / check.cmd    Unified format check, Release build, and test runner
│   └── publish-win.ps1 / .cmd   Self-contained win-x64 single-file bundler
└── .github/workflows/           CI verification (ci.yml) and tag-triggered Release (release.yml)
```

## Tech Stack

| Layer | Technology |
|---|---|
| Language & Runtime | C# 13, .NET 10 (`net10.0`) |
| Rendering, Window & Audio | `Raylib-cs` `8.1.0`, OpenGL GLSL 330 shaders, procedural 44.1 kHz PCM |
| Test Suite & Quality | `xunit` `2.9.3`, `xunit.runner.visualstudio` `4.0.2`, `Microsoft.NET.Test.Sdk` `18.13.0`, `coverlet.collector` `10.1.1`, `dotnet format`, `TreatWarningsAsErrors` |
| CI / CD & Tooling | GitHub Actions (`ci.yml`, `release.yml`), Dependabot, Lefthook + Commitlint |

## Development

All quality gates are unified under `scripts/check.ps1`:

| Command | Description |
|---|---|
| `dotnet format NeonBreach.sln` | Format C# source files using `.editorconfig` |
| `dotnet format NeonBreach.sln --verify-no-changes` | Verify formatting without modifying files |
| `dotnet build NeonBreach.sln -c Release` | Build all projects with warnings treated as errors |
| `dotnet test NeonBreach.sln -c Release` | Run the 18 xUnit simulation tests |
| `.\scripts\check.cmd` | Run format verification, Release build, and tests sequentially |
| `.\scripts\publish-win.cmd` | Run `check.cmd`, publish single-file `win-x64`, and zip archive |

## Deployment

Pushing a version tag matching `v*` (such as `v0.1.0`) triggers `.github/workflows/release.yml`, which executes the test suite, builds a self-contained single-file `win-x64` package, and uploads `NeonBreach-win-x64.zip` directly to GitHub Releases.

## License

Licensed under the [MIT License](LICENSE).
