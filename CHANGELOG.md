# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [v0.1.0] - 2026-12-27

### Added
- Decoupled `Game.Core` simulation: AABB physics, wall slide/double jump, dash i-frames, katana slash/parry projectile deflection, Breach Time slow-mo (`0.20x`), Quickhacks (`Short Circuit` & `Overload`), 8 VIT / 8 RAM pools, 2-RAM Iaijutsu dash cut, Neural Heat overdrive, and versioned `SaveStore`.
- Enemy roster and multi-tier Z-shaped Sector 01: ranged Corporate Troopers, aerial Gunships, and melee Blader enforcers with windup telegraph, clash parry, and segmented health bars.
- `Game.Desktop` native `Raylib-cs` renderer: High-Tech Low-Life megacity skyline parallax, wet rooftop puddle reflections, atmospheric rain and optical bloom (`bloom.fs`), Sandevistan afterimages (`afterimage.fs`), asymmetric katana slash ribbons (`slash.fs`), animated blade edge shimmer, and procedural darksynth OST + SFX.
- Title cover (`START` button and controls guide), pause/restart menu (`P` / `R`), Windows IME startup guard, and Breach Time tactical targeting boxes for nearby enemies and incoming projectiles (`Hold L / RMB`).
- xUnit test suite (`tests/Game.Core.Tests`, 18 tests), `scripts/check.ps1` / `scripts/publish-win.ps1` single-file Windows x64 portable packaging, standalone `.editorconfig`, GitHub Actions CI (`ci.yml`), automated Windows release workflow (`release.yml`), Dependabot, and bilingual READMEs.
