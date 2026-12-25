# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- Phase 1 MVP (`NeonBreach.sln`): decoupled `Game.Core` physics, wall jump, dash i-frames, katana parry, Breach Time, Quickhacks (`Short Circuit` & `Overload`), and versioned `SaveStore`.
- `Game.Desktop` native `Raylib-cs` window renderer (parallax neon skyline, rain, scanlines, procedural WAV SFX, fullscreen toggle).
- xUnit test suite (`tests/Game.Core.Tests`) and unified `scripts/check.ps1` + `scripts/publish-win.ps1` self-contained single-file Windows packaging.
- GitHub Actions CI (`ci.yml`), automated Windows release workflow (`release.yml`), Dependabot, and bilingual documentation.
