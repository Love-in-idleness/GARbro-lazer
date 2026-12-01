# GARbro user guide

## Requirements and installation

Portable packages, Linux DEB packages and side-loaded Windows MSIX packages require the matching **.NET 11 Runtime** (`x64` or `arm64`). Microsoft Store and Flatpak packages include their own runtime. Linux DEB native library requirements are listed in `linux-desktop.md`. Side-loaded Windows MSIX releases use a disposable test certificate; trust the matching `.cer` file from the same release before installing or upgrading, or use the portable ZIP package.

Installed DEB, MSIX, Flatpak and macOS apps register in your file manager's **Open With** menu without replacing existing defaults; portable ZIP/TAR archives do not register associations.

## Tabs and browsing

The top menu bar groups **File, Process, Selection, View, Settings and Help** on the left with **Advanced** on the right (compacting to icons on narrow windows). Clickable breadcrumbs below the location bar jump directly to any parent folder or archive, and the three pane dividers can be dragged to resize (double-click to reset).

- **Single window with tabs**: opening or dropping multiple files/folders creates a tab for each; reopening an active resource selects its existing tab. Subsequent launches and Open With actions forward to the existing window. Each tab retains its own location, navigation history, search query, encoding and selection.
- **Browse resources**: open via **File → Open / Open folder** or drag and drop. Double-click folders or archives (including nested archives) to enter them; navigate with Back, Forward and Up. Right-click or middle-click a list row to choose **Open in New Tab** while preserving the current tab.
- **Open with format**: when automatic detection is not enough, use **File → Open with format…** or right-click a single disk file to search archive or image readers by name, tag or extension. The chosen reader stays with that tab; nested child archives still use automatic detection.
- **Search, sort and file actions**: loading and filtering run in the background, so you can cancel, switch tabs or open another resource at any time. Sort by name, type, size or original order; use Select all, wildcard selection (Numpad `+`), **Resource type** overrides, **Show in file manager**, or move physical files to the system trash after confirmation.

## Preview, HEX and media playback

- **Images**: switch between fit-to-pane and original 1:1 size (`Ctrl+H` fits the window).
- **Text and decompiled scripts**: paged view with wrap and copy; use the **Preview mode** selector in the preview header to switch between **Automatic**, **Text** (decoded with the active text encoding), and **Decompiled text** (for supported scripts). To change text/filename decoding encoding, open **Advanced** in the top-right corner.
- **HEX**: select **HEX (hexadecimal)** in **Preview mode** to inspect any file's raw bytes (64 KiB pages with offsets, grouped bytes and ASCII), copy pages, or use **Jump to offset…** with hexadecimal addresses (with or without `0x`).
- **Audio and video**: selecting a media file shows metadata or a still frame only; playback starts only when you click **Play**. Pause, Stop, seek and volume controls are provided; switching files or tabs stops playback and cleans preview caches. Linux uses system SDL2 and FFmpeg (install `ffmpeg` if missing); Windows and macOS bundles include them. Without an audio device, video plays muted.

## Extracting files

Select entries and press `F4` (**Extract selected**), or use **Extract all** to process every entry in the current listing (including rows hidden by search).

- **Recursive extraction**: enable **Recursive extraction** in the dialog to traverse subfolders and nested archives; for a selection, recursion stays within the selected items. Ordinary files write directly into the output folder; archives expand into `<filename>.unpacked` (single-archive extraction writes directly into `-o`).
- **Optional output cleanup**: **Do not keep extracted child archives** removes child archive copies after the entire job succeeds; **Do not keep original media** removes output copies of successfully converted media. Source game files are never modified; failures, depth limits and skipped conversions retain recoverable copies.
- **Conflicts and limits**: configure overwrite policy (`fail` / `skip` / `replace`), resource type filters, and time/memory limits. Cancelling keeps completed outputs and deletes unfinished temporary files.

## Packing archives

Choose **Pack selected** (`F3`) or **Pack all** from the toolbar, Process menu or context menu (both include subfolders). Pick one of the 22 writable archive formats, choose an output file and expand **Archive format options** when needed.

Optional image, audio, video and script conversions can run during packing (**Script output format** defaults to **Do not convert scripts**). Enable **Omit originals from the archive after conversion** to pack only the converted version of affected files while preserving all source files on disk. Any conversion failure or name collision cancels packing and preserves the previous output.

## Media and script conversion

Press `F6` or open **Convert** (extraction and packing share these format choices):

- **Images**: PNG, BMP, JPEG, TIFF and **WebP (lossless, preserves alpha)**, with optional **Apply image offset to canvas**.
- **Audio / Video**: audio supports automatic common format, WAV, FLAC, M4A (plus Ogg Vorbis, Opus and AIFF on desktop); video supports MP4 and MKV.
- **Built-in script export & recompilation** (offline on desktop and Android; no Python, Ruby or external compiler required):
  - `GSC` ↔ UTF-8 `TSC`
  - `BGI / Ethornell` (`._bs` or extensionless / `._bp`) ↔ `BSD` / `BPD` (merge external `#string_table` files before compiling)
  - `Artemis ASB` ↔ structured JSON (`AST` exports to UTF-8)
  - `NScripter` (`nscript.dat`) and `Unity Utage` (`data.dsm`) ↔ `TXT`
  - `RPG Maker` (`Scripts.rxdata` / `.rvdata` / `.rvdata2`) ↔ `.rgss.json` (or Ruby source export only)
  - `Luca System` (`SCRIPT.PAK`) ↔ `.luca.json` (select the matching game scheme, e.g. `LOOPERS`)
  - `Ren'Py` (`.rpyc` / `.rpymc`) → `RPY` / `RPYM` (export only)
  - `KiriKiri TJS2100` → readable `TJS` via bundled Furikiri Core (export only)

Recompilation inputs must be UTF-8 or BOM-marked Unicode. Target encoding `auto` uses CP932 for GSC/BGI/NScripter and UTF-8 for ASB; DSM always uses UTF-8. Unencodable characters fail safely without replacing existing outputs. Always write to a separate output folder.

## Settings, shortcuts and help

- **Advanced & Settings** (`Ctrl+P`): open **Advanced** in the top-right corner to adjust text/filename encoding, game scheme and JSON format options; open **Settings** to configure UI language (`en-US`, `zh-CN`, `ru-RU`, `ja-JP`), theme, dynamic colors, output folder, timeout/memory limits, per-format settings and keyboard shortcuts. Ordinary settings persist across restarts; passwords and keys stay in memory for the session only.
- **Default shortcuts** (`Command` replaces `Ctrl` on macOS): `Ctrl+O` open, `Ctrl+P` settings, `Ctrl+Q` quit, `Ctrl+T`/`Ctrl+W`/`Ctrl+Tab` tabs, `F3` pack selected, `F4` extract selected, `F5` refresh, `F6` convert, `Enter` open selected, `Backspace`/`Ctrl+PageUp` parent, `Alt+←/→` back/forward, `Ctrl+A` select all, `Ctrl+C` copy filenames, `Esc` cancel, `Alt+Shift+T`/`S` toggle toolbar/status bar. Customize and resolve conflicts under **Settings → Keyboard shortcuts**.
- **Help and local schemes**: includes offline manual, troubleshooting, licenses, About (lists registered formats; see `compatibility.md` for verified coverage), manual update checks, **Import local scheme database…** (load a SchemeTool `.json`/`.json.gz` export offline over the bundled database), and **Export logs** (local redacted ZIP, never auto-uploaded).

## Command line (CLI)

Both UI and CLI support `--language en-US|zh-CN|ru-RU|ja-JP` before or after the subcommand; command names and JSON keys stay unchanged. Place filenames starting with `-` after `--`.

```sh
garbro --language en-US help
garbro list "data.xp3" --scheme none
garbro extract "game-data" --recursive --nested --image-format webp --discard-child-archives -o "output"
garbro extract "scene.xfl" --format XFL --script-format EXPORT --adjust-offset -o "output"
garbro create "assets" -o "data.zip" --image-format webp --discard-original-media
garbro convert "scene.gsc" -o "scene.tsc" --encoding gbk
garbro convert "edited.tsc" -o "scene.gsc" --encoding shift_jis
garbro convert "Scripts.rvdata2" -o "Scripts.rvdata2.rgss.json"
garbro convert "Scripts.rvdata2.rgss.json" -o "Scripts.rvdata2" --to RGSS
garbro convert "SCRIPT.PAK" -o "SCRIPT.PAK.luca.json" --scheme LOOPERS
garbro convert "SCRIPT.PAK.luca.json" -o "SCRIPT.PAK" --to LUCA --scheme LOOPERS
garbro convert "scripts.rpa" --entry "game/script.rpyc" -o "script.rpy"
garbro schemes "Formats.json.gz"        # install local database (--check validates, --reset restores bundled)
```

## Platform notes: Flatpak and Android

- **Flatpak**: authorize input and output paths via the system file picker; select the containing folder when a format needs sibling indexes or keys. Host recycle-bin commands are unavailable in the sandbox.
- **Android 12+ development preview**: choose ARM64 for most phones/tablets or x64 for x86 emulators. Shares the tabbed UI, background decoder service and built-in script codecs; media preview uses Android's system player and FFmpeg-based media conversion is unavailable. Development APKs use temporary signing keys and cannot update installations signed with another key.
