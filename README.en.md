# GARbro-lazer

[简体中文](README.md) · **English** · [Русский](README.ru.md) · [日本語](README.ja.md)

Cross-platform game resource browser, previewer and extractor: open archives, inspect images, text, hexadecimal bytes, audio, video and scripts, and extract, pack or convert files through the desktop/Android UI or CLI (English, Simplified Chinese, Russian and Japanese).

![The current GARbro desktop interface in the light theme](docs/screenshots/desktop-en-light.png)

## Download and start

Pick the package for your OS and CPU on the [latest release page](https://github.com/Love-in-idleness/GARbro-lazer/releases/latest): **x64** for standard Intel/AMD PCs, or **arm64** for Windows on ARM, ARM Linux and Apple silicon. The GUI and CLI share one `app` directory in the same download.

| Platform | Package | How to open |
| --- | --- | --- |
| Windows (Store) | [Microsoft Store](https://apps.microsoft.com/detail/9NP39X1TRVNM) | Self-contained runtime included; launches GUI and exposes `garbro` CLI |
| Windows (portable) | `win-x64.zip` / `win-arm64.zip` | Extract and run `app/GARbro.Desktop.exe` |
| Windows (side-loaded) | Matching `.msix` and `.cer` | Trust the release's test certificate per [install.md](docs/install.md), then install the MSIX |
| Debian 13 / Ubuntu 24.04 | Matching `.deb` | Install with `apt` and launch from your app menu or `garbro-desktop` |
| Other Linux | `linux-x64.tar.gz` / `linux-arm64.tar.gz` | Extract and run `app/GARbro.Desktop` |
| Flatpak | Matching `.flatpak` | Self-contained runtime & FFmpeg; open in software center or run `flatpak install --user <file>.flatpak` |
| macOS 14+ | `osx-arm64.dmg` (Apple silicon) / `osx-x64.dmg` (Intel) | Open the DMG, copy the whole `GARbro` folder locally, then open `GARbro.app` |
| Android 12+ (preview) | `android-arm64-preview.apk` (devices) / `android-x64-preview.apk` (x86 emulators) | Install via Android's installer and authorize via the system picker; see [manual.en-US.md](docs/manual.en-US.md) |

Desktop downloads other than **Microsoft Store** and **Flatpak** require the matching [.NET 11 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0). See [docs/install.md](docs/install.md) for native libraries, certificates and Gatekeeper prompts. `store.msixupload` is for Partner Center submission only; Flathub catalog publication is pending.

## Using the desktop app

All resources open in tabs inside a single window; subsequent launches and **Open With** actions forward to the existing window.

1. **Open resources**: drop files or folders onto the window, or use **File → Open / Open folder / Open with format…**. Right-click or middle-click a list entry to open it in a new tab.
2. **Browse archives**: double-click folders or archives (including nested archives) and navigate via Back, Forward and Up. While loading, you can cancel, switch tabs or open another resource.
3. **Preview**: view images (fit or 1:1), switch preview mode (**Automatic**, **Text**, **Decompiled text** for supported scripts, or 64 KiB paged **HEX** with **Jump to offset…**), and play audio/video manually (never autoplays).
4. **Extract, pack and convert**: extract selected or all entries with optional recursive unpacking (and optional cleanup of output copies only — source files are never modified), pack archives with 22 writable formats, and convert images (including lossless WebP and canvas offset adjustment), audio, video and built-in scripts.

For garbled names or text, choose GBK, Shift-JIS or another encoding directly from the top-right **Advanced** menu alongside game scheme and JSON format options. Settings controls language, light/dark/system theme, default output folder, worker limits, per-format options and customizable shortcuts.

| Default shortcut | Action |
| --- | --- |
| `Ctrl+O` / `Ctrl+P` | Open file / Settings |
| `Ctrl+T` / `Ctrl+W` / `Ctrl+Tab` | New tab / Close tab / Switch tab |
| `Enter` / `Backspace` | Open selected item / Up one level |
| `Alt+←` / `Alt+→` | Back / Forward |
| `Ctrl+A` / `Ctrl+C` | Select all / Copy filenames |
| `F3` / `F4` / `F6` | Pack selected / Extract selected / Convert media & scripts |
| `F5` / `Esc` | Refresh / Cancel current operation |

On macOS, `Command` replaces `Ctrl`; customize any binding under **Settings → Keyboard shortcuts**. Installed DEB, MSIX, Flatpak and macOS apps register in **Open With** without replacing existing defaults; portable ZIP/TAR packages do not register associations. See [docs/manual.en-US.md](docs/manual.en-US.md) for details.

## Using the command line

The CLI lives in the package's `app` folder (in Windows PowerShell, replace `./garbro` with `.\garbro.exe`):

```sh
# Show help
./garbro --language en-US help

# List and extract an unencrypted XP3 archive
./garbro list "data.xp3" --scheme none
./garbro extract "data.xp3" --scheme none -o "output"

# Recursively process a directory and nested archives
./garbro extract "game-data" --recursive --nested --scheme none -o "output"

# Convert media and scripts
./garbro convert "image.tlg" -o "image.png"
./garbro convert "image.png" -o "image.webp"
./garbro convert "voice.ogg" -o "voice.flac"
./garbro convert "movie.mpg" -o "movie.mp4"
./garbro convert "scene.gsc" -o "scene.tsc" --encoding shift_jis

# Create archives and manage scheme databases
./garbro create "assets" -o "data.xfl"
./garbro schemes "Formats.json.gz"
```

Common flags: `--scheme none` (disable encryption scheme), `--options` (JSON parameters), `--format` (force input/output format), `--encoding gbk|shift_jis`, `--overwrite fail|skip|replace`, `--json` (machine-readable output). Run `./garbro <command> --help` for full options.

## Help and documentation

Start with **Help → User guide / Troubleshooting** inside the app. When opening an [Issue](https://github.com/Love-in-idleness/GARbro-lazer/issues/new/choose), include the game title, format, OS and steps to reproduce, plus a redacted report from **Help → Export logs**; never upload passwords, keys or proprietary game files.

- User docs: [User guide](docs/manual.en-US.md) · [Troubleshooting](docs/troubleshoot.en-US.md) · [Installation](docs/install.md) · [Privacy](docs/privacy.md)
- Technical docs: [Compatibility](docs/compatibility.md) · [Native scripts](docs/native-scripts.md) · [Architecture](docs/architecture.md) · [Building & testing](docs/testing.md) · [Migration status](docs/migration-status.md)

Based on [morkt's GARbro](https://github.com/morkt/GARbro) and [crskycode's maintained fork](https://github.com/crskycode/GARbro) under the [MIT license](LICENSE). See [docs/third-party.md](docs/third-party.md) for component notices and licenses.
