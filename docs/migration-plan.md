# Cross-platform Migration Plan (Archived Historical Roadmap)

> **Status: Completed & archived.**  
> This document records the original migration plan drafted on 2026-10-30 when work started on the `.NET 10` `migration/net10` branch. The migration has since completed, moved to the **`modern`** branch on **`.NET 11`**, deleted `migration/net10`, and shipped as the `v1.1.x` release line.
>
> For current documentation, see:
> - [Architecture](architecture.md)
> - [Migration status](migration-status.md)
> - [Compatibility](compatibility.md)
> - [Testing and building](testing.md)
> - [Native script codecs](native-scripts.md)
> - [Releasing](releasing.md)

## Original principles preserved in `modern`

1. **Preserve real extraction capability (P0)**: keep original decoder algorithms, format metadata and game schemes from `GameRes`, `ArcFormats`, `Legacy` and `Experimental` rather than rewriting codecs from scratch or dropping decoders to make builds pass.
2. **WPF-free decoding core**: `GARbro.Core`, `GARbro.Imaging` and all format assemblies have zero dependency on WPF, Avalonia, Windows Shell, `System.Drawing.Common` or audio playback devices.
3. **CLI and safety first**: supervised worker execution, path containment, symlink/traversal rejection, decompression limits and deterministic JSON/exit-code contracts.
4. **Honest compatibility reporting**: separate compiled/registered catalog counts from fixture-verified extraction and conversion results in `docs/compatibility/portable-status.json`.
5. **Preserve legacy baseline and legal notices**: keep [GARbro.sln](../GARbro.sln), upstream attribution and third-party license notices intact; never commit proprietary game assets or keys.

## Summary of completed milestones (M0–M7)

- **M0 (Baseline & inventory)**: froze commit `698ccc57` (`1,247` Release exports + `4` DEBUG-only) in `docs/compatibility/baseline-*.json` and established redistributable synthetic fixtures.
- **M1 (Portable I/O)**: ported `ArcView` off Win32 `kernel32!GetSystemInfo`, registered `CodePagesEncodingProvider`, and migrated MEF discovery without Windows Registry dependencies.
- **M2 (Independent imaging)**: introduced `GARbro.Imaging` (`PixelBuffer` / `MutablePixelBuffer`), portable raster codecs and WPF pixel/Gray16 quantization parity tests.
- **M3 (Decoder migration)**: compiled and registered all `1,247` legacy Release exports (`ArcFormats`, `Legacy`, `Experimental`) plus portable additions (`1,248` total), binary embedded tables, 22 archive writers and bundled schema-2 scheme data.
- **M4–M5 (CLI & safety)**: shipped supervised `garbro` CLI (`formats`, `probe`, `list`, `extract`, `convert`, `create`, `schemes`), path/quota safeguards and worker process-tree cleanup.
- **M6 (Cross-platform UI)**: built the shared Avalonia 12.1.4 Material UI (`GARbro.UI` / `GARbro.Desktop` / `GARbro.Android`) with native Wayland + `zwp_text_input_v3` + `wp_cursor_shape_v1`, manual SDL2/FFmpeg preview, 4-language localization and native F# script codecs.
- **M7 (CI & packaging)**: established automated packaging for Windows (ZIP, side-loaded MSIX, Store `msixupload`), Linux (tarball, DEB, Flatpak), macOS (DMG, tarball) and Android 12+ preview APKs.
