# Building and testing

## Prerequisites

- **.NET SDK 11.0.100** (pinned in [global.json](../global.json))
- **Python 3** (for fixture generation, CLI/package smoke checks and helper tests)
- **Linux audio/video runtime dependencies** (for local runs/tests): `libsdl2-2.0-0` (>= 2.0.22) and `ffmpeg`
- **Android builds (optional)**: `.NET Android` workload + JDK 21 (kept outside [GARbro-lazer.slnx](../GARbro-lazer.slnx) so desktop builds never require mobile workloads)

## Core build and test commands

Run from the repository root:

```sh
# Build the modern solution
dotnet build GARbro-lazer.slnx -c Release

# Run the full modern test suite (isolate user settings and use dummy SDL audio)
GARBRO_SETTINGS_PATH="/tmp/garbro-test-settings.json" SDL_AUDIODRIVER=dummy \
  dotnet test GARbro-lazer.slnx -c Release --no-build

# Run focused regressions for changed behavior
dotnet test tests/GARbro.Core.Tests/GARbro.Core.Tests.csproj --filter "FullyQualifiedName~PortabilityRegressionTests"
GARBRO_SETTINGS_PATH="/tmp/garbro-test-settings.json" SDL_AUDIODRIVER=dummy \
  dotnet test tests/GARbro.Desktop.Tests/GARbro.Desktop.Tests.csproj --filter "FullyQualifiedName~UiResponsivenessAndStyleTests"
```

> **Note:** Always set `GARBRO_SETTINGS_PATH` when running `GARbro.Desktop.Tests` on a workstation that already has `~/.config/GARbro/settings.json`; otherwise tests creating `new MainWindow()` inherit your local `TextEncoding` or `Language`.

In constrained build environments where compiler servers should be disabled:

```sh
dotnet test GARbro-lazer.slnx -c Release -m:1 -nr:false -p:UseSharedCompilation=false
```

## CLI, localization and helper checks

```sh
# CLI public commands, JSON shape, exit codes and archive creation
dotnet build modern/GARbro.Cli/GARbro.Cli.csproj -c Release
python3 tools/smoke-cli.py
python3 tools/smoke-create.py

# Four-language UI catalog, placeholders and offline help checks
python3 tools/check-ui-localization.py

# Format catalog inventory and Python packaging/release unit tests
python3 tools/inventory-formats.py --check
python3 -m unittest discover -s tools/tests
```

## Native GUI, Wayland and cursor smoke tests

- **Cross-platform native window smoke**: `python3 tools/smoke-desktop.py` (launches `tests/GARbro.Desktop.NativeSmoke`, opens `standard.xfl`, renders a real window and extracts files; Linux needs a display or `xvfb-run -a`).
- **Linux native Wayland + `zwp_text_input_v3` smoke**: `python3 tools/smoke-wayland.py` (starts a private headless Sway session with XWayland disabled and tests preedit, Chinese/Japanese commit, UTF-8 surrounding-text deletion and focus transfer; see [linux-desktop.md](linux-desktop.md)).
- **KDE 6 compositor cursor smoke**: `dbus-run-session -- /usr/bin/python3 tools/smoke-kde-cursors.py --output artifacts/kde-cursors` (starts a private nested KWin session and verifies `wp_cursor_shape_v1` and `libwayland-cursor` fallback).

## Packaging and installer checks

```sh
# Build and smoke-test a portable package (RIDs: linux-x64, linux-arm64, win-x64, win-arm64, osx-x64, osx-arm64)
python3 tools/package-release.py --rid linux-x64
python3 tools/smoke-package.py --rid linux-x64

# Linux DEB build and container install/activate/uninstall check (Debian 13 / Ubuntu 24.04)
python3 tools/package-release.py --rid linux-x64 --installer
python3 tools/smoke-deb.py artifacts/garbro-<version>-linux-x64.deb
```

- **Windows side-loaded MSIX**: built with Windows SDK `MakeAppx` and `SignTool` using a disposable self-signed certificate (private key discarded after signing). `.github/workflows/msix-validation.yml` verifies install, upgrade, file activation and uninstall.
- **Microsoft Store**: `python tools/package-store.py --version <version>` on Windows builds self-contained `x64`/`arm64` packages compacted by `tools/RuntimeCompactor`, then checks `store-stage-win-x64` without an external `.NET` runtime.
- **Flatpak**: see [flathub.md](flathub.md) for offline NuGet source generation and `flatpak-builder` validation.
- **Public ZIP corpus**: `python3 tools/check-public-corpus.py` downloads the pinned Ren'Py 8.5.3 SDK ZIP, verifies its SHA-256 and compares all 3,222 extracted files against Python's `zipfile`.

## Fixtures and legacy Windows comparison

- **Synthetic fixtures**: regenerate with `python3 tools/generate-fixtures.py` (add `--audio`, `--webp` or `--crypto` for optional audio/WebP/Side-B inputs) and `python3 tools/generate-pixel-vectors.py`. These are independent synthetic generators, never game assets.
- **Legacy .NET Framework baseline**: [GARbro.sln](../GARbro.sln) continues to target .NET Framework 4.7.2 on Windows. `tools/export-legacy-catalog.ps1`, `tools/test-legacy-fixtures.ps1`, `tools/test-wpf-pixels.ps1`, `tools/test-pe-resources.ps1` and `tools/test-created-archives.ps1` verify parity against the legacy Windows decoders and WPF.

## Validation policy

- Pull-request CI runs focused regressions once on Linux (`.NET 11`) based on changed paths (`tools/review-changes.py`).
- Release builds keep validation lean: run focused regressions once for changed behavior, then build packages with short package checks without repeating full suites across architectures.
- **macOS CI builds packages only** — do not schedule macOS test runs in CI; post-release manual checks are performed by the maintainer.
