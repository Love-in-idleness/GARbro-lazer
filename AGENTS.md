# AGENTS.md

Guidance for coding agents working on the `modern` branch of **GARbro-lazer**.

## Working preferences

- After completing repository work, commit the finished changes and push the working branch (`modern`) to `origin` automatically, unless the user explicitly asks to keep the work local. Report the pushed branch and commit SHA; publishing a release remains a separate action.
- Prefer F# for new pure data transformations, validation rules and task-planning logic when it is a good fit. Keep platform lifecycle and interop code in C# where that is clearer. Do not rewrite stable code merely to change language.
- Maintain complete English (`en-US`), Simplified Chinese (`zh-CN`), Russian (`ru-RU`) and Japanese (`ja-JP`) resources for application-owned UI text, including dynamic menus, settings, notifications, errors and offline help. Keep protocol field names, format identifiers and original legal notices intact.
- Use one simple outlined icon family (Material Symbols Outlined) and review actual desktop and compact/mobile screenshots when changing the UI. Refine spacing, hierarchy, responsive layouts and empty states as part of UI work.
- Linux audio uses the distribution SDL2 library (`libsdl2-2.0-0`). Preserve native Wayland and `zwp_text_input_v3` support, with X11 fallback.
- Preserve the side-loaded Windows preview identity. Microsoft Store uploads use the identity in [tools/installers/store-identity.json](tools/installers/store-identity.json) and include the .NET runtime; other desktop packages (except Flatpak) require the external .NET 11 runtime.
- Keep release validation lean: run focused regressions once for changed behavior, then build packages with a short package check. Do not repeat full suites across architectures or re-run successful checks during packaging. macOS builds packages only; do not run macOS tests. The maintainer performs post-release manual review.
- For coding work, use the pinned [Ponytail skill](.agents/skills/ponytail/SKILL.md) in full mode by default. User instructions and the focused-validation/macOS build-only policy above take precedence.

## Repository map (`modern`)

- **SDK & target**: `.NET SDK 11.0.100` ([global.json](global.json)), `net11.0` ([Directory.Build.props](Directory.Build.props)), central package versions in [Directory.Packages.props](Directory.Packages.props).
- **Primary solution**: [GARbro-lazer.slnx](GARbro-lazer.slnx). The historical .NET Framework 4.7.2 solution ([GARbro.sln](GARbro.sln)) stays intact as the legacy Windows baseline.
- **Shared decoder sources**: `GameRes/`, `ArcFormats/`, `Legacy/`, `Experimental/` are linked into SDK projects under `modern/`. Guard modern-only changes with `#if NET8_0_OR_GREATER` so legacy builds stay intact.
- **Modern projects (`modern/`)**:
  - `GARbro.Domain` (F#), `GARbro.Media` (F#), `GARbro.Scripting` (F#): pure planning, language/shortcut/extraction rules, FFmpeg metadata parsing, native script codecs (GSC, BGI/BPD, ASB, NScripter/DSM, RGSS, Luca, Ren'Py).
  - `GARbro.Scripting.Tjs`: dynamically linked LGPL-3.0 Furikiri Core (`third_party/Furikiri`) for TJS2100 export.
  - `GARbro.Imaging`, `GARbro.Imaging.Magick`, `GARbro.Imaging.Portable`: WPF-free pixel buffers (`PixelBuffer`, `MutablePixelBuffer`), Magick.NET desktop codec (`15.0.0`, pinned to `14.17.2` on `osx-x64`), and SkiaSharp/Pngcs/LibTiff Android codec.
  - `GARbro.Core`, `GARbro.Formats` (`ArcFormats.Portable`), `GARbro.Legacy` (`ArcLegacy.Portable`), `GARbro.Experimental` (`ArcExtra.Portable`): portable I/O, MEF catalog (1,248 registered exports, 22 archive writers), bundled scheme database (`modern/GameData/Formats.json.gz`, version 151, 78 groups).
  - `GARbro.Application`, `GARbro.Worker`, `GARbro.Cli`, `GARbro.SchemeTool`: bounded worker supervision (`BrowsingWorker` + one-shot `WorkerArchiveSession`), CLI (`garbro`), scheme database exporter.
  - `GARbro.UI`, `GARbro.Desktop`, `GARbro.Android`: shared Avalonia 12.1.4 UI (`Avalonia.Wayland 12.1.4-garbro.1` for compositor cursors), desktop host, and separate Android 12+ project (outside `GARbro-lazer.slnx` so desktop builds do not require mobile workloads).
- **Versioning**: app release tag in [release/version.txt](release/version.txt); Microsoft Store version (fourth component always `0`) in [release/store-version.txt](release/store-version.txt).

## Common commands

```sh
# Build modern solution
dotnet build GARbro-lazer.slnx -c Release

# Focused Core / Desktop tests (always isolate user settings on Desktop tests)
dotnet test tests/GARbro.Core.Tests/GARbro.Core.Tests.csproj --filter "FullyQualifiedName~<Pattern>"
GARBRO_SETTINGS_PATH="/tmp/garbro-test-settings.json" SDL_AUDIODRIVER=dummy \
  dotnet test tests/GARbro.Desktop.Tests/GARbro.Desktop.Tests.csproj --filter "FullyQualifiedName~<Pattern>"

# CLI smoke (tests modern/GARbro.Cli/bin/Release/net11.0/garbro.dll)
dotnet build modern/GARbro.Cli/GARbro.Cli.csproj -c Release
python3 tools/smoke-cli.py

# Localization, format inventory, and Python packaging tool tests
python3 tools/check-ui-localization.py
python3 tools/inventory-formats.py --check
python3 -m unittest discover -s tools/tests
```

## Critical invariants and pitfalls

- **Isolate settings in desktop tests**: `new MainWindow()` without a `SettingsStore` reads the host user's `~/.config/GARbro/settings.json` (which may override `TextEncoding` or `Language`). Pass `GARBRO_SETTINGS_PATH` or an explicit `SettingsStore` in tests.
- **Worker cancellation recycles `BrowsingWorker`**: cancelling an in-flight `BrowsingWorker` request kills and respawns the worker process. Do not cancel `PrewarmFormats()` during normal navigation/preview; keep `resource-catalog` on one-shot `WorkerArchiveSession`.
- **`OpenWithFormat` error contract**: `MainWindow.Commands.cs` expects `tab.InputComplete` to remain `false` when `LoadInput` fails so `OpenWithFormatFailed` is displayed. Only mark `InputComplete = true` on completion or explicit user `Cancel`.
- **Stream ownership in format probes**: `ImageFormat.ReadMetaData` / `AudioFormat.TryOpen` / `ScriptFormat` must never dispose `file.AsStream` (pass `leaveOpen: true` to `StreamReader` / `BinaryReader` / wrapper streams).
- **Offline help test contract**: [LocalizationShortcutTests.cs](tests/GARbro.Desktop.Tests/LocalizationShortcutTests.cs) asserts the exact `# ...` first line of `docs/manual.{en-US,zh-CN,ru-RU,ja-JP}.md` and `docs/troubleshoot.{en-US,zh-CN,ru-RU,ja-JP}.md`, and `modern/GARbro.UI/GARbro.UI.csproj` embeds those files directly.
- **CLI contract**: [tools/smoke-cli.py](tools/smoke-cli.py) asserts exact registered format count (`1248`), scheme version/tags, JSON shape, and exit codes (including exit code `5` for multi-input name collisions and exit code `3` for partial batch failures).
- **No game assets or keys**: never commit proprietary game files, passwords, or keys. Keep all licenses in `docs/licenses/`, `third_party/`, and `LICENSE` intact.

## Installed development skills

The following skills are pinned in [.agents/skills/sources.lock.json](.agents/skills/sources.lock.json). Load the matching skill and only the references needed for the current task:

- [Ponytail](.agents/skills/ponytail/SKILL.md): default coding style (full mode).
- [Avalonia](.agents/skills/avalonia/SKILL.md): shared UI, input, rendering and platform packaging. Keep this project's .NET 11 target, Material styles and native Wayland default even where generic examples differ.
- [.NET Performance Engineering](.agents/skills/dotnet-performance/SKILL.md): investigate measured startup, browser, preview, allocation or rendering costs before optimizing.
- [GitHub Actions Efficiency](.agents/skills/github-actions-efficiency/SKILL.md): CI triggers, caches, duplicate work and release workflow changes.
- [.NET Test Audit](.agents/skills/dotnet-test-audit/SKILL.md): C#/F# test value and scoped test cleanup; preserve compatibility and safety contracts.
- [Variant Analysis](.agents/skills/variant-analysis/SKILL.md): search for other occurrences of a confirmed bug. Use its narrow direct workflow by default.

These are agent resources, not runtime dependencies. Their general examples do not authorize new frameworks, broad test runs, external messages or unrelated changes. The user's standing authorization to commit and push finished work continues to apply.
