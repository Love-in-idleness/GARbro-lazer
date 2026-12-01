# Compatibility

This document distinguishes between **registered formats** (compiled and discovered via MEF) and **verified formats** (exercised by redistributable synthetic fixtures or pinned public corpora). Compilation and discovery alone never constitute proof that every game variant or encryption scheme works.

## Catalog baseline and current totals

- **Legacy baseline**: commit `698ccc57` (`docs/compatibility/baseline-source.json` records `1,251` source export declarations, including `4` DEBUG-only providers; `docs/compatibility/baseline-runtime.json` freezes the `1,247` Release exports).
- **Portable runtime (`modern`, .NET 11)**: discovers **1,248** exports (`685` archive, `461` image, `91` audio, `9` script, `2` untyped) across `ArcFormats.Portable` (`927`), `ArcLegacy.Portable` (`300`), `ArcExtra.Portable` (`13`) and `GARbro.Core` (`8`), including **22** archive writers.
- **Per-provider ledger**: `docs/compatibility/portable-status.json` tracks every baseline provider explicitly; the four DEBUG-only legacy declarations remain outside the Release target.
- **Bundled scheme database**: `modern/GameData/Formats.json.gz` (metadata in `modern/GameData/schemes.json`) bundles portable schema `2`, database version **`151`**, covering all **`78`** consumed scheme groups (`0` unported), including >500 XP3 definitions and 11 `LUCA-SCRIPT` profiles. See [modern/GameData/README.md](../modern/GameData/README.md).

## Verified synthetic coverage

Generated redistributable fixtures (`tests/fixtures/generated` and `tests/fixtures/scripts-native`) verify:

- **Archives (raw extraction, path/size/SHA-256)**: XFL, LWG, SAR, NSA, PFS (`pf6`/`pf8`), XP3 (`raw`/`zlib`), RPA-3, NPA, YPF `0x100`, PACK/QLIE v2, ZIP (`stored`/`deflate`), Majiro v1/v2/v3, DL1 (`raw`/`LZSS`), PAK/ALPHA, PAK/ASURA (`raw`/`LZSS`), HZC/MULTI (zlib frames), DAT/GX4LIB, BYTES/UNITY, UnityFS v6 (including LZMA index decompression and embedded `strings.dat`), RGSSAD v1/v3, DAT/IRIS, DAT/SIDEB (256-bit-block Rijndael CBC via BouncyCastle), DAT/IGS (plain and RC4 SQLite + AES-CBC), Hibiki (`hibiki_works.json`), CAB (`stored`/`MSZIP`) and all **22** archive writers (round-tripped and checked against legacy Windows readers).
- **Images**: PNG, BMP, JPEG, TIFF, lossless WebP, LIM (BGR565), MBP/CBF (BGR555), AGF, BBM, PMS, DPNG, CWP, IPT, ATX, NekoNyan WebP strips, NekoSDK ALP+BMP, Gray16 quantization table (all 65,536 values matched against WPF), packed/indexed/alpha pixel vectors and PNG `oFFs` offsets.
- **Audio & video**: WAV/AIFF PCM retention, managed MP3/Vorbis/Opus decoding, manual SDL2 playback state checks (`SDL_AUDIODRIVER=dummy`), synthetic MPEG-2/MP2 and silent MPEG-4 video metadata/poster/playback via isolated FFmpeg processes (`960×540` @ `30 fps`, `2 GiB` GUI preview cap).
- **Native scripts**: GSC ↔ TSC, BGI/BPD ↔ BSD/BPD, Artemis ASB ↔ JSON, NScripter/Utage DSM ↔ TXT, RGSS ↔ `.rgss.json` / `.rb`, Luca `SCRIPT.PAK` ↔ `.luca.json`, Ren'Py `.rpyc`/`.rpymc` → `.rpy`/`.rpym`, and TJS2100 → `.tjs` via Furikiri Core. See [native-scripts.md](native-scripts.md).
- **Public corpus**: `tools/check-public-corpus.py` verifies CLI ZIP extraction of all 3,222 files (356,359,448 uncompressed bytes) from the pinned Ren'Py 8.5.3 SDK ZIP against Python's `zipfile`.

## Known format and platform behaviors

- **XP3**: requests encryption options even when archive encryption flags are clear, matching upstream GARbro. Pass `--scheme none` for unencrypted XP3 archives; missing keys are never silently guessed.
- **WMA audio**: requires Windows Media Foundation and is unavailable on Linux, macOS and Android.
- **CAB archives**: managed decoding supports `stored` and `MSZIP` folders (including 32 KiB dictionary history, checksums and reserve areas). `Quantum`, `LZX`, split folders and multi-cabinet sets explicitly report unsupported.
- **IGS (SQLite)**: uses open-source SQLite3 Multiple Ciphers (`SQLite3MC`) in historical RC4 compatibility mode instead of SEE-dependent `System.Data.SQLite`, with read-only connections and bounded query work. Mixed plaintext-page-1 databases and unverified game indexes remain outside fixture coverage.
- **NRBF companion indexes (GX4Lib / Unity)**: parsed safely with `System.Formats.Nrbf` without enabling `BinaryFormatter` or instantiating CLR types.
- **PE resources**: PE32/PE32+ resource enumeration and fixed version info use bounded managed mappings.
- **ShiinaRio WARC**: `SYSTEMTIME(FILETIME)` uses a managed Gregorian 400-year-cycle implementation matching Win32 `FileTimeToSystemTime` across `[0, 30827-12-31]` without `kernel32.dll`.
- **Tanaka ARCG**: Windows volume-serial lookup (`GetVolumeInformation`) is guarded to Windows only; non-Windows systems fall back to known keys and cleanly return `null` when unavailable.
- **Hibiki**: reads an externally supplied `GameData/hibiki_works.json` with a fixed JSON schema (`{"KnownSchemes":{"Game title":{"ContentKey":"base64..."}}}`); legacy `hibiki_works.dat` is not bundled or deserialized.
- **MAGES composite images**: fractional target coordinates require a resampling backend and are explicitly rejected.
- **Intel macOS (`osx-x64`)**: pinned to `Magick.NET-Q8-AnyCPU 14.17.2` (the last release shipping Intel macOS native binaries); all other desktop targets use `15.0.0`.
- **Android 12+ preview**: shares `GARbro.UI` and all managed decoders/script codecs, using SkiaSharp/Pngcs/LibTiff for raster images and Android's system player for media preview. FFmpeg-based video/audio conversion is unavailable on Android.

## CI verification scope

- Pull-request CI runs focused regressions once on Linux (`.NET 11`, `SDL_AUDIODRIVER=dummy`, CLI smoke, localization and Python tool tests).
- Packaging builds cover Linux `x64`/`arm64`, Windows `x64`/`arm64`, macOS `x64`/`arm64`, Flatpak `x86_64`/`aarch64`, Microsoft Store (`x64`+`arm64`) and Android `arm64`/`x64`. macOS CI builds packages only (no macOS tests); real-device file-picker, real audio output and post-release manual checks remain outside headless CI.
