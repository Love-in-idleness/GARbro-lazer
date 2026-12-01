# Desktop and shared UI command ledger

Baseline: legacy WPF `GUI/MainWindow.xaml(.cs)`, `GarExtract.cs`, `GarCreate.cs`, `GarConvert.cs`, Preferences and About dialogs. Only implemented commands are counted (the historical empty Rename stub is excluded). The shared `DeskCommand` drives menus, toolbar, context menus and customizable shortcuts across desktop and Android (`GARbro.UI`).

| Feature / command | Entry / default shortcut | Behavior & enable rules | Verification |
| --- | --- | --- | --- |
| Open file / folder / drag-drop | File → Open / Open folder; toolbar; `Ctrl+O`; drag-drop; CLI args | Multi-input opens separate tabs; re-opening focuses existing tab; single-instance forwarding | `DesktopTests`, `BrowserTabTests`, `NativeSmoke`, DEB/MSIX activation |
| Open with specific format | File → Open with format…; context → Open with format… | Search archive/image readers by name, tag or extension; persists per tab; cancels stuck auto-detect if loading | `AdvancedResourceUiTests` |
| Tabbed browsing | Tab bar; `Ctrl+T` / `Ctrl+W` / `Ctrl+Tab` / `Ctrl+Shift+Tab`; middle-click / context → Open in New Tab | Per-tab history, search, encoding, scroll & selection; concurrent tab switching during slow loads | `BrowserTabTests`, `UiResponsivenessAndStyleTests` |
| Folder tree & nested VFS | Folder sidebar; double-click / `Enter`; `Backspace` / `Ctrl+PageUp`; `Alt+←` / `Alt+→` | Lazy physical & nested archive navigation; `OpenSelected` / `OpenInNewTab` remain usable during slow loads | `ResourceBrowserTests`, `BrowserTabTests` |
| Search, sort & selection | Search box; View → Sort (Name / Type / Size / Original); `Ctrl+A`, Numpad `+`, `Ctrl+C` | Directory-first display; background filtering; text boxes keep editing priority | `DesktopTests`, `BrowsePlanning` tests |
| Assign resource type | Context → Resource type | Session-local per-tab override for preview dispatch | `ResourceBrowserTests` |
| Reveal / move to trash | Context → Show in file manager / Delete (`Ctrl+E` / `Delete`) | Physical files only; confirmation required; disabled inside Flatpak sandbox where host trash is unavailable | `DesktopTests` (native Trash/Finder/GIO require desktop acceptance) |
| Extract selected / all / recursive | Process / context / toolbar; `F4` selected | Output conflict policy (`fail`/`skip`/`replace`), type filter, recursive child directories/archives, optional cleanup of output copies only (source preserved) | `ExtractionUiTests`, `ResourceBrowserTests` |
| Pack selected / all | Toolbar / Process / context; `F3` selected | Supports all 22 declared archive writers + format parameters + optional image/audio/video/script conversion before packing | `ExtractionUiTests`, `PackingLayoutTests`, `ResourceBrowserTests` |
| Batch convert (media & scripts) | File / context → Convert; `F6` | Image (`PNG`, `BMP`, `JPEG`, `TIFF`, lossless `WebP`, optional canvas offset adjustment), Audio (`AUTO`, `WAV`, `FLAC`, `M4A`, desktop `Ogg`/`Opus`/`AIFF`), Video (`MP4`, `MKV`), Script export & recompilation | `AdvancedResourceUiTests`, `MediaWorkflowTests`, `ScriptConversionLayoutTests` |
| Image, text, script & HEX preview | Preview pane; `Ctrl+H` fit window | Fit/1:1 image zoom, paged text with per-file encoding & wrap, `Decompiled text` for scripts, 64 KiB paged `HEX` with `Jump to offset…` and copy | `DesktopTests`, `AdvancedResourceUiTests`, `UiResponsivenessAndStyleTests` |
| Audio & video preview | Preview controls (manual Play / Pause / Stop / Seek / Volume) | Never autoplays; desktop uses SDL2 + isolated FFmpeg (`960×540` @ `30 fps` cap); Android uses system player; switching files/tabs stops & cleans cache | `SettingsTests` (`SDL_AUDIODRIVER=dummy`), `VideoTests`, `MediaWorkflowTests` |
| Settings & shortcuts | Gear / View → Settings (`Ctrl+P`) | Language (`en-US`, `zh-CN`, `ru-RU`, `ja-JP`), light/dark/system theme, dynamic colors, default encoding, output folder, timeout/memory limits, per-format settings (with editable code-page validation), customizable shortcuts | `SettingsTests`, `LocalizationShortcutTests`, `UiResponsivenessAndStyleTests` |
| Help, updates, local schemes & logs | Help / `?` menu | 4-language offline manual & troubleshooting, About catalog ledger, manual update check, offline SchemeTool `.json`/`.json.gz` import, redacted diagnostic log ZIP (never auto-uploaded) | `SettingsTests`, `LocalizationShortcutTests`, `HelpWindow` |
| Cancel & toolbar/status toggles | `Esc`; `Alt+Shift+T` / `Alt+Shift+S` | Cancels active extraction/loading/preview and stops playback; explicit cancel during slow load prevents unwanted reload on tab return | `UiResponsivenessAndStyleTests`, `DesktopTests` |

## Deliberate differences and platform notes

- **Task thread count** is deliberately omitted: decoder operations are serialized inside supervised worker processes for safety with legacy global catalogs.
- **Android 12+ preview** shares `GARbro.UI` (including responsive narrow layouts, tabs, browsing, extraction, packing and built-in script codecs) over a bound Android IPC service and SAF storage; FFmpeg-based media conversion is unavailable on Android.
- Native Trash, OS file-picker portals, drag-drop from external file managers and physical audio devices remain outside headless CI and are validated manually on target desktops.
