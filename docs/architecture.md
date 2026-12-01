# Architecture

GARbro-lazer (`modern` branch) targets `.NET 11` (`net11.0`) across Windows, Linux, macOS and Android while keeping the historical .NET Framework 4.7.2 solution ([GARbro.sln](../GARbro.sln)) intact. SDK-style projects under `modern/` link the original decoder sources from `GameRes/`, `ArcFormats/`, `Legacy/` and `Experimental/` directly instead of duplicating codec algorithms.

## Project layout

| Layer | Projects | Role |
| --- | --- | --- |
| Pure domain & codecs (F#) | `GARbro.Domain`, `GARbro.Media`, `GARbro.Scripting` | Navigation/sort/packing/extraction planning, language & shortcut catalogs, FFmpeg metadata parsing, native script codecs (GSC, BGI/BPD, ASB, NScripter/DSM, RGSS, Luca, Ren'Py) |
| TJS2100 decompiler | `GARbro.Scripting.Tjs` | Dynamically linked LGPL-3.0 Furikiri Core (`third_party/Furikiri`) |
| Imaging | `GARbro.Imaging`, `GARbro.Imaging.Magick`, `GARbro.Imaging.Portable` | WPF-free immutable `PixelBuffer` / `MutablePixelBuffer`, Magick.NET desktop raster backend (`15.0.0`, `14.17.2` on `osx-x64`), SkiaSharp/Pngcs/LibTiff Android backend |
| Core & format providers | `GARbro.Core`, `GARbro.Formats` (`ArcFormats.Portable`), `GARbro.Legacy` (`ArcLegacy.Portable`), `GARbro.Experimental` (`ArcExtra.Portable`) | Cross-platform `ArcView` I/O, MEF provider catalog (1,248 exports, 22 archive writers), bundled scheme database (`modern/GameData/Formats.json.gz`, v151) |
| Application & workers | `GARbro.Application`, `GARbro.Worker`, `GARbro.Cli`, `GARbro.SchemeTool` | Archive/resource sessions, bounded process supervision, CLI (`garbro`), scheme database tool |
| UI & platform hosts | `GARbro.UI`, `GARbro.Desktop`, `GARbro.Android` | Shared Avalonia 12.1.4 Material UI, desktop host, and separate Android 12+ app with bound IPC decoder service |

Dependency direction flows strictly downward: `GARbro.Desktop` / `GARbro.Android` / `GARbro.Cli` → `GARbro.UI` (for GUI) → `GARbro.Application` → `GARbro.Core` + format providers + `GARbro.Domain` / `GARbro.Scripting` / `GARbro.Media` → `GARbro.Imaging`. Neither `GARbro.Core` nor any format assembly references WPF, Avalonia, Windows Shell or audio playback devices.

## Process isolation and resource bounds

Original decoders share a global `FormatCatalog` and occasionally rely on the process working directory. `GARbro.Application` serializes decoder operations and restores the working directory after each call.

- **Browsing (`BrowsingWorker`)**: a supervised single-flight child process (`GARbro.Worker --browse`) serves `resource-list`, `resource-preview`, `resource-warm`, `resource-release`, `resource-audio` and `resource-video`. The UI process never holds an open archive handle directly; file size/mtime fingerprints invalidate stale listings if an archive changes on disk.
- **Heavy & catalog jobs (`WorkerArchiveSession`)**: extraction, archive creation, batch conversion and `resource-catalog` run in isolated one-shot worker processes so hangs or crashes cannot take down the UI or block browsing. CLI commands similarly spawn an isolated worker subprocess (`--garbro-isolated-core`).
- **Limits & cleanup**: the parent enforces wall-clock timeout (default `300 s`) and sampled resident memory (default `1 GiB`), terminates the worker process tree on cancellation or limit violation, and deletes only that operation's registered nonce-named temporary files. Completed outputs and pre-existing files are preserved. Memory sampling is a resource guard, not an OS security sandbox.
- **Safe protocol**: parent/worker IPC uses bounded JSON data models with fixed schemas and no CLR type activation (`BinaryFormatter` is never enabled). Named game schemes resolve against bundled allowlisted provider types.

## Resource sessions, recursion and media

- `ResourceLocation` represents a physical root, nested VFS archive chain, virtual directory and optional explicit input format ID. `ResourceSession` lives only inside the worker and preserves original VFS lookup semantics for sibling indexes and key files.
- `DecoderContext` snapshots text encoding, per-format settings, active scheme database and session-scoped secrets (`Password` / `Key`) per request. Session parameter keys include both provider identity and complete resource location so sibling archives of the same format can use different keys.
- Recursive extraction runs on a single serial queue with shared entry count, byte volume, decompression-ratio and nesting-depth (`8` default) budgets. Optional cleanup of extracted child archives or converted original media removes only output copies after successful completion; input files are never modified.
- Audio preview decodes to a bounded PCM16 WAV in parent-owned cache storage and plays on desktop via system SDL2 (Linux) or bundled SDL2 (Windows/macOS). Video preview and conversion run separate LGPL FFmpeg processes (`960×540` at `30 fps` cap for GUI preview). Switching files or tabs stops playback and cleans preview caches.

## Platform backends and offline help

- **Linux**: native Wayland is preferred (`org.garbro.GARbro`), with X11 fallback (`GARBRO_LINUX_BACKEND=auto|wayland|x11`). Avalonia 12.1.4 supplies `zwp_text_input_v3` (paired with a public-API client-reset adapter for wlroots surrounding-text negotiation), and GARbro ships a narrowly scoped `Avalonia.Wayland 12.1.4-garbro.1` compatibility package for compositor-owned standard cursors (`wp_cursor_shape_v1`). See [linux-desktop.md](linux-desktop.md) and [tools/patches/avalonia-wayland/README.md](../tools/patches/avalonia-wayland/README.md).
- **Windows / macOS**: standard Avalonia native backends, with bundled SDL2 and LGPL FFmpeg 8.0.3 helpers.
- **Android**: separate project (`modern/GARbro.Android`) sharing `GARbro.UI` over a bound Android IPC service, Storage Access Framework (SAF) document access and Android system media playback.
- **Settings & offline help**: settings persist via atomic, versioned JSON (`Version = 3`) in per-user application data; passwords/keys remain in memory for the session. `GARbro.UI` embeds four-language offline manuals and troubleshooting guides (`en-US`, `zh-CN`, `ru-RU`, `ja-JP`), third-party notices and the compatibility ledger. Update and scheme database downloads run only on explicit user action, with SHA-256 and schema verification before atomic installation.
