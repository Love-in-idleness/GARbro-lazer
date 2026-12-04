# GARbro user guide

## Requirements and installation

Portable archives, Linux DEB packages, and side-loaded Windows MSIX packages require the matching **.NET 11 Runtime** (`x64` or `arm64`). Microsoft Store and Flatpak packages bundle their own runtime. On Linux, audio and video playback use system `libsdl2-2.0-0` and `ffmpeg`. Side-loaded Windows MSIX builds are signed with a per-release test certificate: trust the matching `.cer` file before installing or upgrading, or use the portable ZIP instead.

Installed DEB, MSIX, Flatpak, and macOS apps register in your file manager's **Open With** menu without changing existing defaults; portable ZIP/TAR downloads do not register file associations.

## Tabs and browsing

The top menu bar places **File, Process, Selection, View, Settings, and Help** on the left and **Advanced** on the right (collapsing to icons on narrow windows). Clickable breadcrumbs below the path bar jump directly to any parent folder or archive, and the three pane dividers can be dragged to resize (double-click to reset).

- **Single window with tabs**: opening or dropping multiple files or folders creates a tab for each; reopening an active resource switches to its existing tab. Subsequent launches and Open With actions forward to the running window. Each tab keeps its own path, navigation history, search query, encoding, and selection.
- **Opening and navigation**: use **File → Open file… / Open folder…** or drag and drop to open resources. Double-click folders or archives (including nested archives) to enter them, and use Back, Forward, and Up to navigate. Right-click or middle-click any row to **Open in New Tab** without leaving the current tab.
- **Open with format**: when automatic detection needs help, use **File → Open with format…** or right-click a single local file to search archive or image readers by name, tag, or extension. The chosen reader stays active for that tab while nested child archives continue using automatic detection.
- **Search, sort, and file actions**: loading and filtering run in the background, so you can cancel, switch tabs, or open another resource at any time. Sort by name, type, size, or original order; use Select all, wildcard selection (Numpad `+`), **Set resource type**, **Show in file manager**, or **Move to recycle bin…** (with confirmation) for local files.

## Preview, HEX, and media playback

- **Images**: toggle between **Fit to preview** and **1:1** original size (double-click the image to toggle, `Ctrl+H` to **Fit window to image**), and toggle the **Transparency grid** background.
- **Text and decompiled scripts**: paged view with word wrap and copy. Use the **Preview mode** dropdown in the preview header to switch between **Automatic**, **Text** (decoded with the active encoding), and **Decompiled** (for supported scripts). To change text or filename decoding encoding, open **Advanced** in the top-right corner.
- **HEX**: select **HEX** in **Preview mode** to inspect raw bytes of any file (64 KiB pages showing offsets, grouped hex bytes, and ASCII), copy pages, or use **Jump to offset…** with hexadecimal addresses (with or without `0x`).
- **Audio and video**: selecting a media item shows metadata or a still frame only; playback starts only when you click **Play**. Pause, Stop, seek, and volume controls are built in, and switching files or tabs stops playback and clears temporary caches. Linux uses system SDL2 and FFmpeg (install `ffmpeg` if missing); Windows and macOS packages include them. Without an audio device, video plays muted.

## Extracting files

Select items and press `F4` (**Extract selected…**), or use **Extract all…** to process every item in the current directory (including items hidden by search).

- **Recursive extraction**: enable **Unpack subfolders and nested archives recursively** to traverse subfolders and nested archives; when extracting a selection, recursion stays within the selected items. Regular files write directly into the output folder; archives expand into `<filename>.unpacked` (single-archive extraction writes directly to the output folder).
- **Optional output cleanup**: **Delete extracted child archives after unpacking** removes extracted child archive copies after the entire job succeeds; **Keep converted media files only** removes original-format copies from output after successful conversion. Source game files are never modified; errors, skipped items, and depth limits preserve copies for recovery.
- **Conflicts and limits**: choose an overwrite policy (**Stop with error** / **Skip** / **Overwrite**), filter by resource type, and configure time/memory limits in Settings. Cancelling preserves completed files and cleans up unfinished temporary files.

## Packing archives

Choose **Pack selected…** (`F3`) or **Pack all…** from the toolbar, **Process** menu, or context menu (both include subfolders). Select one of the 22 writable archive formats, choose an output path, and expand **Archive creation options** if needed.

Image, audio, video, and script conversions can run during packing (**Script output format** defaults to **Do not convert scripts**). Enable **Pack converted files only** to include only the converted version of converted entries while leaving all source files untouched on disk. Any conversion failure or name collision cancels packing and keeps any previous output intact.

## Media and script conversion

Press `F6` or open **Process → Batch convert…** (extraction and packing share the same output choices):

- **Images**: PNG, BMP, JPEG, TIFF, and **WebP (lossless)** (preserves transparency), with optional **Apply image offset to canvas**.
- **Audio / Video**: audio supports **Common audio (auto)**, WAV, FLAC, and M4A (plus Ogg Vorbis, Opus, and AIFF on desktop); video supports **MP4 (MPEG-4/AAC)** and **MKV (copy streams)**.
- **Built-in script export & recompilation** (offline on desktop and Android; no Python, Ruby, or external compiler needed):
  - `GSC` ↔ UTF-8 `TSC`
  - `BGI / Ethornell` (`._bs` or extensionless / `._bp`) ↔ `BSD` / `BPD` (merge external `#string_table` files before compiling)
  - `Artemis ASB` ↔ structured JSON (`AST` exports to UTF-8 text)
  - `NScripter` (`nscript.dat`) and `Unity Utage` (`data.dsm`) ↔ `TXT`
  - `RPG Maker` (`Scripts.rxdata` / `.rvdata` / `.rvdata2`) ↔ `.rgss.json` (or Ruby source export only)
  - `Luca System` (`SCRIPT.PAK`) ↔ `.luca.json` (select the matching game scheme, e.g. `LOOPERS`)
  - `Ren'Py` (`.rpyc` / `.rpymc`) → `RPY` / `RPYM` (export only)
  - `KiriKiri TJS2100` → readable `TJS` via bundled Furikiri Core (export only)

Recompilation inputs must be UTF-8 or BOM-marked Unicode. With automatic target encoding, GSC/BGI/NScripter use CP932, ASB uses UTF-8, and DSM always uses UTF-8. Unencodable characters fail safely without overwriting existing outputs. Always write to a separate output folder.

## Settings, shortcuts, and help

- **Advanced & Settings** (`Ctrl+P`): open **Advanced** in the top-right corner to adjust **Text & filename encoding**, **Game scheme**, and **Format parameters (JSON)**; open **Settings** to configure UI language (`en-US`, `zh-CN`, `ru-RU`, `ja-JP`), theme, **Accent color** / **Use system accent color**, default output folder, time/memory limits, per-format settings, and **Keyboard shortcuts**. Ordinary settings persist across restarts; passwords and keys stay in memory for the current session only.
- **Default shortcuts** (`Command` replaces `Ctrl` on macOS): `Ctrl+O` open, `Ctrl+P` settings, `Ctrl+Q` quit, `Ctrl+T`/`Ctrl+W`/`Ctrl+Tab` tabs, `F3` pack selected, `F4` extract selected, `F5` refresh, `F6` convert, `Enter` open selected, `Backspace`/`Ctrl+PageUp` parent folder, `Alt+←/→` back/forward, `Ctrl+A` select all, `Ctrl+C` copy filenames, `Esc` cancel, `Alt+Shift+T`/`S` toggle toolbar/status bar. Search, record, and resolve conflicts under **Settings → Keyboard shortcuts**.
- **Help and local schemes**: includes **User guide**, **Troubleshooting**, **Software licenses**, **About** (lists all built-in formats and their verification status), manual **Check for updates**, **Import local scheme database…** (load a `.json`/`.json.gz` scheme database offline on top of the bundled database), and **Export diagnostic logs…** (local redacted ZIP, never auto-uploaded).

## Command line (CLI)

Both the UI and CLI accept `--language en-US|zh-CN|ru-RU|ja-JP` before or after the subcommand; subcommand names and JSON fields stay unchanged. Place filenames starting with `-` after `--`.

```sh
garbro --language en-US help
garbro list "data.xp3" --scheme none
garbro extract "game-data" -r --nested --image-format webp --discard-child-archives -o "output"
garbro extract "scene.xfl" -f XFL --script-format EXPORT --adjust-offset -o "output"
garbro create "assets" -o "data.zip" --image-format webp --discard-original-media
garbro convert "scene.gsc" -o "scene.tsc" -e gbk
garbro convert "edited.tsc" -o "scene.gsc" -e shift_jis
garbro convert "Scripts.rvdata2" -o "Scripts.rvdata2.rgss.json"
garbro convert "Scripts.rvdata2.rgss.json" -o "Scripts.rvdata2" --to RGSS
garbro convert "SCRIPT.PAK" -o "SCRIPT.PAK.luca.json" --scheme LOOPERS
garbro convert "SCRIPT.PAK.luca.json" -o "SCRIPT.PAK" --to LUCA --scheme LOOPERS
garbro convert "scripts.rpa" --entry "game/script.rpyc" -o "script.rpy"
garbro schemes "Formats.json.gz"        # install local database (--check validates, --reset restores bundled)
```

## Platform notes: Flatpak and Android

- **Flatpak**: authorize input and output locations through the system file picker; select the containing folder when a format needs sibling index or key files. Host recycle-bin actions are unavailable inside the sandbox.
- **Android 12+ development preview**: choose ARM64 for most phones and tablets, or x64 for x86 emulators. Shares the tabbed UI, background decoder service, and built-in script codecs; media preview uses Android's system player and FFmpeg-based media conversion is unavailable. Development APKs use temporary signing keys and cannot upgrade installations signed with another key.
